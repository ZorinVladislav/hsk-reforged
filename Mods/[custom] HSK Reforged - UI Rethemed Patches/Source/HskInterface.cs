using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace HSKReforgedPatches;

// A worker instead of a MainTabWindow keeps the current inspect pane and selection alive.
public sealed class HskInterfaceButton : MainButtonWorker
{
    public override void Activate()
    {
        if (!Find.WindowStack.IsOpen<HskInterface>())
            Find.WindowStack.Add(new HskInterface());
    }
}

internal sealed class HskInterface : Window
{
    private sealed record Entry(string Title, string Source, string Tip, Action Open,
        Func<bool> Themed = null);
    private readonly List<Entry>[] pages = { new(), new(), new(), new() };
    private readonly string[] headings = { "Buttons", "Selection", "Rendering", "Overlap" };
    private int page;
    private Vector2 scroll;
    private string filter = "";
    private static string T(string key) => ("HSKUI_" + key).Translate().ToString();
    public override Vector2 InitialSize => new(Math.Min(UI.screenWidth - 24, 800), Math.Min(UI.screenHeight - 24, 610));

    public HskInterface()
    {
        doCloseX = true;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = true;
        foreach (var b in DefDatabase<MainButtonDef>.AllDefsListForReading.OrderBy(x => x.order))
        {
            if (b.defName == "HSKReforged_Interface" || !b.buttonVisible ||
                (!b.validWithoutMap && Find.CurrentMap == null)) continue;
            try
            {
                if (!b.Worker.Visible) continue;
                pages[0].Add(new Entry(b.label.NullOrEmpty() ? b.defName : b.LabelCap.ToString(), b.modContentPack?.Name ?? b.defName,
                    b.description ?? b.defName, () => {
                        if (!b.Worker.Visible || b.Worker.Disabled) { Unavailable(); return; }
                        Close();
                        b.Worker.InterfaceTryActivate();
                    }));
            }
            catch (Exception ex) { Log.WarningOnce($"[HSK UI] {b.defName}: {ex}", b.GetHashCode()); }
        }
        if (Find.MainTabsRoot.OpenTab?.TabWindow is IInspectPane pane && pane.AnythingSelected)
        {
            foreach (var tab in pane.CurTabs)
            {
                if (tab == null) continue;
                try
                {
                    if (tab.Hidden || !tab.IsVisible) continue;
                }
                catch (Exception ex)
                {
                    Log.WarningOnce($"[HSK UI] {tab.GetType().Name}: {ex}", tab.GetType().GetHashCode());
                    continue;
                }
                var type = tab.GetType();
                string title = tab.labelKey.NullOrEmpty() ? type.Name : tab.labelKey.Translate().ToString();
                pages[1].Add(new Entry(title, type.Assembly.GetName().Name, type.FullName, () => {
                    if (Find.MainTabsRoot.OpenTab?.TabWindow != pane || !pane.AnythingSelected ||
                        !pane.CurTabs.Contains(tab) || tab.Hidden || !tab.IsVisible) { Unavailable(); return; }
                    Close();
                    InspectPaneUtility.OpenTab(type);
                }));
            }
        }
        Add("ColonistCard", "card", "tabs");
        Add("InspectorTabs", "gear", "health", "bio", "social", "needs", "log", "training",
            "prisoner", "slave", "terrain", "planet");
        Add("Gizmos", "themedGizmos", "themedStatus", "weaponCluster");
        Add("ColonistPortrait", "themedBar");
        Add("Assign", "assignTab", "policyWindows");
        Add("Schedule", "scheduleTab");
        Add("Work", "workTab");
        Add("Animals", "animalsTab", "themedWindows");
        Add("Wildlife", "wildlifeTab");
        Add("Architect", "architectTab", "themedMenus");
        Add("Plants", "plantPicker");
        Add("InfoCard", "infoCard");
        Add("Notifications", "letters", "messages", "alerts", "conditions");
        Add("MainBar", "mainButtons", "themedRoomStats", "themedMouseover");
        Add("History", "historyTab");
        Add("Factions", "factionsTab");
        Add("Quests", "questsTab");
        Add("Ideology", "ideologyTab", "ideoWindows");
        Add("Saves", "saveWindow");
    }

    private static void Unavailable() =>
        Messages.Message(T("Unavailable"), MessageTypeDefOf.RejectInput, false);

