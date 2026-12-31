using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace BlocksMenu
{
    internal static class CraftMenuTheme
    {
        internal static Color PanelFill => Theme.BG;
        internal static Color CardFill => Theme.BGLight;
        internal static Color PanelBorder => Theme.WindowOutline;

        internal static void DrawPanel(Rect rect, Color fill)
        {
            Rounded.Fill(rect, fill);
            Rounded.Border(rect, PanelBorder);
        }

        internal static void DrawCard(Rect rect, bool selected)
        {
            Rounded.Fill(rect, selected ? Theme.BGGreen : CardFill);
            Rounded.Border(rect, selected ? Theme.HighlightGreen : PanelBorder);
        }

        internal static bool ActionButton(Rect rect, string label, bool selected = false, bool primary = false)
        {
            return CoreWidgets.Button(rect, label, null,
                selected || primary ? Theme.HighlightGreen : Theme.HighlightGray, on: selected, raised: primary);
        }

        internal static void DrawSectionHeading(Rect rect, string label)
        {
            Theme.Label(rect, label, TextAnchor.MiddleLeft, Theme.TitleAccent);
        }
    }
}
