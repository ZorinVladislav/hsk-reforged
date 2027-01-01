using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;

namespace HSKReforgedPatches;

internal static class ScenarioMultiplierEditor
{
    private static readonly AccessTools.FieldRef<ScenPart_StatFactor, StatDef> Stat =
        AccessTools.FieldRefAccess<ScenPart_StatFactor, StatDef>("stat");
    private static readonly AccessTools.FieldRef<FloatMenu, List<FloatMenuOption>> Options =
        AccessTools.FieldRefAccess<FloatMenu, List<FloatMenuOption>>("options");

    internal static void Apply(Harmony harmony) =>
        harmony.Patch(AccessTools.DeclaredMethod(typeof(ScenPart_StatFactor), nameof(ScenPart_StatFactor.DoEditInterface)),
            transpiler: new HarmonyMethod(typeof(ScenarioMultiplierEditor), nameof(DrawEditor)));

    private static IEnumerable<CodeInstruction> DrawEditor(IEnumerable<CodeInstruction> instructions)
    {
        var editor = instructions.ToList();
        var addWindow = AccessTools.Method(typeof(WindowStack), nameof(WindowStack.Add), new[] { typeof(Window) });
        if (editor.Count(i => i.Calls(addWindow)) != 1)
        {
            Log.Warning("[HSK UI] Could not locate the scenario multiplier menu. Using the original editor.");
            return editor;
        }

        var button = AccessTools.Method(typeof(Widgets), nameof(Widgets.ButtonText),
            new[] { typeof(Rect), typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(TextAnchor?) });
        bool hasSingleButton = editor.Count(i => i.Calls(button)) == 1;
        var result = new List<CodeInstruction>();
        foreach (var instruction in editor)
        {
            if (instruction.Calls(addWindow) || (hasSingleButton && instruction.Calls(button)))
            {
                string method = instruction.Calls(addWindow) ? nameof(OpenPicker) : nameof(DrawStatButton);
                var part = new CodeInstruction(OpCodes.Ldarg_0);
                part.MoveLabelsFrom(instruction);
                part.MoveBlocksFrom(instruction);
                result.Add(part);
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.DeclaredMethod(typeof(ScenarioMultiplierEditor), method);
            }
            else if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
                && instruction.operand is MethodInfo method && method.DeclaringType == typeof(Widgets)
                && method.Name == nameof(Widgets.TextFieldNumeric) && method.IsGenericMethod
                && method.GetGenericArguments()[0] == typeof(float) && method.GetParameters().Length == 5)
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.DeclaredMethod(typeof(ScenarioMultiplierEditor), nameof(DrawNumber));
            }

