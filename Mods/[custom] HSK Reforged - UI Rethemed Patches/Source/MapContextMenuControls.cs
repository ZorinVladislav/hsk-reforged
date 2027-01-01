using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace HSKReforgedPatches;

internal static class MapContextMenuControls
{
    private static Texture2D normalButton;
    private static Texture2D hoveredButton;
    private static Texture2D pressedButton;
    private static Texture2D subtleButton;

    internal static void Apply(Harmony harmony)
    {
        const string widgets = "Verse.Widgets";
        normalButton = GetAtlas("ButtonBGAtlas");
        hoveredButton = GetAtlas("ButtonBGAtlasMouseover");
        pressedButton = GetAtlas("ButtonBGAtlasClick");
        subtleButton = GetAtlas("ButtonSubtleAtlas");
        var atlas = Hook(nameof(DrawButtonAtlas));
        harmony.Patch(UiCompatibility.FindMethod(widgets, nameof(Widgets.DrawAtlas),
            typeof(Rect), typeof(Texture2D)), prefix: atlas);
        harmony.Patch(UiCompatibility.FindMethod(widgets, nameof(Widgets.DrawAtlas),
            typeof(Rect), typeof(Texture2D), typeof(bool)), prefix: atlas);
        harmony.Patch(UiCompatibility.FindMethod(widgets, nameof(Widgets.ButtonImage),
            typeof(Rect), typeof(Texture2D), typeof(Color), typeof(Color), typeof(bool), typeof(string)),
            prefix: Hook(nameof(DrawImageButtonBackground)));
        harmony.Patch(UiCompatibility.FindMethod(widgets, "CheckboxDraw", typeof(float), typeof(float),
            typeof(bool), typeof(bool), typeof(float), typeof(Texture2D), typeof(Texture2D)),
            prefix: Hook(nameof(DrawCheckbox)));

        var forceOption = AccessTools.TypeByName("AchtungMod.ForcedMultiFloatMenuOption");
        var drawForce = forceOption == null ? null : AccessTools.DeclaredMethod(forceOption,
            "RenderExtraPartOnGui", new[] { typeof(Rect) });
        if (drawForce != null)
            harmony.Patch(drawForce, transpiler: Hook(nameof(StyleForceButton)));
    }

    private static Texture2D GetAtlas(string name) =>
        AccessTools.DeclaredField(typeof(Widgets), name)?.GetValue(null) as Texture2D;

    private static HarmonyMethod Hook(string name) => new(typeof(MapContextMenuControls), name);

    private static bool RepaintingMenu =>
        MapContextMenuTheme.DrawingMapMenu && Event.current?.type == EventType.Repaint;

    private static bool DrawButtonAtlas(Rect __0, Texture2D __1)
    {
        if (!RepaintingMenu || __1 == null)
            return true;

        Color fill;
        if (__1 == pressedButton)
            fill = Theme.BGBlue;
        else if (__1 == hoveredButton)
            fill = Theme.BGLight;
        else if (__1 == normalButton || __1 == subtleButton)
            fill = Theme.BGDark;
        else
            return true;

        DrawButtonFrame(__0, fill);
        return false;
    }

    private static void DrawImageButtonBackground(Rect __0)
    {
        if (RepaintingMenu)
            DrawButtonFrame(__0, Mouse.IsOver(__0) && GUI.enabled ? Theme.BGLight : Theme.BGDark);
    }

    private static bool DrawCheckbox(float __0, float __1, bool __2, bool __3, float __4,
        Texture2D __5, Texture2D __6)
    {
        if (!RepaintingMenu || __5 != null || __6 != null)
            return true;

        var box = new Rect(__0, __1, __4, __4).ContractedBy(2f);
        DrawButtonFrame(box, __2 && !__3 ? Theme.BGGreen : Theme.BGDark);
        if (__2)
        {
            var color = __3 ? Theme.TextDim : Theme.TextGreen;
            CoreWidgets.DrawIcon(box, CoreWidgets.Icon("check"),
                MapContextMenuTheme.WithOpacity(color, GUI.color.a), box.width * 0.75f);
        }
        return false;
    }

    private static IEnumerable<CodeInstruction> StyleForceButton(IEnumerable<CodeInstruction> instructions)
    {
        var drawTexture = AccessTools.Method(typeof(GUI), nameof(GUI.DrawTexture),
            new[] { typeof(Rect), typeof(Texture), typeof(ScaleMode) });
        var themedDraw = AccessTools.DeclaredMethod(typeof(MapContextMenuControls), nameof(DrawForceButton));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(drawTexture))
                instruction.operand = themedDraw;
            yield return instruction;
        }
    }

    private static void DrawForceButton(Rect rect, Texture icon, ScaleMode scaleMode)
    {
        if (RepaintingMenu)
            DrawButtonFrame(rect.ExpandedBy(2f), Theme.BGDark);
        GUI.DrawTexture(rect, icon, scaleMode);
    }

    private static void DrawButtonFrame(Rect rect, Color fill)
    {
        float alpha = GUI.color.a;
        Rounded.FillBordered(rect, MapContextMenuTheme.WithOpacity(fill, alpha),
            MapContextMenuTheme.WithOpacity(Theme.WindowOutline, alpha));
    }
}
