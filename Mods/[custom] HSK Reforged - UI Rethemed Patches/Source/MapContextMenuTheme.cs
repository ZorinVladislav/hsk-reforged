using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace HSKReforgedPatches;

internal static class MapContextMenuTheme
{
    private enum OptionColor
    {
        Background,
        Hover,
        DisabledBackground,
        Text,
        DisabledText
    }

    private static readonly AccessTools.FieldRef<FloatMenu, Color> BaseColor =
        AccessTools.FieldRefAccess<FloatMenu, Color>("baseColor");
    private static readonly ConditionalWeakTable<FloatMenu, object> MapSubmenus = new();
    private static readonly object MapSubmenuMarker = new();
    private static Type vehicleMenuType;
    private static FieldInfo submenuField;

    [ThreadStatic]
    internal static bool DrawingMapMenu;

    internal static void Apply(Harmony harmony)
    {
        const string menu = "Verse.FloatMenu";
        var drawWindow = UiCompatibility.FindMethod(menu, nameof(FloatMenu.DoWindowContents), typeof(Rect));
        var drawOption = UiCompatibility.FindMethod("Verse.FloatMenuOption",
            nameof(FloatMenuOption.DoGUI), typeof(Rect), typeof(bool), typeof(FloatMenu));

        vehicleMenuType = AccessTools.TypeByName("Vehicles.FloatMenuMulti");
        harmony.Patch(drawOption, transpiler: Hook(nameof(UseThemeColors)));
        harmony.Patch(drawWindow, prefix: Hook(nameof(BeginDraw)), finalizer: Hook(nameof(EndDraw)));
        MapContextMenuControls.Apply(harmony);

        var submenu = AccessTools.TypeByName("FloatSubMenus.FloatSubMenu");
        if (submenu != null)
        {
            submenuField = AccessTools.DeclaredField(submenu, "subMenu");
            var open = AccessTools.DeclaredMethod(submenu, "OpenSubMenu", new[] { typeof(FloatMenu), typeof(Vector2) });
            if (submenuField != null && open != null)
                harmony.Patch(open, postfix: Hook(nameof(RegisterSubmenu)));

            var divider = AccessTools.TypeByName("FloatSubMenus.FloatMenuDivider");
            var drawDivider = divider == null ? null : AccessTools.DeclaredMethod(divider,
                nameof(FloatMenuOption.DoGUI), new[] { typeof(Rect), typeof(bool), typeof(FloatMenu) });
            if (drawDivider != null)
                harmony.Patch(drawDivider, transpiler: Hook(nameof(UseThemeColors)));
        }
    }

    private static HarmonyMethod Hook(string name) => new(typeof(MapContextMenuTheme), name);

    private static bool IsMapMenu(FloatMenu menu) =>
        menu is FloatMenuMap || (menu != null
            && (menu.GetType() == vehicleMenuType || MapSubmenus.TryGetValue(menu, out _)));

    private static void RegisterSubmenu(FloatMenuOption __instance, FloatMenu __0)
    {
        if (IsMapMenu(__0) && submenuField.GetValue(__instance) is FloatMenu submenu)
            MapSubmenus.AddOrUpdate(submenu, MapSubmenuMarker);
    }

    private static void BeginDraw(FloatMenu __instance, Rect __0, out bool __state)
    {
        __state = DrawingMapMenu;
        DrawingMapMenu = IsMapMenu(__instance);
        if (!DrawingMapMenu || Event.current?.type != EventType.Repaint
            || __0.width <= 0f || __0.height <= 0f)
            return;

        float alpha = BaseColor(__instance).a;
        Rounded.Fill(__0, WithOpacity(Theme.WindowFill, alpha));
        Rounded.Border(__0, WithOpacity(Theme.WindowOutline, alpha));
    }

    private static void EndDraw(bool __state) => DrawingMapMenu = __state;

    internal static Color WithOpacity(Color color, float alpha)
    {
        color.a *= alpha;
        return color;
    }

    private static IEnumerable<CodeInstruction> UseThemeColors(IEnumerable<CodeInstruction> instructions)
    {
        var colors = new Dictionary<FieldInfo, OptionColor>
        {
            [AccessTools.DeclaredField(typeof(FloatMenuOption), nameof(FloatMenuOption.ColorBGActive))]
                = OptionColor.Background,
            [AccessTools.DeclaredField(typeof(FloatMenuOption), nameof(FloatMenuOption.ColorBGActiveMouseover))]
                = OptionColor.Hover,
            [AccessTools.DeclaredField(typeof(FloatMenuOption), nameof(FloatMenuOption.ColorBGDisabled))]
                = OptionColor.DisabledBackground,
            [AccessTools.DeclaredField(typeof(FloatMenuOption), nameof(FloatMenuOption.ColorTextActive))]
                = OptionColor.Text,
            [AccessTools.DeclaredField(typeof(FloatMenuOption), nameof(FloatMenuOption.ColorTextDisabled))]
                = OptionColor.DisabledText
        };
        var resolveColor = AccessTools.DeclaredMethod(typeof(MapContextMenuTheme), nameof(ResolveColor));
        bool replacedColor = false;

        // Keep the native menu row, including custom controls, tooltips and click handling.
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.opcode != OpCodes.Ldsfld || instruction.operand is not FieldInfo field
                || !colors.TryGetValue(field, out var color))
                continue;

            replacedColor = true;
            yield return new CodeInstruction(OpCodes.Ldarg_3);
            yield return new CodeInstruction(OpCodes.Ldc_I4, (int)color);
            yield return new CodeInstruction(OpCodes.Call, resolveColor);
        }

        if (!replacedColor)
            throw new InvalidOperationException("The native context menu palette could not be located.");
    }

    private static Color ResolveColor(Color original, FloatMenu menu, OptionColor color)
    {
        if (!IsMapMenu(menu))
            return original;

        return color switch
        {
            OptionColor.Background => Color.clear,
            OptionColor.Hover => WithOpacity(Theme.BGLight, original.a),
            OptionColor.DisabledBackground => Color.clear,
            OptionColor.Text => WithOpacity(Theme.TextBright, original.a),
            OptionColor.DisabledText => WithOpacity(Theme.TextDim, original.a),
            _ => original
        };
    }
}