    // Use the mod's own preference and serializer. Never remove another mod's Harmony patches.
    private void Add(string module, params string[] names)
    {
        var mod = LoadedModManager.ModHandles.FirstOrDefault(m =>
            m.GetType().FullName == $"UIRethemed.{module}.UIRethemed{module}Mod");
        if (mod == null) return;
        var settings = mod.GetType().GetField("Settings", AccessTools.all)?.GetValue(mod);
        if (settings == null) return;
        foreach (var name in names)
        {
            var field = settings.GetType().GetField(name, AccessTools.all);
            if (field == null || field.FieldType != typeof(bool) || field.IsInitOnly || field.IsStatic) continue;
            bool Read() => (bool)field.GetValue(settings);
            pages[2].Add(new Entry(T(name), module, T("RenderingHint"), () => {
                bool was = Read();
                try
                {
                    field.SetValue(settings, !was);
                    mod.WriteSettings();
                }
                catch
                {
                    field.SetValue(settings, was);
                    throw;
                }
            }, Read));
        }
    }

    private void CollectOverlaps()
    {
        // Only on demand. A shared target is a diagnostic hint, not proof of a conflict.
        foreach (var target in Harmony.GetAllPatchedMethods().ToArray())
        {
            var info = Harmony.GetPatchInfo(target);
            if (info == null) continue;
            var names = info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
                .Select(p => p.PatchMethod?.DeclaringType?.Assembly.GetName().Name)
                .Where(n => n != null && n != "HSKReforgedPatches").Distinct().OrderBy(n => n).ToArray();
            if (!names.Any(n => n.StartsWith("UIRethemed")) || !names.Any(n => !n.StartsWith("UIRethemed"))) continue;
            string label = $"{target.DeclaringType?.Name}.{target.Name}";
            pages[3].Add(new Entry(label, string.Join(", ", names), target + "\n" + string.Join("\n", names), null));
        }
        pages[3].Sort((a,b) => string.CompareOrdinal(a.Title, b.Title));
    }

    public override void DoWindowContents(Rect rect)
    {
        float w = rect.width;
        Widgets.Label(new Rect(0, 0, w - 35, 29), T("Title"));
        for (int i = 0; i < headings.Length; i++)
        {
            var button = new Rect(i*w/4, 33, w/4-3, 34);
            if (Widgets.ButtonText(button, T(headings[i])) && page != i)
            {
                page = i;
                scroll = Vector2.zero;
                filter = "";
                if (page == 3 && pages[3].Count == 0)
                {
                    try { CollectOverlaps(); }
                    catch (Exception ex) { Log.Warning($"[HSK UI] Harmony: {ex}"); Unavailable(); }
                }
            }
            if (page == i) Widgets.DrawBoxSolid(new Rect(button.x, 67, button.width, 3), new Color(.32f,.81f,.66f));
        }
        Widgets.Label(new Rect(0, 78, w, 52), T(headings[page]+"Hint"));
        Widgets.Label(new Rect(0, 135, 85, 30), T("Search"));
        filter = Widgets.TextField(new Rect(86, 132, w-90, 30), filter);
        var visible = pages[page].Where(e => e.Title.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || e.Source.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
        var area = new Rect(0, 172, w, rect.height-176);
        var view = new Rect(0, 0, w-20, Math.Max(visible.Count*56, area.height));
        scroll.y = Mathf.Clamp(scroll.y, 0, view.height-area.height);
        Entry action = null;
        Widgets.BeginScrollView(area, ref scroll, view);
        try
        {
            if (visible.Count == 0) Widgets.Label(new Rect(0,0,view.width,40), T("Empty"));
            for (int i=0; i<visible.Count; i++)
            {
                float y = i*56;
                if (y+56 < scroll.y || y > scroll.y+area.height) continue;
                var item = visible[i];
                var row = new Rect(0,y,view.width,54);
                if (i%2 == 0) Widgets.DrawLightHighlight(row);
                float width = row.width-(item.Open == null ? 16 : 178);
                Widgets.Label(new Rect(8,y+3,width,25), item.Title.Truncate(width));
                Widgets.Label(new Rect(8,y+26,width,25), item.Source.Truncate(width).Colorize(Color.gray));
                TooltipHandler.TipRegion(row, item.Tip);
                if (item.Open != null && Widgets.ButtonText(new Rect(row.width-166,y+7,160,40),
                    T(item.Themed == null ? "Open" : item.Themed() ? "Themed" : "Original")))
                    action = item;
            }
        }
        finally { Widgets.EndScrollView(); }
        if (action == null) return;
        try { action.Open(); }
        catch (ExitGUIException) { throw; }
        catch (Exception ex) { Log.Warning($"[HSK UI] {action.Title}: {ex}"); Unavailable(); }
    }
}

// Called by Colonist Card's CardHeaderButtonDef. Bind optional CE types only when present.
public static class HskCardActions
{
    private const string Prefix = "CombatExtended.ExtendedLoadout.";
    private static readonly Type Multi = AccessTools.TypeByName(Prefix + "Loadout_Multi");
    private static readonly Type Dialog = AccessTools.TypeByName(Prefix + "Dialog_ManageLoadouts_Extended");
    private static readonly MethodInfo Get = AccessTools.TypeByName(Prefix + "LoadoutMulti_Manager")?
        .GetMethod("GetLoadout", new[] { typeof(Pawn), typeof(bool) });
    private static readonly PropertyInfo Personal = Multi?.GetProperty("PersonalLoadout");
    private static readonly PropertyInfo Slots = Multi?.GetProperty("Loadouts");

