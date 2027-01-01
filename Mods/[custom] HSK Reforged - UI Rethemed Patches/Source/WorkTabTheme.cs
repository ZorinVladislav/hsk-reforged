using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;

namespace HSKReforgedPatches;

internal static class WorkTabTheme
{
    internal static void Apply(Harmony harmony)
    {
        var window = UiCompatibility.FindMethod(
            "WorkTab.MainTabWindow_WorkTab", "DoWindowContents", typeof(Rect));
        var mainHeader = UiCompatibility.FindMethod(
            "WorkTab.PawnColumnWorker_WorkType", "get_DefaultHeaderColor");
        var taskHeader = UiCompatibility.FindMethod(
            "WorkTab.PawnColumnWorker_WorkGiver", "get_DefaultHeaderColor");
        var orientedHeader = UiCompatibility.FindMethod(
            "WorkTab.AbstractPawnColumnWorker", "get_OrientedHeaderColor");
        var orientedTaskHeader = UiCompatibility.FindMethod(
            "WorkTab.PawnColumnWorker_WorkGiver", "get_OrientedHeaderColor");
        var priority = UiCompatibility.FindMethod(
            "WorkTab.DrawUtilities", "DrawPriority", typeof(Rect), typeof(int), typeof(bool));

        harmony.Patch(window, prefix: Hook(nameof(DrawSurface)));
        harmony.Patch(mainHeader, postfix: Hook(nameof(MainLabel)));
        harmony.Patch(orientedHeader, postfix: Hook(nameof(MainLabel)));
        harmony.Patch(taskHeader, postfix: Hook(nameof(TaskLabel)));
        harmony.Patch(orientedTaskHeader, postfix: Hook(nameof(TaskLabel)));
        harmony.Patch(priority, prefix: Hook(nameof(DrawPriorityOutline)));
    }

    private static HarmonyMethod Hook(string name) =>
        new(typeof(WorkTabTheme), name);

    private static void DrawSurface(Rect __0)
    {
        if (Event.current.type == EventType.Repaint && __0.width > 0 && __0.height > 0)
            Rounded.Fill(__0, Theme.BG);
    }

    private static void MainLabel(ref Color __result) => __result = Theme.TextBright;

    private static void TaskLabel(ref Color __result) => __result = Theme.TextDim;

    // The existing worker draws the priority, current job and schedule markers.
    private static void DrawPriorityOutline(Rect __0, int __1)
    {
        if (Event.current.type != EventType.Repaint || __1 <= 0)
            return;

        Rounded.Border(__0, Theme.BGLight);
    }
}
