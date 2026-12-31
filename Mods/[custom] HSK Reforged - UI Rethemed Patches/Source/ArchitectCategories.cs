using System.Collections.Generic;
using ArchitectSense;
using HarmonyLib;
using RimWorld;
using Verse;

namespace HSKReforgedPatches;

internal static class ArchitectCategories
{
    internal static void Apply(Harmony harmony)
    {
        var collect = UiCompatibility.FindMethod(
            "UIRethemed.Architect.DesignatorCode", "Collect",
            typeof(DesignationCategoryDef), typeof(List<Designator>));
        harmony.Patch(collect, postfix: new HarmonyMethod(
            typeof(ArchitectCategories), nameof(ExpandSubcategories)));
        Log.Message("[HSK Reforged Patches] UI Rethemed Architect can read ArchitectSense subcategories.");
    }

    // Undo ArchitectSense's grouping only in the themed window's working list.
    // The existing building commands retain HSK's visibility, placement and material rules.
    private static void ExpandSubcategories(List<Designator> __1)
    {
        for (int index = __1.Count - 1; index >= 0; index--)
        {
            if (__1[index] is not Designator_SubCategory group || !group.Visible)
                continue;

            var buildings = new List<Designator>();
            foreach (var building in group.ValidSubDesignators)
            {
                if (building.Visible && !__1.Contains(building) && !buildings.Contains(building))
                    buildings.Add(building);
            }

            if (buildings.Count == 0)
                continue;

            __1.RemoveAt(index);
            __1.InsertRange(index, buildings);
        }
    }
}
