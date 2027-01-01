using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace HSKReforgedPatches;

[StaticConstructorOnStartup]
internal static class UiCompatibility
{
    private const string HarmonyId = "hskreforged.patches.ui";

    static UiCompatibility()
    {
        bool mainBar = ModsConfig.IsActive("lazyfridaystudio.uirethemed.mainbar");
        bool letters = ModsConfig.IsActive("lazyfridaystudio.uirethemed.notifications")
            && ModsConfig.IsActive("jaxe.rimhud");
        bool architect = ModsConfig.IsActive("lazyfridaystudio.uirethemed.architect");
        bool fluffyWork = ModsConfig.IsActive("fluffy.worktab");
        bool betterWorkbench = ModsConfig.IsActive("falconne.bwm");
        bool wikiRim = ModsConfig.IsActive("mlie.wikirim");
        LongEventHandler.ExecuteWhenFinished(() =>
        {
            var harmony = new Harmony(HarmonyId);
            Install("Scenario stat multipliers", () => ScenarioMultiplierEditor.Apply(harmony));
            Install("Map context menus", () => MapContextMenuTheme.Apply(harmony));
            if (betterWorkbench)
                Install("Better Workbench Management / target counts", () => WorkbenchBillCounting.Apply(harmony));
            if (wikiRim)
                Install("WikiRim", () => WikiRimBrowser.Apply(harmony));
            if (architect)
                Install("Architect / ArchitectSense", () => ArchitectCategories.Apply(harmony));
            if (mainBar)
                Install("Main Bar", () => SpeedMenu.Apply(harmony));
            if (letters)
                Install("Notifications / RimHUD", () => LetterDrawing.Apply(harmony));
            if (fluffyWork)
                Install("Work Tab", () => WorkTabTheme.Apply(harmony));
        });
    }

    private static void Install(string name, Action apply)
    {
        try
        {
            apply();
        }
        catch (Exception exception)
        {
            Log.Warning($"[HSK Reforged Patches] {name}: {exception}");
        }
    }

    internal static MethodInfo FindMethod(string type, string name, params Type[] parameters)
    {
        var declaringType = AccessTools.TypeByName(type)
            ?? throw new TypeLoadException(type);
        return AccessTools.DeclaredMethod(declaringType, name, parameters)
            ?? throw new MissingMethodException(type, name);
    }
}

internal static class SpeedMenu
{
    private static Action<Rect> openHskMenu;
    private static Func<bool> hasOtherMenu;

    internal static void Apply(Harmony harmony)
    {
        var rect = typeof(Rect);
        var config = UiCompatibility.FindMethod("SK.TimeControls", "DoConfigGUI", rect);
        const string speedMenuType = "UIRethemed.MainBar.SmartSpeedCompat";
        var hook = UiCompatibility.FindMethod(speedMenuType, "EventSpeedMenu", rect);
        var otherMenu = UiCompatibility.FindMethod(speedMenuType, "get_HasEventSpeedMenu");
        openHskMenu = config.CreateDelegate<Action<Rect>>();
        hasOtherMenu = otherMenu.CreateDelegate<Func<bool>>();
        harmony.Patch(hook, prefix: new HarmonyMethod(typeof(SpeedMenu), nameof(OnSpeedMenu)));
        Log.Message("[HSK Reforged Patches] HSK speed menu connected to UI Rethemed.");
    }

    // Main Bar invokes this hook for both its compact speed button and separated speed buttons.
    private static void OnSpeedMenu(Rect __0)
    {
        var input = Event.current;
        if (input?.type == EventType.MouseDown && input.button == 1
            && Mouse.IsOver(__0) && !hasOtherMenu())
            openHskMenu(__0);
    }
}

internal static class LetterDrawing
{
    private delegate bool RimHudPrefix(LetterStack stack, ref float baseY);

    private static RimHudPrefix drawRimHudLetters;
    private static Func<bool> themedLettersEnabled;

    internal static void Apply(Harmony harmony)
    {
        var target = UiCompatibility.FindMethod("Verse.LetterStack", "LettersOnGUI",
            typeof(float));
        var patches = Harmony.GetPatchInfo(target);
        var rimHud = patches?.Prefixes.SingleOrDefault(p =>
            p.PatchMethod.DeclaringType?.FullName == "RimHUD.Access.Patch.Verse_LetterStack_LettersOnGUI"
            && p.PatchMethod.Name == "Prefix");
        if (rimHud == null)
            throw new InvalidOperationException("The RimHUD prefix on LettersOnGUI was not installed.");
        if (!patches.Prefixes.Any(p =>
            p.PatchMethod.DeclaringType?.FullName == "UIRethemed.Notifications.Patch_LetterStack_LettersOnGUI"))
            throw new InvalidOperationException("The Notifications prefix on LettersOnGUI was not installed.");

        var letters = UiCompatibility.FindMethod("UIRethemed.Notifications.Parts", "get_LettersOn");
        themedLettersEnabled = letters.CreateDelegate<Func<bool>>();
        drawRimHudLetters = rimHud.PatchMethod.CreateDelegate<RimHudPrefix>();
        var replacement = AccessTools.DeclaredMethod(typeof(LetterDrawing), nameof(DrawLetters));
        harmony.Patch(target, prefix: new HarmonyMethod(replacement)
        {
            priority = rimHud.priority,
            before = rimHud.before,
            after = rimHud.after
        });
        try
        {
            harmony.Unpatch(target, rimHud.PatchMethod);
        }
        catch
        {
            harmony.Unpatch(target, replacement);
            throw;
        }

        Log.Message("[HSK Reforged Patches] RimHUD compression follows the Notifications letters setting.");
    }

    private static bool DrawLetters(LetterStack __instance, ref float __0)
    {
        return themedLettersEnabled() || drawRimHudLetters(__instance, ref __0);
    }
}
