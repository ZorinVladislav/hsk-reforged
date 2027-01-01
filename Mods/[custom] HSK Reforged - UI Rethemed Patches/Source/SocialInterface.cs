using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace HSKReforgedPatches;

public static class HskSocialInterface
{
    private static readonly ConstructorInfo RelationsWindow =
        AccessTools.TypeByName("SocialInterface.Window_Interactions")?.GetConstructor(Type.EmptyTypes);

    public static bool Show(object selection, IInspectPane pane) =>
        RelationsWindow != null &&
        selection is Pawn pawn &&
        pawn.RaceProps.Humanlike &&
        !pawn.IsCaravanMember() &&
        Find.TickManager?.TicksGame > 0 &&
        ReferenceEquals(Find.Selector?.SingleSelectedThing, pawn);

    public static void Open(object selection, IInspectPane pane)
    {
        if (!Show(selection, pane) ||
            Find.WindowStack.Windows.Any(window => window.GetType() == RelationsWindow.DeclaringType))
            return;

        Find.WindowStack.Add((Window)RelationsWindow.Invoke(null));
    }
}
