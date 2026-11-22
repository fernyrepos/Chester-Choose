using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ChesterChoose
{
    public static class EventViabilityUtility
    {
        public static bool CanActuallyFire(FiringIncident fi)
        {
            if (fi?.def?.Worker == null || fi.parms == null)
            {
                return true;
            }

            if (!RaidExecutionUtility.EnsureExecutableRaid(fi))
            {
                return false;
            }

            if (!fi.def.Worker.CanFireNow(fi.parms))
            {
                return false;
            }

            if (!ArrivalPossible(fi))
            {
                return false;
            }

            if (!AnimalInsanityPossible(fi))
            {
                return false;
            }

            return true;
        }

        public static void PrimeCanFireNowCache(List<FiringIncident> hand)
        {
            if (hand == null)
            {
                return;
            }
            foreach (var fi in hand)
            {
                if (fi?.def?.Worker == null || fi.parms == null)
                {
                    continue;
                }
                try
                {
                    fi.def.Worker.CanFireNow(fi.parms);
                }
                catch (Exception)
                {
                }
            }
        }

        private static bool ArrivalPossible(FiringIncident fi)
        {
            if (!(fi.def.Worker is IncidentWorker_NeutralGroup) || !(fi.parms.target is Map map))
            {
                return true;
            }
            if (fi.parms.spawnCenter.IsValid)
            {
                return true;
            }
            if (RCellFinder.TryFindRandomPawnEntryCell(out _, map, CellFinder.EdgeRoadChance_Neutral))
            {
                return true;
            }
            return false;
        }

        private static bool AnimalInsanityPossible(FiringIncident fi)
        {
            if (!(fi.def.Worker is IncidentWorker_AnimalInsanityMass) || !(fi.parms.target is Map map))
            {
                return true;
            }

            var points = fi.parms.points;
            if (points <= 0f)
            {
                points = map.strengthWatcher.StrengthRating * 50f;
            }
            if (points > 250f)
            {
                points = (points - 250f) * 0.5f + 250f;
            }

            var counts = new Dictionary<PawnKindDef, int>();
            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                var kind = p.kindDef;
                if (kind == null || kind.RaceProps == null || !kind.RaceProps.Animal || kind.combatPower > points)
                {
                    continue;
                }
                if (!IncidentWorker_AnimalInsanityMass.AnimalUsable(p))
                {
                    continue;
                }
                counts.TryGetValue(kind, out var n);
                n++;
                if (n >= 3)
                {
                    return true;
                }
                counts[kind] = n;
            }

            return false;
        }
    }
}
