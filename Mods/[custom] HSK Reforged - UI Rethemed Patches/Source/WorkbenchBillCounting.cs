using System;
using HarmonyLib;
using ImprovedWorkbenches;
using RimWorld;
using Verse;

namespace HSKReforgedPatches;

internal static class WorkbenchBillCounting
{
    private static Func<Main> getWorkbenchManager;

    internal static void Apply(Harmony harmony)
    {
        var target = UiCompatibility.FindMethod("Verse.RecipeWorkerCounter",
            nameof(RecipeWorkerCounter.CountProducts), typeof(Bill_Production));
        getWorkbenchManager = UiCompatibility.FindMethod("ImprovedWorkbenches.Main", "get_Instance")
            .CreateDelegate<Func<Main>>();
        harmony.Patch(target, prefix: new HarmonyMethod(typeof(WorkbenchBillCounting), nameof(PrepareBill)));
    }

    private static void PrepareBill(Bill_Production __0)
    {
        var bill = __0;
        if (bill == null || bill.repeatMode != BillRepeatModeDefOf.TargetCount
            || bill.recipe?.products is not { Count: > 0 } products
            || products[0]?.thingDef?.CountAsResource != true)
            return;

        // The mod skips its outside-storage count until the bill has this data.
        var manager = getWorkbenchManager();
        if (manager?.ShouldCountOutsideStockpiles == true)
            manager.ExtendedBillDataStorage?.GetOrCreateExtendedDataFor(bill);
    }
}
