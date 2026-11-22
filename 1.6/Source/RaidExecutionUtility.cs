using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ChesterChoose
{
    public static class RaidExecutionUtility
    {
        private struct Snapshot
        {
            private float points;
            private Faction faction;
            private RaidStrategyDef raidStrategy;
            private PawnsArrivalModeDef raidArrivalMode;
            private IntVec3 spawnCenter;
            private Rot4 spawnRotation;

            public static Snapshot Of(IncidentParms parms)
            {
                return new Snapshot
                {
                    points = parms.points,
                    faction = parms.faction,
                    raidStrategy = parms.raidStrategy,
                    raidArrivalMode = parms.raidArrivalMode,
                    spawnCenter = parms.spawnCenter,
                    spawnRotation = parms.spawnRotation
                };
            }

            public void RestoreTo(IncidentParms parms)
            {
                parms.points = points;
                parms.faction = faction;
                parms.raidStrategy = raidStrategy;
                parms.raidArrivalMode = raidArrivalMode;
                parms.spawnCenter = spawnCenter;
                parms.spawnRotation = spawnRotation;
            }
        }

        public static bool EnsureExecutableRaid(FiringIncident fi)
        {
            if (fi?.parms == null || fi.parms.target == null || !(fi.def?.Worker is IncidentWorker_Raid worker))
            {
                return true;
            }

            var snapshot = Snapshot.Of(fi.parms);
            var originalPoints = fi.parms.points;

            if (TryResolveAndCommit(worker, fi.parms, null, fi.parms.points))
            {
                return true;
            }

            snapshot.RestoreTo(fi.parms);

            if (!(worker is IncidentWorker_RaidEnemy))
            {
                return false;
            }

            if (TryOwnFactions(worker, fi, originalPoints, snapshot))
            {
                return true;
            }

            foreach (var points in AscendingFactionThresholds(originalPoints))
            {
                if (TryOwnFactions(worker, fi, points, snapshot))
                {
                    return true;
                }
            }

            snapshot.RestoreTo(fi.parms);
            return false;
        }

        public static bool CanEverFire(FiringIncident fi)
        {
            if (fi?.parms == null)
            {
                return true;
            }
            var snapshot = Snapshot.Of(fi.parms);
            var result = EnsureExecutableRaid(fi);
            snapshot.RestoreTo(fi.parms);
            return result;
        }

        private static bool TryResolveAndCommit(IncidentWorker_Raid worker, IncidentParms parms, Faction forcedFaction, float points)
        {
            var probe = parms.ShallowCopy();
            probe.points = points;
            if (forcedFaction != null)
            {
                probe.faction = forcedFaction;
            }

            try
            {
                worker.ResolveRaidPoints(probe);
                if (!worker.TryResolveRaidFaction(probe) || probe.faction == null)
                {
                    return false;
                }
                if (!PawnGroupMakerUtility.CanGenerateAnyNormalGroup(probe.faction, probe.points))
                {
                    return false;
                }
                worker.ResolveRaidStrategy(probe, probe.pawnGroupKind ?? PawnGroupKindDefOf.Combat);
                if (probe.raidStrategy == null)
                {
                    return false;
                }
                if (!TryPickArrivalMode(probe))
                {
                    return false;
                }
            }
            catch (Exception)
            {
                return false;
            }

            parms.points = probe.points;
            parms.faction = probe.faction;
            parms.raidStrategy = probe.raidStrategy;
            parms.raidArrivalMode = probe.raidArrivalMode;
            parms.spawnCenter = probe.spawnCenter;
            parms.spawnRotation = probe.spawnRotation;
            return true;
        }

        private static bool TryOwnFactions(IncidentWorker_Raid worker, FiringIncident fi, float points, Snapshot snapshot)
        {
            var scratch = fi.parms.ShallowCopy();
            scratch.points = points;
            scratch.faction = null;

            var eligible = EligibleFactions(worker, scratch, false);
            if (eligible.Count == 0)
            {
                eligible = EligibleFactions(worker, scratch, true);
            }

            var lastRaidFaction = fi.parms.target.StoryState?.lastRaidFaction;

            while (eligible.Count > 0)
            {
                if (!eligible.TryRandomElementByWeight(f => Weight(f, points, lastRaidFaction), out var chosen))
                {
                    chosen = eligible.RandomElement();
                }

                if (TryResolveAndCommit(worker, fi.parms, chosen, points))
                {
                    return true;
                }

                eligible.Remove(chosen);
                snapshot.RestoreTo(fi.parms);
            }

            return false;
        }

        private static bool TryPickArrivalMode(IncidentParms probe)
        {
            if (probe.raidArrivalMode != null)
            {
                return TrySpawnCenter(probe, probe.raidArrivalMode);
            }

            var modes = probe.raidStrategy.arriveModes;
            if (modes == null)
            {
                return false;
            }

            var usable = modes.Where(m => m?.Worker != null && m.Worker.CanUseWith(probe)).ToList();

            while (usable.Count > 0)
            {
                if (!usable.TryRandomElementByWeight(m => m.Worker.GetSelectionWeight(probe), out var mode))
                {
                    mode = usable.RandomElement();
                }

                if (TrySpawnCenter(probe, mode))
                {
                    probe.raidArrivalMode = mode;
                    return true;
                }

                usable.Remove(mode);
            }

            return false;
        }

        private static bool TrySpawnCenter(IncidentParms probe, PawnsArrivalModeDef mode)
        {
            var inner = probe.ShallowCopy();
            inner.raidArrivalMode = mode;
            try
            {
                if (!mode.Worker.TryResolveRaidSpawnCenter(inner))
                {
                    return false;
                }
            }
            catch (Exception)
            {
                return false;
            }

            if (!inner.spawnCenter.IsValid)
            {
                return false;
            }

            probe.spawnCenter = inner.spawnCenter;
            probe.spawnRotation = inner.spawnRotation;
            return true;
        }

        private static float Weight(Faction f, float points, Faction lastRaidFaction)
        {
            var commonality = Math.Max(0.01f, f.def.RaidCommonalityFromPoints(points));
            return f == lastRaidFaction ? commonality * 0.4f : commonality;
        }

        private static List<Faction> EligibleFactions(IncidentWorker_Raid worker, IncidentParms probe, bool desperate)
        {
            var list = new List<Faction>();
            foreach (var f in Find.FactionManager.AllFactions)
            {
                if (f.IsPlayer || f.temporary || f.defeated || f.deactivated)
                {
                    continue;
                }
                if (!f.HostileTo(Faction.OfPlayer))
                {
                    continue;
                }
                if (f.def.raidsForbidden || f.def.pawnGroupMakers == null)
                {
                    continue;
                }
                if (!f.def.pawnGroupMakers.Any(x => x.kindDef == PawnGroupKindDefOf.Combat))
                {
                    continue;
                }
                if (probe.points < f.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat))
                {
                    continue;
                }
                if (!PawnGroupMakerUtility.CanGenerateAnyNormalGroup(f, probe.points))
                {
                    continue;
                }
                try
                {
                    if (!worker.FactionCanBeGroupSource(f, probe, desperate))
                    {
                        continue;
                    }
                }
                catch (Exception)
                {
                    continue;
                }
                list.Add(f);
            }
            return list;
        }

        private static IEnumerable<float> AscendingFactionThresholds(float abovePoints)
        {
            var thresholds = new List<float>();
            foreach (var f in Find.FactionManager.AllFactions)
            {
                if (f.IsPlayer || f.def.pawnGroupMakers == null || f.def.raidsForbidden)
                {
                    continue;
                }
                if (!f.def.pawnGroupMakers.Any(x => x.kindDef == PawnGroupKindDefOf.Combat))
                {
                    continue;
                }
                var min = f.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat);
                if (min > abovePoints && !thresholds.Contains(min))
                {
                    thresholds.Add(min);
                }
            }
            thresholds.Sort();
            return thresholds;
        }
    }
}