    private static readonly Lazy<bool> HasColumns = new(() =>
        DefDatabase<PawnColumnDef>.AllDefsListForReading.Any(d =>
            d.workerClass?.FullName == Prefix + "PawnColumnWorker_Loadout_Multi"));

    public static bool ShowLoadouts(object selection, IInspectPane pane) =>
        selection is Pawn { IsColonistPlayerControlled: true, outfits: not null } &&
        Get != null && Dialog != null && Personal != null && Slots != null && HasColumns.Value;

    public static void Loadouts(object selection, IInspectPane pane)
    {
        if (!ShowLoadouts(selection, pane)) return;
        var pawn = (Pawn)selection;
        try
        {
            // Use the same manager and dialog overloads as Extended Loadout's DoCell.
            var multi = Get.Invoke(null, new object[] { pawn, false });
            if (!Multi.IsInstanceOfType(multi)) { Failed(); return; }
            var options = new List<FloatMenuOption>();
            if (Personal.GetValue(multi) is object personal)
                options.Add(new FloatMenuOption("HSKUI_Personal".Translate(),
                    () => Edit(pawn, pawn, personal)));
            if (Slots.GetValue(multi) is System.Collections.IEnumerable slots)
            {
                int index = 0;
                foreach (var slot in slots)
                {
                    index++;
                    if (slot == null) continue;
                    var label = AccessTools.Property(slot.GetType(), "LabelCap")?.GetValue(slot)?.ToString()
                        ?? AccessTools.Field(slot.GetType(), "label")?.GetValue(slot)?.ToString();
                    options.Add(new FloatMenuOption("HSKUI_Slot".Translate(index, label ?? ""),
                        () => Edit(pawn, slot)));
                }
            }
            if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
            else Failed();
        }
        catch (ExitGUIException) { throw; }
        catch (Exception ex) { Failed(ex); }
    }

    private static void Edit(Pawn pawn, params object[] args)
    {
        if (!pawn.IsColonistPlayerControlled || pawn.outfits == null) { Failed(); return; }
        try { Find.WindowStack.Add((Window)Activator.CreateInstance(Dialog, args)); }
        catch (ExitGUIException) { throw; }
        catch (Exception ex) { Failed(ex); }
    }

    private static void Failed(Exception ex = null)
    {
        if (ex != null) Log.Warning($"[HSK UI] Extended Loadout: {ex}");
        Messages.Message("HSKUI_Unavailable".Translate(), MessageTypeDefOf.RejectInput, false);
    }
}

// Let add-ons render their own tabs (including custom controls and CE extensions)
// instead of substituting a vanilla tab based on its base type.
public static class HskExtraTabs
{
    private static bool Extra(InspectTabBase tab)
    {
        if (tab == null || tab.GetType().Assembly == typeof(InspectTabBase).Assembly) return false;
        try { return !tab.Hidden && tab.IsVisible; }
        catch (Exception ex)
        {
            Log.WarningOnce($"[HSK UI] {tab.GetType().FullName}: {ex}", tab.GetType().GetHashCode());
            return false;
        }
    }

    public static bool Show(object selected, IInspectPane pane)
    {
        if (selected == null || pane == null || !pane.AnythingSelected) return false;
        var tabs = pane.CurTabs;
        if (tabs == null) return false;
        foreach (var tab in tabs)
            if (Extra(tab)) return true;
        return false;
    }

    public static void Open(object selected, IInspectPane pane)
    {
        if (!Show(selected, pane)) return;
        var options = new List<FloatMenuOption>();
        foreach (var tab in pane.CurTabs)
        {
            if (!Extra(tab)) continue;
            var type = tab.GetType();
            string title = tab.labelKey.NullOrEmpty() ? type.Name : tab.labelKey.Translate().ToString();
            if (type.FullName == "EccentricDefenseGrid.ITab_OrdnanceStorage")
                title = "HSKUI_Ordnance".Translate();
            options.Add(new FloatMenuOption(title + "  ·  " + type.Assembly.GetName().Name, () =>
            {
                if (Find.MainTabsRoot.OpenTab?.TabWindow == pane && pane.AnythingSelected &&
                    pane.CurTabs.Contains(tab) && Extra(tab))
                    InspectPaneUtility.OpenTab(type);
            }));
        }
        if (options.Count == 1) options[0].action();
        else if (options.Count > 1) Find.WindowStack.Add(new FloatMenu(options));
    }
}
