using HarmonyLib;
using RimWorld;
using Verse;

namespace ChesterChoose
{
    [HarmonyPatch(typeof(Storyteller), "TryFire")]
    public static class Storyteller_TryFire_Patch
    {
        public static bool IsBlacklisted(this FiringIncident fi)
        {
            if (fi.def.IsBlacklisted())
            {
                return true;
            }
            if (fi.def.Worker.CanFireNow(fi.parms) is false)
            {
                return true;
            }
            return false;
        }
        public static bool IsBlacklisted(this IncidentDef def)
        {
            foreach (var blacklistDef in DefDatabase<IncidentBlacklistDef>.AllDefs)
            {
                if (blacklistDef.blacklist.Contains(def.defName))
                    return true;
            }
            if (def.hidden)
            {
                return true;
            }
            return false;
        }

        public static bool IsThreatIncident(this IncidentDef def)
        {
            return def.category == IncidentCategoryDefOf.ThreatBig
                || def.category == IncidentCategoryDefOf.ThreatSmall
                || def.category == IncidentCategoryDefOf.DiseaseHuman
                || def.category == DefsOf.DiseaseAnimal
                || def.category == IncidentCategoryDefOf.DeepDrillInfestation
                || def.IsAnomalyIncident
                || def.letterDef == LetterDefOf.ThreatBig
                || def.letterDef == LetterDefOf.NegativeEvent
                || def.letterDef == LetterDefOf.ThreatSmall;
        }

        public static bool Prefix(FiringIncident fi, ref bool __result)
        {
            if (Find.Storyteller?.def != DefsOf.CC_ChesterChoose)
            {
                return true;
            }

            if (State.executingEvents.Contains(fi))
            {
                State.executingEvents.Remove(fi);
                return true;
            }

            if (fi.IsBlacklisted())
            {
                return true;
            }

            var isBad = IsThreatIncident(fi.def);

            if ((isBad && ChesterChooseMod.settings.drawBadEvents) || (isBad is false && ChesterChooseMod.settings.drawOtherEvents))
            {
                var pool = isBad ? CardPool.ThreatsOnly
                    : ChesterChooseMod.settings.badEventsInAllHands ? CardPool.Any : CardPool.NonThreatsOnly;
                var list = State.GenerateRedrawCards(ChesterChooseMod.settings.cardDrawAmount, fi, pool);
                var dialog = new Dialog_ChesterCards(list, false, ChesterChooseMod.settings.allowRedraws ? ChesterChooseMod.settings.redrawAmount : 0, ChesterChooseMod.settings.cardDrawAmount, pool);
                Find.WindowStack.Add(dialog);
                __result = true;
                return false;
            }

            return true;
        }
    }
}
