using RimWorld;

namespace ChesterChoose
{
    public enum CardPool
    {
        Any,
        ThreatsOnly,
        NonThreatsOnly
    }

    public static class CardPoolUtility
    {
        public static bool Allows(this CardPool pool, IncidentDef def)
        {
            switch (pool)
            {
                case CardPool.ThreatsOnly:
                    return def.IsThreatIncident();
                case CardPool.NonThreatsOnly:
                    return def.IsThreatIncident() is false;
                default:
                    return true;
            }
        }
    }
}
