using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using HelpTab;
using RimWorld;
using UIRethemed.Core;
using UnityEngine;
using Verse;
using Page = HSKReforgedPatches.WikiRimIndex.Page;
using Kind = HSKReforgedPatches.WikiRimIndex.Kind;

namespace HSKReforgedPatches;

internal sealed class WikiRimBrowser
{
    private static readonly ConditionalWeakTable<MainTabWindow_ModHelp, WikiRimBrowser> Browsers = new();
    private static readonly AccessTools.FieldRef<MainTabWindow_ModHelp, HelpDef> SelectedArticle =
        AccessTools.FieldRefAccess<MainTabWindow_ModHelp, HelpDef>("SelectedHelpDef");
    private static readonly AccessTools.FieldRef<MainTabWindow_ModHelp, Vector2> ArticleScroll =
        AccessTools.FieldRefAccess<MainTabWindow_ModHelp, Vector2>("DisplayScrollPos");
    private static Action<MainTabWindow_ModHelp, Rect> drawOriginalArticle;

    private readonly WikiRimIndex index = new();
    private readonly Stack<Page> back = new();
    private readonly Stack<Page> forward = new();
    private readonly List<DetailRow> details = new();
    private Page selected;
    private List<Page> results;
    private Kind kind;
    private string mod;
    private string query = string.Empty;
    private bool originalArticle;
    private Vector2 resultScroll;
    private Vector2 detailScroll;

    private sealed record DetailRow(string Text, Page Link = null, bool Heading = false);

    internal static void Apply(Harmony harmony)
    {
        const string window = "HelpTab.MainTabWindow_ModHelp";
        drawOriginalArticle = UiCompatibility.FindMethod(window, "DrawDisplayArea", typeof(Rect))
            .CreateDelegate<Action<MainTabWindow_ModHelp, Rect>>();
        var drawWindow = UiCompatibility.FindMethod(window, "DoWindowContents", typeof(Rect));
        var jump = UiCompatibility.FindMethod(window, "JumpTo", typeof(HelpDef));
        harmony.Patch(jump, postfix: new HarmonyMethod(typeof(WikiRimBrowser), nameof(FollowArticle)));
        harmony.Patch(drawWindow, prefix: new HarmonyMethod(typeof(WikiRimBrowser), nameof(DrawWindow)));
    }

    private static void FollowArticle(MainTabWindow_ModHelp __instance, HelpDef __0)
    {
        if (__0 != null)
        {
            var browser = Browsers.GetValue(__instance, static _ => new WikiRimBrowser());
            browser.Navigate(browser.index.Find(__0));
        }
    }

    private static bool DrawWindow(MainTabWindow_ModHelp __instance, Rect __0)
    {
        if (__0.width < 450f || __0.height < 155f)
            return true;

        var browser = Browsers.GetValue(__instance, static _ => new WikiRimBrowser());
        browser.Draw(__instance, __0);
        return false;
    }

    private static string T(string key) => ("HSKWiki_" + key).Translate();

