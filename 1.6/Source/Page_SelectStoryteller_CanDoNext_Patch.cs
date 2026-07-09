using HarmonyLib;
using RimWorld;
using Verse;

namespace ChesterChoose
{
    [HarmonyPatch(typeof(Page_SelectStoryteller), "CanDoNext")]
    public static class Page_SelectStoryteller_CanDoNext_Patch
    {
        public static void Postfix(Page_SelectStoryteller __instance, ref bool __result)
        {
            if (__result && __instance.storyteller == DefsOf.CC_ChesterChoose)
            {
                Find.WindowStack.Add(new Dialog_ChesterSettings(__instance));
                __result = false;
            }
        }
    }
}
