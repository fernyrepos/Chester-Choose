using RimWorld;

namespace ChesterChoose
{
    public static class RaidExecutionUtility
    {
        private static readonly float[] PointFloors = { 40f, 60f, 90f, 125f, 175f, 250f };

        public static bool EnsureExecutableRaid(FiringIncident fi)
        {
            if (fi?.def != IncidentDefOf.RaidEnemy || fi.parms == null)
            {
                return true;
            }

            if (CanResolveRaid(fi.parms))
            {
                return true;
            }

            var originalPoints = fi.parms.points;
            for (int i = 0; i < PointFloors.Length; i++)
            {
                if (fi.parms.points < PointFloors[i])
                {
                    fi.parms.points = PointFloors[i];
                    if (CanResolveRaid(fi.parms))
                    {
                        return true;
                    }
                }
            }

            fi.parms.points = originalPoints;
            return false;
        }

        private static bool CanResolveRaid(IncidentParms parms)
        {
            if (parms.target == null || parms.points < 0f)
            {
                return false;
            }

            if (!PawnGroupMakerUtility.TryGetRandomFactionForCombatPawnGroupWeighted(parms, out var faction, null, false, false, false, false))
            {
                return false;
            }

            return faction != null && PawnGroupMakerUtility.CanGenerateAnyNormalGroup(faction, parms.points);
        }
    }
}
