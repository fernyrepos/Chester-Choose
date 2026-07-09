using HarmonyLib;
using RimWorld;
using Verse;

namespace ChesterChoose
{
    [HarmonyPatch(typeof(Page_SelectStorytellerInGame), nameof(Page_SelectStorytellerInGame.PreClose))]
    public static class Page_SelectStorytellerInGame_PreClose_Patch
    {
        public static void Postfix()
        {
            if (Find.Storyteller?.def == DefsOf.CC_ChesterChoose)
            {
                Find.WindowStack.Add(new Dialog_ChesterSettings());
            }
        }
    }
}