    private void Draw(MainTabWindow_ModHelp window, Rect area)
    {
        var font = Text.Font;
        var anchor = Text.Anchor;
        var color = GUI.color;
        var wrap = Text.WordWrap;
        try
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = false;
            GUI.color = Color.white;
            Rounded.Fill(area, Theme.WindowFill);
            DrawToolbar(new Rect(area.x, area.y, area.width, 30f));

            var body = new Rect(area.x, area.y + 39f, area.width, area.height - 39f);
            float leftWidth = Mathf.Clamp(body.width * 0.34f, 160f, 300f);
            DrawResults(new Rect(body.x, body.y, leftWidth, body.height));
            DrawDetails(window, new Rect(body.x + leftWidth + 8f, body.y, body.width - leftWidth - 8f, body.height));
        }
        finally
        {
            Text.Font = font;
            Text.Anchor = anchor;
            Text.WordWrap = wrap;
            GUI.color = color;
        }
    }

    private void DrawToolbar(Rect bar)
    {
        bool goBack = NavButton(new Rect(bar.x, bar.y, 30f, bar.height), "caret-left", "Back", back.Count > 0);
        bool goForward = NavButton(new Rect(bar.x + 34f, bar.y, 30f, bar.height), "caret-right", "Forward", forward.Count > 0);
        if (goBack)
        {
            forward.Push(selected);
            Select(back.Pop());
        }
        if (goForward)
        {
            back.Push(selected);
            Select(forward.Pop());
        }

        var thing = Find.Selector?.SingleSelectedThing;
        if (NavButton(new Rect(bar.x + 68f, bar.y, 30f, bar.height), "crosshair", "SelectedThing", thing != null))
            Navigate(index.Find(thing.def));

        const string searchControl = "HSKWikiSearch";
        var search = new Rect(bar.x + 105f, bar.y, bar.width - 333f, bar.height);
        GUI.SetNextControlName(searchControl);
        string updated = Widgets.TextField(search, query);
        if (updated != query)
        {
            query = updated;
            InvalidateResults();
        }
        if (query.Length == 0 && GUI.GetNameOfFocusedControl() != searchControl)
        {
            var hint = search.ContractedBy(5f);
            Theme.Label(hint, T("SearchHint").Truncate(hint.width), TextAnchor.MiddleLeft, Theme.TextDim);
        }
        TooltipHandler.TipRegion(search, T("Search"));
        Rounded.Border(search, Theme.WindowOutline);

        var kinds = new Rect(search.xMax + 6f, bar.y, 112f, bar.height);
        if (CoreWidgets.Button(kinds, T(kind.ToString()), null, Theme.HighlightGray))
            Find.WindowStack.Add(new FloatMenu(Enum.GetValues<Kind>().Select(value =>
                new FloatMenuOption(T(value.ToString()), () => { kind = value; InvalidateResults(); })).ToList()));

        var mods = new Rect(kinds.xMax + 6f, bar.y, bar.xMax - kinds.xMax - 6f, bar.height);
        if (CoreWidgets.Button(mods, T(mod == null ? "AllMods" : "Mod"), null, Theme.HighlightGray))
        {
            var options = new List<FloatMenuOption> {
                new(T("AllMods"), () => { mod = null; InvalidateResults(); })
            };
            options.AddRange(index.Mods.Select(value =>
                new FloatMenuOption(value, () => { mod = value; InvalidateResults(); })));
            Find.WindowStack.Add(new FloatMenu(options));
        }
        if (mod != null)
            TooltipHandler.TipRegion(mods, mod);
    }

    private static bool NavButton(Rect rect, string icon, string label, bool enabled) =>
        CoreWidgets.IconButton(rect, CoreWidgets.Icon(icon), T(label), null, enabled: enabled);

    private void InvalidateResults()
    {
        results = null;
        resultScroll = Vector2.zero;
    }

    private void DrawResults(Rect panel)
    {
        const float rowHeight = 42f;
        Rounded.FillBordered(panel, Theme.BGDark, Theme.WindowOutline);
        results ??= index.Search(query, kind, mod);
        var inset = panel.ContractedBy(7f);
        Theme.Label(new Rect(inset.x, inset.y, inset.width, 24f),
            "HSKWiki_Results".Translate(results.Count), TextAnchor.UpperLeft, Theme.TextDim, GameFont.Small);
        var view = new Rect(inset.x, inset.y + 25f, inset.width, inset.height - 25f);
        if (results.Count == 0)
        {
            CoreWidgets.Empty(view, T("Empty"));
            return;
        }

        float contentHeight = results.Count * rowHeight;
        float width = view.width - (contentHeight > view.height ? 17f : 0f);
        Widgets.BeginScrollView(view, ref resultScroll, new Rect(0f, 0f, width, contentHeight));
        try
        {
            int first = Math.Max(0, Mathf.FloorToInt(resultScroll.y / rowHeight));
            int last = Math.Min(results.Count, Mathf.CeilToInt((resultScroll.y + view.height) / rowHeight));
            for (int i = first; i < last; i++)
            {
                var page = results[i];
                var row = new Rect(0f, i * rowHeight, width, rowHeight - 3f);
                if (page == selected || Mouse.IsOver(row))
                    Rounded.Fill(row, page == selected ? Theme.BGBlue : Theme.BGLight);
                DrawIcon(new Rect(4f, row.y + 4f, 30f, 30f), page);
                var title = new Rect(41f, row.y + 1f, width - 44f, 20f);
                Theme.Label(title, page.Title.Truncate(title.width), TextAnchor.UpperLeft, Theme.TextBright, GameFont.Small);
                TooltipHandler.TipRegion(row, page.Title);
                string source = page.ModName.Length == 0 ? T(page.Kind.ToString()) : page.ModName;
                var meta = new Rect(title.x, row.y + 21f, title.width, 17f);
                Theme.Label(meta, source.Truncate(meta.width), TextAnchor.UpperLeft, Theme.TextDim, GameFont.Tiny);
                if (Widgets.ButtonInvisible(row))
                    Navigate(page);
            }
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    private void DrawDetails(MainTabWindow_ModHelp window, Rect panel)
    {
        Rounded.FillBordered(panel, Theme.BG, Theme.WindowOutline);
        var inset = panel.ContractedBy(9f);
        if (selected == null)
        {
            CoreWidgets.Empty(inset, T("Select"));
            return;
        }

        DrawIcon(new Rect(inset.x, inset.y, 45f, 45f), selected);
        var title = new Rect(inset.x + 52f, inset.y, inset.width - 52f, 29f);
        var source = new Rect(title.x, inset.y + 29f, title.width, 22f);
        Theme.Label(title, selected.Title.Truncate(title.width), TextAnchor.UpperLeft, Theme.TextBright, GameFont.Medium);
        Theme.Label(source, selected.ModName.Truncate(source.width), TextAnchor.UpperLeft, Theme.TextDim, GameFont.Small);
        TooltipHandler.TipRegion(title, selected.Title);

        float top = inset.y + 53f;
        if (selected.Article != null)
        {
            var toggle = new Rect(inset.x, top, Mathf.Min(inset.width, 173f), 25f);
            if (CoreWidgets.Button(toggle, T(originalArticle ? "Overview" : "FullArticle"), null, Theme.HighlightGray))
            {
                originalArticle = !originalArticle;
                ArticleScroll(window) = Vector2.zero;
            }
            top += 30f;
        }

        var view = new Rect(inset.x, top, inset.width, Mathf.Max(0f, inset.yMax - top));
        if (view.height <= 0f)
            return;

        if (originalArticle && selected.Article != null)
        {
            SelectedArticle(window) = selected.Article;
            Text.WordWrap = true;
            drawOriginalArticle(window, view);
            return;
        }

        Text.WordWrap = true;
        float width = view.width - 17f;
        string description = selected.Def.description ?? string.Empty;
        float descriptionHeight = description.Length == 0 ? 0f : Text.CalcHeight(description, width) + 10f;
        // A click can navigate to a different article. Finish this scroll group before changing its contents.
        Page destination = null;
        Widgets.BeginScrollView(view, ref detailScroll, new Rect(0f, 0f, width, descriptionHeight + details.Count * 28f));
        try
        {
            if (descriptionHeight > 0f)
                Theme.Label(new Rect(0f, 0f, width, descriptionHeight), description, TextAnchor.UpperLeft, Theme.TextDim, GameFont.Small);

            Text.WordWrap = false;
            for (int i = 0; i < details.Count; i++)
            {
                var row = new Rect(0f, descriptionHeight + i * 28f, width, 25f);
                if (row.yMax < detailScroll.y || row.y > detailScroll.y + view.height)
                    continue;
                var line = details[i];
                if (line.Link != null && Mouse.IsOver(row))
                    Rounded.Fill(row, Theme.BGLight);
                if (line.Link != null)
                    DrawIcon(new Rect(2f, row.y + 2f, 21f, 21f), line.Link);
                var label = line.Link == null ? row : new Rect(28f, row.y, row.width - 28f, row.height);
                var tint = line.Heading ? Theme.TextBright : line.Link == null ? Theme.TextDim : Theme.TextBlue;
                Theme.Label(label, line.Text.Truncate(label.width), TextAnchor.UpperLeft, tint, GameFont.Small);
                TooltipHandler.TipRegion(row, line.Text);
                if (line.Link != null && Widgets.ButtonInvisible(row))
                    destination = line.Link;
            }
        }
        finally
        {
            Widgets.EndScrollView();
        }
        if (destination != null)
            Navigate(destination);
    }

    private static void DrawIcon(Rect rect, Page page)
    {
        if (page.Icon != null)
            Widgets.ThingIcon(rect, page.Icon);
        else
            CoreWidgets.DrawIcon(rect, CoreWidgets.Icon(page.Kind == Kind.Research ? "flask" : "book-open"),
                Theme.TextDim, rect.width * 0.7f);
    }

    private void Navigate(Page page)
    {
        if (page == null || page == selected)
            return;
        if (selected != null)
            back.Push(selected);
        forward.Clear();
        Select(page);
    }

    private void Select(Page page)
    {
        selected = page;
        detailScroll = Vector2.zero;
        details.Clear();
        originalArticle = page.Kind == Kind.Topics && page.Article != null;

        switch (page.Def)
        {
            case ThingDef thing:
                Links("MadeBy", index.MadeBy(thing));
                Links("UsedBy", index.UsedBy(thing));
                Links("Workbench", index.WorkbenchRecipes(thing));
                Links("Research", thing.researchPrerequisites);
                break;
            case RecipeDef recipe:
                if (recipe.products is { Count: > 0 })
                {
                    Section("Products");
                    foreach (var item in recipe.products)
                        Link(index.Find(item.thingDef), " ×" + item.count);
                }
                if (recipe.ingredients is { Count: > 0 })
                {
                    Section("Ingredients");
                    foreach (var ingredient in recipe.ingredients)
                    {
                        var options = WikiRimIndex.IngredientOptions(recipe, ingredient).OrderBy(thing => thing.label).ToArray();
                        if (options.Length == 1)
                            Link(index.Find(options[0]), " ×" + ingredient.GetBaseCount().ToString("0.##"));
                        else
                        {
                            details.Add(new DetailRow(ingredient.filter.Summary + " ×" + ingredient.GetBaseCount().ToString("0.##")));
                            foreach (var option in options)
                                Link(index.Find(option));
                        }
                    }
                }
                Links("Benches", index.Benches(recipe));
                Links("Research", WikiRimIndex.ResearchFor(recipe));
                break;
            case ResearchProjectDef project:
                details.Add(new DetailRow("HSKWiki_ResearchCost".Translate(project.baseCost.ToString("0.##"))));
                Links("Prerequisites", project.prerequisites);
                Links("Unlocks", index.Unlocks(project));
                break;
        }
    }

    private void Section(string key) => details.Add(new DetailRow(T(key), Heading: true));

    private void Links(string heading, IEnumerable<Def> defs)
    {
        if (defs == null)
            return;

        bool started = false;
        foreach (var def in defs)
        {
            var page = index.Find(def);
            if (page == null || page == selected)
                continue;
            if (!started)
            {
                Section(heading);
                started = true;
            }
            Link(page);
        }
    }

    private void Link(Page page, string suffix = "")
    {
        if (page != null)
            details.Add(new DetailRow(page.Title + suffix, page));
    }
}
