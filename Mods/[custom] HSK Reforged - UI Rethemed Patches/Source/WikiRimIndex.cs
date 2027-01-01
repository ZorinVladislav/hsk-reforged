using System;
using System.Collections.Generic;
using System.Linq;
using HelpTab;
using RimWorld;
using Verse;

namespace HSKReforgedPatches;

internal sealed class WikiRimIndex
{
    internal enum Kind { All, Things, Recipes, Research, Topics }

    internal sealed record Page(Def Def, HelpDef Article, Kind Kind, string Title, string ModName)
    {
        internal ThingDef Icon => Def as ThingDef ?? Article?.secondaryKeyDef as ThingDef
            ?? (Def as RecipeDef)?.products?.FirstOrDefault()?.thingDef;

        internal int SearchRank(string[] terms)
        {
            if (terms.Length == 0)
                return 0;

            string query = string.Join(" ", terms);
            if (string.Equals(Title, query, StringComparison.OrdinalIgnoreCase))
                return 0;
            if (Title.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                return 1;

            int rank = 2;
            foreach (string term in terms)
            {
                if (Title.Contains(term, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!Def.defName.Contains(term, StringComparison.OrdinalIgnoreCase)
                    && !ModName.Contains(term, StringComparison.OrdinalIgnoreCase))
                    return -1;
                rank = 3;
            }
            return rank;
        }
    }

    private readonly Dictionary<Def, Page> pages = new();
    private readonly Dictionary<HelpDef, Page> articles = new();
    private readonly Dictionary<ThingDef, List<RecipeDef>> madeBy = new();
    private readonly Dictionary<ThingDef, List<RecipeDef>> usedBy = new();
    private readonly Dictionary<ThingDef, List<RecipeDef>> madeAt = new();
    private readonly Dictionary<RecipeDef, List<ThingDef>> benches = new();
    private readonly Dictionary<ResearchProjectDef, List<Def>> unlocks = new();
    internal IReadOnlyList<string> Mods { get; }

    internal WikiRimIndex()
    {
        foreach (var article in DefDatabase<HelpDef>.AllDefsListForReading)
        {
            var def = article.keyDef ?? article;
            var page = MakePage(def, article);
            articles[article] = page;
            pages.TryAdd(def, page);
        }

        foreach (var thing in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (!pages.ContainsKey(thing) && (thing.category == ThingCategory.Item || thing.designationCategory != null))
                Find(thing);
            foreach (var recipe in thing.recipes ?? Enumerable.Empty<RecipeDef>())
                Add(benches, recipe, thing);
            foreach (var project in thing.researchPrerequisites ?? Enumerable.Empty<ResearchProjectDef>())
                Add(unlocks, project, thing);
        }

        foreach (var recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
        {
            Find(recipe);
            foreach (var product in recipe.products ?? Enumerable.Empty<ThingDefCountClass>())
                Add(madeBy, product?.thingDef, recipe);
            foreach (var ingredient in recipe.ingredients ?? Enumerable.Empty<IngredientCount>())
                foreach (var thing in IngredientOptions(recipe, ingredient))
                    Add(usedBy, thing, recipe);
            foreach (var bench in recipe.recipeUsers ?? Enumerable.Empty<ThingDef>())
                Add(benches, recipe, bench);
            foreach (var bench in Benches(recipe))
                Add(madeAt, bench, recipe);
            foreach (var project in ResearchFor(recipe))
                Add(unlocks, project, recipe);
        }

        foreach (var project in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
        {
            Find(project);
            foreach (var prerequisite in project.prerequisites ?? Enumerable.Empty<ResearchProjectDef>())
                Add(unlocks, prerequisite, project);
        }

        Mods = pages.Values.Select(p => p.ModName).Where(m => m.Length > 0)
            .Distinct().OrderBy(m => m, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    internal Page Find(Def def)
    {
        if (def == null)
            return null;
        if (def is HelpDef article && articles.TryGetValue(article, out var fromArticle))
            return fromArticle;
        if (!pages.TryGetValue(def, out var page))
            pages[def] = page = MakePage(def, null);
        return page;
    }

    private static Page MakePage(Def def, HelpDef article)
    {
        var kind = def switch
        {
            ThingDef => Kind.Things,
            RecipeDef => Kind.Recipes,
            ResearchProjectDef => Kind.Research,
            _ => Kind.Topics
        };
        string title = def.LabelCap.ToString();
        return new Page(def, article, kind, string.IsNullOrWhiteSpace(title) ? def.defName : title,
            def.modContentPack?.Name ?? article?.category?.ModName ?? string.Empty);
    }

    internal List<Page> Search(string query, Kind kind, string mod)
    {
        var terms = query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        return pages.Values.Concat(articles.Values).Distinct()
            .Where(p => (kind == Kind.All || p.Kind == kind) && (mod == null || p.ModName == mod))
            .Select(p => (page: p, score: p.SearchRank(terms)))
            .Where(match => match.score >= 0)
            .OrderBy(match => match.score).ThenBy(match => match.page.Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(match => match.page.Def.defName, StringComparer.Ordinal)
            .Select(match => match.page).ToList();
    }

    internal IEnumerable<RecipeDef> MadeBy(ThingDef thing) => Links(madeBy, thing);
    internal IEnumerable<RecipeDef> UsedBy(ThingDef thing) => Links(usedBy, thing);
    internal IEnumerable<RecipeDef> WorkbenchRecipes(ThingDef thing) => Links(madeAt, thing);
    internal IEnumerable<ThingDef> Benches(RecipeDef recipe) => Links(benches, recipe);
    internal IEnumerable<Def> Unlocks(ResearchProjectDef project) => Links(unlocks, project);

    internal static IEnumerable<ThingDef> IngredientOptions(RecipeDef recipe, IngredientCount ingredient) =>
        ingredient?.filter?.AllowedThingDefs.Where(thing => recipe.fixedIngredientFilter?.Allows(thing) != false)
            ?? Enumerable.Empty<ThingDef>();

    internal static IEnumerable<ResearchProjectDef> ResearchFor(RecipeDef recipe)
    {
        var projects = recipe.researchPrerequisites ?? Enumerable.Empty<ResearchProjectDef>();
        return recipe.researchPrerequisite == null ? projects : projects.Prepend(recipe.researchPrerequisite).Distinct();
    }

    private static IEnumerable<T> Links<TKey, T>(Dictionary<TKey, List<T>> index, TKey key) where T : Def =>
        index.TryGetValue(key, out var links) ? links.Distinct().OrderBy(def => def.label) : Enumerable.Empty<T>();

    private static void Add<TKey, T>(Dictionary<TKey, List<T>> index, TKey key, T link) where TKey : Def
    {
        if (key == null)
            return;
        if (!index.TryGetValue(key, out var list))
            index[key] = list = new List<T>();
        list.Add(link);
    }
}
