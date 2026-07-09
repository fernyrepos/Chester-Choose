using HarmonyLib;
using Verse;

namespace ChesterChoose
{
    [HarmonyPatch(typeof(Game), nameof(Game.FinalizeInit))]
    public static class Game_FinalizeInit_Patch
    {
        public static void Postfix()
        {
            State.EnsureDeckWindow();
        }
    }
}