            result.Add(instruction);
        }

        return result;
    }

    private static bool DrawStatButton(Rect rect, string label, bool drawBackground, bool doMouseoverSound,
        bool active, TextAnchor? anchor, ScenPart_StatFactor part)
    {
        if (!active)
            return Widgets.ButtonText(rect, label, drawBackground, doMouseoverSound, active, anchor);

        var stat = Stat(part);
        string title = stat == null ? label : DisplayName(stat);
        if (stat != null && Mouse.IsOver(rect))
            TooltipHandler.TipRegion(rect, () => $"{title}\n{StatDetails(stat)}\n\n{stat.defName}", stat.GetHashCode());

        return CoreWidgets.Button(rect, title, null, Theme.HighlightGray);
    }

    private static void DrawNumber(Rect rect, ref float value, ref string buffer, float min, float max)
    {
        Widgets.TextFieldNumeric(rect, ref value, ref buffer, min, max);
        if (Event.current.type == EventType.Repaint)
            Rounded.Border(rect, Theme.WindowOutline);
        if (Mouse.IsOver(rect))
            TooltipHandler.TipRegion(rect, "HSKScenario_MultiplierTip".Translate().ToString());
    }

    private static void OpenPicker(WindowStack stack, Window window, ScenPart_StatFactor part)
    {
        if (window is FloatMenu menu && window.GetType() == typeof(FloatMenu)
            && !menu.givesColonistOrders && menu.onCloseCallback == null)
        {
            var options = Options(menu);
            if (options.Count > 0 && options.All(option => option.extraPartOnGUI == null && option.mouseoverGuiAction == null))
            {
                var choices = options.Select(option => new Choice(option, CapturedStat(option))).ToList();
                if (choices.Any(choice => choice.Stat != null))
                {
                    stack.Add(new ScenarioStatPicker(menu, choices, Stat(part)));
                    return;
                }
            }
        }
        stack.Add(window);
    }

    // The scenario selector's option delegate captures the exact StatDef it writes.
    // Reading it keeps the original set of options and avoids matching by translated labels.
    private static StatDef CapturedStat(FloatMenuOption option)
    {
        var target = option.action?.Target;
        if (target == null)
            return null;

        var fields = target.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var statFields = fields.Where(field => field.FieldType == typeof(StatDef)).ToArray();
        return statFields.Length == 1 ? statFields[0].GetValue(target) as StatDef : null;
    }

    private static string DisplayName(StatDef stat)
    {
        if (Translator.TryTranslate($"HSKScenarioStat_{stat.defName}_Name", out var label))
            return label.ToString();

        var translated = stat.LabelForFullStatListCap;
        return translated.NullOrEmpty() ? stat.defName : translated;
    }

    private static string StatDetails(StatDef stat)
    {
        string details = Translator.TryTranslate($"HSKScenarioStat_{stat.defName}_Detail", out var description)
            ? description.ToString() : stat.description;
        return details.NullOrEmpty() ? "HSKScenario_NoDescription".Translate().ToString() : details.Replace("\\n", "\n");
    }

    private sealed record Choice(FloatMenuOption Option, StatDef Stat)
    {
        internal string Title => Stat == null ? Option.Label : DisplayName(Stat);
        internal string Category => Stat?.category?.LabelCap.ToString();
        internal string Source => Stat?.modContentPack?.Name;
        internal string Context => string.Join(" · ", new[] { Category, Source }.Where(s => !s.NullOrEmpty()));
    }

    private sealed class ScenarioStatPicker : ThemedPopup
    {
        private readonly FloatMenu menu;
        private readonly List<Choice> choices;
        private readonly Dictionary<Choice, string> captions;
        private readonly Dictionary<Choice, string> searchTexts;
        private List<Choice> matches;
        private Choice selected;
        private string query = string.Empty;
        private string lastQuery = string.Empty;
        private Vector2 listScroll;
        private Vector2 detailScroll;

        internal ScenarioStatPicker(FloatMenu menu, List<Choice> choices, StatDef current)
        {
            this.menu = menu;
            AsDialog();
            this.choices = choices.OrderBy(choice => choice.Title, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(choice => choice.Stat?.defName, StringComparer.Ordinal).ToList();
            var titles = choices.GroupBy(choice => choice.Title, StringComparer.CurrentCultureIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.CurrentCultureIgnoreCase);
            captions = choices.ToDictionary(choice => choice, choice =>
                titles[choice.Title] == 1 || choice.Stat == null ? choice.Title
                    : $"{choice.Title} · {choice.Stat.defName}");
            searchTexts = choices.ToDictionary(choice => choice, choice =>
                $"{choice.Title}\n{choice.Option.Label}\n{choice.Context}\n{choice.Stat?.defName}");
            matches = this.choices;
            selected = current == null ? null : choices.FirstOrDefault(choice => choice.Stat == current);
        }

        public override Vector2 InitialSize => new(Mathf.Min(900f, UI.screenWidth - 24f), Mathf.Min(640f, UI.screenHeight - 24f));

        protected override void Contents(Rect inRect)
        {
            var body = TitleBar(inRect, CoreWidgets.Icon("sliders"), "HSKScenario_PickerTitle".Translate(), null, null);
            var search = new Rect(body.x, body.y, body.width, 32f);
            SearchField.Draw(search, ref query, "HSKScenarioStatSearchField", "HSKScenario_Search".Translate());
            if (query != lastQuery)
            {
                string[] words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                matches = words.Length == 0 ? choices : choices.Where(choice => words.All(word =>
                    searchTexts[choice].Contains(word, StringComparison.CurrentCultureIgnoreCase))).ToList();
                lastQuery = query;
                listScroll = Vector2.zero;
                if (!matches.Contains(selected))
                {
                    selected = null;
                    detailScroll = Vector2.zero;
                }
            }

            var content = new Rect(body.x, search.yMax + 8f, body.width, body.yMax - search.yMax - 8f);
            if (content.width >= 640f)
            {
                float listWidth = Mathf.Floor(content.width * 0.53f);
                DrawList(new Rect(content.x, content.y, listWidth, content.height));
                DrawDetails(new Rect(content.x + listWidth + 8f, content.y, content.width - listWidth - 8f, content.height));
            }
            else
            {
                float listHeight = Mathf.Floor(content.height * 0.53f);
                DrawList(new Rect(content.x, content.y, content.width, listHeight));
                DrawDetails(new Rect(content.x, content.y + listHeight + 8f, content.width, content.height - listHeight - 8f));
            }
        }

        private void DrawList(Rect rect)
        {
            Rounded.Fill(rect, Theme.BGDark);
            if (matches.Count == 0)
            {
                CoreWidgets.Empty(rect, "HSKScenario_NoResults".Translate());
                return;
            }

            const float stride = 49f;
            float width = rect.width - (matches.Count * stride > rect.height ? 16f : 0f);
            Widgets.BeginScrollView(rect, ref listScroll, new Rect(0f, 0f, width, matches.Count * stride));
            try
            {
                int first = Mathf.Clamp(Mathf.FloorToInt(listScroll.y / stride), 0, matches.Count);
                int last = Mathf.Min(matches.Count, first + Mathf.CeilToInt(rect.height / stride) + 1);
                for (int i = first; i < last; i++)
                {
                    var choice = matches[i];
                    var row = new Rect(4f, i * stride + 2f, width - 8f, stride - 4f);
                    bool current = ReferenceEquals(selected, choice);
                    if (current || Mouse.IsOver(row))
                        Rounded.Fill(row, current ? Theme.BGGreen : Theme.BGLight);

                    Theme.LabelTruncated(new Rect(row.x + 8f, row.y + 2f, row.width - 16f, 23f),
                        captions[choice], TextAnchor.MiddleLeft, choice.Option.Disabled ? Theme.TextDim : Theme.TextBright);
                    Theme.LabelTruncated(new Rect(row.x + 8f, row.y + 24f, row.width - 16f, 18f),
                        choice.Context, TextAnchor.MiddleLeft, Theme.TextDim, GameFont.Tiny);
                    if (Widgets.ButtonInvisible(row))
                    {
                        selected = choice;
                        detailScroll = Vector2.zero;
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawDetails(Rect rect)
        {
            Rounded.Fill(rect, Theme.BG);
            Rounded.Border(rect, Theme.WindowOutline);
            if (selected == null)
            {
                CoreWidgets.Empty(rect, "HSKScenario_SelectToPreview".Translate());
                return;
            }

            var option = selected.Option;
            var inner = rect.ContractedBy(12f);
            var apply = new Rect(inner.x, inner.yMax - 32f, inner.width, 32f);
            var details = new Rect(inner.x, inner.y, inner.width, Mathf.Max(0f, apply.y - inner.y - 8f));
            string description = selected.Stat != null ? StatDetails(selected.Stat) : string.Empty;
            float textWidth = Mathf.Max(1f, details.width - 16f);
            GameFont oldFont = Text.Font;
            Text.Font = GameFont.Small;
            float titleHeight = Text.CalcHeight(selected.Title, textWidth);
            float infoHeight = Text.CalcHeight(description, textWidth);
            Text.Font = oldFont;
            float contentHeight = titleHeight + infoHeight + 64f;
            Widgets.BeginScrollView(details, ref detailScroll, new Rect(0f, 0f, textWidth, contentHeight));
            try
            {
                Theme.Label(new Rect(0f, 0f, textWidth, titleHeight), selected.Title, TextAnchor.UpperLeft, Theme.TextBright);
                Theme.LabelTruncated(new Rect(0f, titleHeight + 4f, textWidth, 20f),
                    selected.Context, TextAnchor.MiddleLeft, Theme.TextDim, GameFont.Tiny);
                Theme.Label(new Rect(0f, titleHeight + 30f, textWidth, infoHeight),
                    description, TextAnchor.UpperLeft, Theme.TextBright);
                if (selected.Stat != null)
                    Theme.LabelTruncated(new Rect(0f, titleHeight + infoHeight + 36f, textWidth, 20f),
                        selected.Stat.defName, TextAnchor.MiddleLeft, Theme.TextDim, GameFont.Tiny);
            }
            finally
            {
                Widgets.EndScrollView();
            }

            if (option.Disabled)
                Theme.Label(apply, "HSKScenario_Unavailable".Translate(), TextAnchor.MiddleCenter, Theme.TextDim);
            else if (CoreWidgets.Button(apply, "HSKScenario_Select".Translate(), null, Theme.HighlightGreen, raised: true))
            {
                Close(doCloseSound: false);
                option.Chosen(false, menu);
            }
        }
    }
}
