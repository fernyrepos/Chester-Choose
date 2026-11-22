using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ChesterChoose
{
    [HarmonyPatch(typeof(RCellFinder), "TryFindRandomPawnEntryCell")]
    public static class RCellFinder_TryFindRandomPawnEntryCell_Patch
    {
        public static void Postfix(ref IntVec3 result, Map map, float roadChance, bool allowFogged, Predicate<IntVec3> extraValidator, ref bool __result)
        {
            if (__result || map == null)
            {
                return;
            }

            if (Find.Storyteller?.def != DefsOf.CC_ChesterChoose)
            {
                return;
            }

            if (TryFindReachableEdgeCell(map, roadChance, allowFogged, extraValidator, out var cell)
                || (!allowFogged && TryFindReachableEdgeCell(map, roadChance, true, extraValidator, out cell)))
            {
                result = cell;
                __result = true;
            }
        }

        private static bool TryFindReachableEdgeCell(Map map, float roadChance, bool allowFogged, Predicate<IntVec3> extraValidator, out IntVec3 cell)
        {
            try
            {
                return CellFinder.TryFindRandomEdgeCellWith(c => IsUsableEntryCell(c, map, allowFogged, extraValidator), map, roadChance, out cell);
            }
            catch (Exception)
            {
                cell = IntVec3.Invalid;
                return false;
            }
        }

        private static bool IsUsableEntryCell(IntVec3 c, Map map, bool allowFogged, Predicate<IntVec3> extraValidator)
        {
            if (!c.Standable(map) || c.GetTerrain(map).dangerous)
            {
                return false;
            }
            if (!allowFogged && c.Fogged(map))
            {
                return false;
            }
            var district = c.GetDistrict(map);
            if (district == null || !district.TouchesMapEdge)
            {
                return false;
            }
            if (!map.reachability.CanReachColony(c))
            {
                return false;
            }
            return extraValidator == null || extraValidator(c);
        }
    }
}
