# UI Rethemed - Core: module guide

UI Rethemed - Core is the library every UI Rethemed mod is drawn with: the palette, the rounded
shapes, the patterns, the controls, the windows and the hover cards. This guide shows each of its
modules as it looks in the game, with the few lines that draw it, so you can build a mod on Core
and have it look like part of the series.

Every picture here was drawn by Core in the game, in the theme's own look, by the gallery in Core's
repository (`Tools/Gallery`), which retakes them all when the look changes. The names in the
snippets are Core's public API, in the `UIRethemed.Core` namespace; each type's and member's XML
documentation says the rest.

## Contents

- [Building a mod on Core](#building-a-mod-on-core)
- [The look](#the-look): [palette](#palette), [patterns](#patterns), [effects](#effects), [faces](#faces), [glows and slots](#glows-and-slots), [icons](#icons), [game icons](#game-icons)
- [Windows](#windows): [title bar](#title-bar), [inspect title bar](#inspect-title-bar), [panels](#panels), [tabs](#tabs), [side panels](#side-panels), [see-through tabs](#see-through-tabs), [footer](#footer), [popups and dialogs](#popups-and-dialogs)
- [Controls](#controls): [buttons](#buttons), [toggles and switches](#toggles-and-switches), [ticks](#ticks), [segments](#segments), [quiet picker](#quiet-picker), [sliders](#sliders), [search field](#search-field), [chips](#chips), [tags](#tags), [badges and pins](#badges-and-pins)
- [Settings](#settings): [settings cards](#settings-cards), [order list](#order-list), [colour picker](#colour-picker), [icon picker](#icon-picker), [pattern picker](#pattern-picker)
- [Lists and cards](#lists-and-cards): [lists](#lists), [tables](#tables), [key strip](#key-strip), [cards](#cards), [trays](#trays), [galleries](#galleries), [bulk bar](#bulk-bar)
- [Menus and hover cards](#menus-and-hover-cards): [choice menu](#choice-menu), [sort menu](#sort-menu), [area picker](#area-picker), [manage areas](#manage-areas), [dial](#dial), [hover cards](#hover-cards), [card parts](#card-parts)
- [Numbers and charts](#numbers-and-charts): [bars and gauges](#bars-and-gauges), [bar looks](#bar-looks), [stat rows](#stat-rows), [readouts](#readouts), [charts](#charts), [trends](#trends), [beams](#beams), [hub graph](#hub-graph), [graph list](#graph-list), [zoom view](#zoom-view), [details flow](#details-flow)
- [Pawns and the game](#pawns-and-the-game): [portraits](#portraits), [skill rows](#skill-rows), [skill card](#skill-card), [need rows](#need-rows), [mood bars](#mood-bars), [relations](#relations), [traits](#traits), [age and gender](#age-and-gender), [age card](#age-card), [activity](#activity), [health](#health), [medical care](#medical-care), [quality](#quality), [factions](#factions), [a pawn's game icons](#a-pawns-game-icons)
- [Motion](#motion): [reveals](#reveals)
- [Without a picture](#without-a-picture)

---

## Building a mod on Core

**1. Depend on it** in your `About/About.xml`, so it loads first and players are told to get it:

```xml
<modDependencies>
  <li>
    <packageId>LazyFridayStudio.UIRethemed.Core</packageId>
    <displayName>UI Rethemed - Core</displayName>
    <steamWorkshopUrl>steam://url/CommunityFilePage/3832843406</steamWorkshopUrl>
  </li>
</modDependencies>
<loadAfter>
  <li>LazyFridayStudio.UIRethemed.Core</li>
</loadAfter>
```

**2. Reference the DLL** for each game version you build, without copying it into your mod. Core
ships `Versions/1.6/Assemblies/UIRethemedCore.dll` and `Versions/1.7/Assemblies/UIRethemedCore.dll`:

```xml
<Reference Include="UIRethemedCore">
  <HintPath>...\294100\3832843406\Versions\1.6\Assemblies\UIRethemedCore.dll</HintPath>
  <Private>False</Private>
</Reference>
```

**3. Draw through Core.** `using UIRethemed.Core;` and draw with the modules below. A few rules keep
a mod in step with the rest of the series:

- **Colours mean things.** `Theme.HighlightGreen` is selected, on and go; `HighlightBlue` is
  information; `HighlightYellow` is value and caution; `HighlightRed` is danger; `HighlightGray` is
  neutral. Text on them has its own colours (`Theme.TextGreen` and so on).
- **Read colours where you draw them**, never into a `static readonly`: players pick their own
  palette in Core's settings, and every mod built on Core follows it. A colour you work out from the
  theme's is worked out again when `Theme.LookVersion` changes.
- **Watch your drawing.** Draw a tab inside `Failsafe.Run("My tab", () => ...)`: if it throws, that
  part turns off, the game's own UI takes over, and Core's settings list it with a Reload button.
- **Say you started** with `StartupLog.WhenLoaded("My Mod", content.ModMetaData.ModVersion, true, typeof(MyMod).Assembly)`
  from your mod's constructor, so the log has one line with your version and patch count.
- **Name it once.** Core's settings can give a mod its own colours and patterns: ship a
  `ModThemeDef` naming what players may change (see [Without a picture](#without-a-picture)).

Core keeps nothing in the save, so a mod built on it can be added to and removed from a save.

---

## The look

### Palette

![The palette](Docs/Images/Palette.png)

The theme's colours, as `Theme` reads them from the player's pick: the surfaces from darkest to
lightest (`BGDark` wells, `BG` cards, `BGLight` panels), the title bar's fill, the window's fill and
outline (`WindowFill`, `WindowOutline`), the five accents and the text colours. Everything Core draws uses these, so a mod that does too follows
the player's palette with no work.

```csharp
Theme.Fill(rect, Theme.BG);                                   // a flat fill
Rounded.Fill(card, Theme.BGLight);                            // rounded, anti-aliased at any UI scale
Theme.Label(rect, "Ready", TextAnchor.MiddleLeft, Theme.TextGreen);
```

Also: `Theme.Hex(0x2CAC41)`, `Theme.Faded`, `CoreWidgets.Bright`, `Soften`, `TextFor(accent)`, `Theme.TechColor(level)`.

### Patterns

![The patterns](Docs/Images/Patterns.png)

The pattern behind title bars, slots and wells: honeycomb unless the player picks another in Core's
settings. Draw it with `Theme.Pattern` and it follows their pick, size, strength and drift. A mod can
add a pattern for its own parts with a `PatternDef` and a texture, no code needed; only Core's own,
and one a mod offers with `<everyMod>true</everyMod>`, can be the theme's.

```csharp
Theme.Pattern(rect, Faces.Fade(Theme.HighlightGreen, 0.12f));          // the player's pattern
Theme.Pattern(well, tint, false, Surface.Background);                   // a big surface: their background pick
using (Theme.PatternScope(DefDatabase<PatternDef>.GetNamed("UIRethemedCore_Stars")))
{
    Faces.Slot(slot, Theme.HighlightBlue);                              // this one thing in a pattern of its own
}
```

Also: `Theme.Hatch` (what can't be used, in every pattern), `Theme.ModPatternScope(packageId, key)`, `Theme.CurrentPatternDef`.

### Effects

Something that plays behind what a mod draws, made once and placed anywhere in XML. Core's void mist
(`UIRethemedCore_VoidMist`) is black mist rising up the sides of its place, with void tentacles
reaching out of it, each moving on its own, black turning to the void's purple at their tips, as on
Research's Anomaly tab. A mod drawing a place effects can play in names it with an `EffectSpotDef`;
an `EffectPlacementDef` puts an effect there for what's on show, so any mod can put any effect in any
such place with no code. Every placement gets a tick in Core's settings under Effects, and while it's
off it isn't drawn at all. Effects stand still while animations are off.

```xml
<UIRethemed.Core.EffectPlacementDef>
  <defName>MyMod_VoidCard</defName>
  <label>void mist on the Horaxian card</label>
  <effect>UIRethemedCore_VoidMist</effect>
  <spot>MyMod_FactionCards</spot>
  <targets><li>HoraxCult</li></targets>
</UIRethemed.Core.EffectPlacementDef>
```

```csharp
// When what's on show changes, and on Effects.Changed:
EffectPlacementDef placed = Effects.At(MySpot, faction.def.defName);
playing = placed != null && placed.Playing ? placed : null;

// Where it draws, so nothing's done while there's none or it's off:
if (playing != null) Effects.Draw(playing, cardRect, faction.loadID);
```

Also: `EffectDef` (its `worker`, `strength` and `stillAt`), `TentacleMist` (its colours or colour keys,
`sides`, `largeTentacles`, `smallTentacles`, `reach`, `thickness`, `speed`, `mistReach`,
`mistDensity`), `EffectWorker` and `EffectFrame` to draw your own, `SettingsCards.EffectTick` for the
ticks in your own settings. `Common/Defs/EffectDefs.xml` describes every field.

### Faces

![Faces](Docs/Images/Faces.png)

The theme's basic surfaces: a slot for an icon or picture, a plain well, the lit face of something
picked, a readout's face, the fading honeycomb along a title bar, a gradient, and the small
coloured tags.

```csharp
Faces.Slot(slot, Theme.HighlightGreen);                 // a framed slot with the pattern inside
Faces.Well(well, Theme.HighlightGray);                  // a plain well, for a picture
CoreWidgets.LitFace(rect, Theme.HighlightGreen, hover);  // something picked
Faces.FadingHex(titleBar, accent, fill, reach: 0.6f);    // the honeycomb fading out where text sits
```

Also: `Faces.WellBack`, `SlotOutline`, `IconSlot`, `Face`, `GradientFace`, `GradientPattern`, `Faces.Tag`, `CoreWidgets.IconSquare`, `PickFace`, `ReadoutFace`.

### Glows and slots

![Glows and slots](Docs/Images/Glows.png)

What makes a slot or row say something at a glance: a glow behind it, a coloured edge (in bands for
two meanings), a corner badge or count, hatching for what can't be used, a glow round a word, and
the banner that warns another mod is changing a window.

```csharp
Rect inside = Theme.Slot(rect, Theme.HighlightYellow);    // a slot; returns the room inside
Theme.SlotGlow(rect, Theme.HighlightGreen);
Theme.SlotBadge(rect, 1, lockIcon);                       // a corner badge
CoreWidgets.EdgeGlow(row, Theme.HighlightRed);            // a row's coloured edge
Theme.WarningBanner(strip, "Another mod patches this window.");
```

Also: `Theme.SlotEdgeGlow`, `CoreWidgets.Badge`, `SlotCount`, `Theme.Hatch`, `Rounded.Circle`, `Rounded.Glow`, `Theme.Diamond`.

### Icons

![Some of Core's icons](Docs/Images/Icons.png)

Core ships 382 [Phosphor](https://phosphoricons.com) icons, white and tinted where they're drawn, so
every mod shows the same picture for the same thing. Two more are drawn in Phosphor's style for what
it has no picture for: `handcuffs` and `prisoner-uniform`. The full list is `Tools/PhosphorIcons.txt`
and `Tools/DrawnIcons/` in Core's repository, or the file names in
`Common/Textures/UIRethemedCore/Phosphor/`.

```csharp
Texture2D gear = CoreWidgets.Icon("gear-six");
CoreWidgets.DrawIcon(rect, gear, Theme.TextDim, 16f);
```

From XML, an icon is `UIRethemedCore/Phosphor/<name>`. Core also has 20 event silhouettes in
`UIRethemedCore/Events/` (`Flame`, `Swords`, `Meteor` and the rest).

### Game icons

![Game icons](Docs/Images/GameIcons.png)

A picture for anything in the game, from its def or the name players see: a job, a skill, a need, a
capacity, a thought, a condition or a body part gets one of Core's icons; a thing gets its own
picture.

```csharp
Texture2D icon = GameIcons.For(def);                                     // any def
Def hunting = GameIcons.DefNamed("Hunting", typeof(WorkTypeDef));        // by the name players see
bool tint = GameIcons.IsGlyph(hunting);                                  // one of Core's white icons, to tint
```

A mod gives its own defs one with a `GameIconDef` in XML (`forDef`, `defType`, `icon`).

---

## Windows

### Title bar

![A title bar](Docs/Images/TitleBar.png)

A window's title bar: its icon and name in the honeycomb, the accent line along its foot, the gear
that opens your settings and the themed X. It hands back the room between the name and the gear for
your tools and a summary strip.

```csharp
Rect room = CoreWidgets.TitleBar(bar, icon, "Animals", age, Close, OpenSettings, "Settings", 0f);
CoreWidgets.HeaderTool(toolRect, CoreWidgets.SortAscendingTex, "Sort", null, false, Theme.HighlightGreen, true, "Name");
CoreWidgets.SummaryStrip(stripRect, stats);              // a list of SummaryStat
```

Also: `CoreWidgets.HeaderButtons`, `HeaderToolWidth`, `TitleSlot`, `Accent`, `Rounded.WindowBackground`, `Rounded.WindowBorder`.

### Inspect title bar

![Inspect title bars](Docs/Images/InspectTitleBar.png)

The smaller 30px title bar of an inspect tab, with header tools: buttons, toggles that stay lit,
tools with words, and tools that can't be used just now.

```csharp
CoreWidgets.InspectTitleBar(bar, icon, "Health", age, right, Corners.Top);
CoreWidgets.HeaderToggle(rect, CoreWidgets.ShownTex, showing, Theme.HighlightGreen, "Show all", null);
CoreWidgets.HeaderButton(close, CoreWidgets.CloseTex, Theme.HighlightRed, "Close", null, 14f);
```

Also: `CoreWidgets.HeaderSlot`, `HeaderButtonFace`, `InspectTitleHeight`.

### Panels

![Panels](Docs/Images/Panel.png)

A panel with a title bar of its own (an icon and a name, room left for tools or a search), and the
words that fill one with nothing in it.

```csharp
Rect inner = CoreWidgets.Panel(rect, "Stockpiles", icon, out Rect titleBar, tools: searchWidth);
SearchField.Draw(CoreWidgets.TitleSlot(titleBar, right, searchWidth), ref search, "MyMod_Search", "Search stockpiles");
CoreWidgets.Empty(inner, "No prisoners. Capture a downed raider to hold one here.");
```

### Tabs

![Tabs](Docs/Images/Tabs.png)

A window's pages as tabs on the page they switch: the open one rising out of the sheet, lit by the
theme colour, the others lower behind it, each with an icon and a count. They wrap onto two rows when
they don't fit on one, and go onto pages when they don't fit on two, so no name is cut short.

```csharp
Rect page = CoreWidgets.Tabs(rect, "MyMod_Tabs", labels, icons, tips, counts, openTab, out int picked);
if (picked >= 0) openTab = picked;
```

Give each tab a colour of the player's (null for none) and hear its right click, for a menu of its own:

```csharp
Rect page = CoreWidgets.Tabs(rect, "MyMod_Tabs", labels, icons, tips, counts, colours, openTab, out int picked, out int menu);
```

Also: `CoreWidgets.TabHeight`, `TabPagePad`, and the older `PageTabs` (in [segments](#segments)).

### Side panels

![Side panels, one open and one folded](Docs/Images/SidePanel.png)

A panel at a tab's side (filters, details, templates) that folds away to a 34px strip and opens
again with a click.

```csharp
float width = SidePanel.Width(settings.filtersFolded, 230f);
if (SidePanel.Begin(left, "Filters", CoreWidgets.FilterTex, ref settings.filtersFolded, SidePanel.Side.Left,
        out Rect inner, out Rect titleBar, out float toolsRight))
{
    // draw the filters in inner
}
```

### See-through tabs

Players pick how solid every mod's tabs are with Tab opacity, on the Style card of Core's settings
(1.44.0, marked experimental while it's still being worked on). Core fades a tab's window as it draws, with nothing for your mod to do: its fill and outline,
its title bars, panels, side panels, tab sheets and compact block, and its shadow, never what's on them.
It's every main tab, the inspect pane and an inspect tab's window, while your mod draws it in the game's
place (the window's own background off). Popups, menus, hover cards and dialogs stay solid.

A tab with a background opacity of its own sets `CoreWidgets.SurfaceAlpha` around its window's drawing,
and the two fade it together. A surface you draw yourself fades with Core's panels by reading
`CoreWidgets.SurfaceOpacity`, which is both.

```csharp
CoreWidgets.SurfaceAlpha = settings.opacity;   // only for an opacity of your own
try
{
    Rounded.WindowBackground(inRect, corners, settings.opacity);
    Rounded.Fill(strip, Faces.Fade(Theme.BG, CoreWidgets.SurfaceOpacity));
}
finally
{
    CoreWidgets.SurfaceAlpha = 1f;
}
```

### Footer

![A footer](Docs/Images/Footer.png)

A dialog's footer: its buttons on the left, in the middle and on the right (the main one raised),
a note saying what stops the main action, and the card for adding a new one among cards.

```csharp
Rect footer = CoreWidgets.Footer(body, out Rect rest);
CoreWidgets.FooterButton(footer, TextAnchor.MiddleLeft, "Back", backIcon, Theme.HighlightGreen);
CoreWidgets.FooterButton(footer, TextAnchor.MiddleRight, "Done", CoreWidgets.CheckTex, Theme.HighlightGreen, raised: true);
CoreWidgets.FooterNote(footer, left, right, "Impact: high", problem: false);
CoreWidgets.AddCard(cell, "Add precept", "Add a precept to this ideoligion.");
```

### Popups and dialogs

![A popup](Docs/Images/ThemedPopup.png) ![A dialog](Docs/Images/ThemedDialog.png)

`ThemedPopup` is the base for small windows: the fill, title bar, accent line and X, a watch on its
drawing so a problem turns it off rather than spamming the log, and the colours of the mod that
opened it. `AsDialog()` makes it a window to read, with a bigger title and a gear, and
`OpensWith(RevealLook.Rise)` has it rise into view as it opens, what's in it following, and go
out the same way backwards as it closes ([reveals](#reveals)).

```csharp
public class TraderPopup : ThemedPopup
{
    public TraderPopup()
    {
        OpensWith(RevealLook.Rise);
    }

    protected override void Contents(Rect inRect)
    {
        Rect body = TitleBar(inRect, icon, "Trader arrived", null, null);
        // draw the body
    }
}
```

---

## Controls

### Buttons

![Buttons](Docs/Images/Buttons.png)

The theme's button with an icon or none, in an accent, raised for the main action, lit while on,
faded when it can't be used; the square icon button; and the pick face of something you pick from
a row.

```csharp
if (CoreWidgets.Button(rect, "Accept", CoreWidgets.CheckTex, Theme.HighlightGreen, tip: "Take the quest.")) Accept();
if (CoreWidgets.IconButton(square, CoreWidgets.Icon("gear-six"), "Settings", "Open this tab's settings.")) OpenSettings();
float hover = CoreWidgets.PickFace(rect, picked, Theme.HighlightGreen);
```

Also: `CoreWidgets.ButtonWidth`, `LitFace`, `Confirm(text, act)`.

### Toggles and switches

![Toggles and switches](Docs/Images/Toggles.png)

A pill that's on or off, a row with an icon and a count, and a switch beside a setting's name.

```csharp
if (CoreWidgets.Toggle(rect, "Only differences", onlyDifferences, Theme.HighlightGreen)) onlyDifferences = !onlyDifferences;
if (CoreWidgets.IconToggle(rect, "Pinned only", pinnedOnly, Theme.HighlightGreen, tip, pinIcon, null, count: 12)) pinnedOnly = !pinnedOnly;
CoreWidgets.Switch(rect, allowRawFood);   // draws only: handle the click yourself
```

Also: `CoreWidgets.ToggleWidth`.

### Ticks

![Ticks](Docs/Images/Ticks.png)

The themed checkbox: off, on, some of many (a yellow face with the game's ~), faint for set
elsewhere, with progress, or disabled. Ticks in one group can be painted by dragging across them.
The icon tick says none, some or all of a list have something.

```csharp
bool? set = CoreWidgets.Tick(box, MyGroup, allowed, Theme.HighlightGreen, tipTitle: "Allow raw food", tip: "...");
if (set != null) allowed = set.Value;
CoreWidgets.IconTick(box, HuntGroup, marked, total, huntIcon, Theme.HighlightRed, "Hunt", tip, reachable: true);
```

Also: `CoreWidgets.TickFace`, `TickPainting`, `TickPartialColor`, `PickSet<T>` (which rows are picked, with drag and shift-click).

### Segments

![Segments and page tabs](Docs/Images/Segments.png)

One choice of a few, side by side in one well, the one in use lit in its own colour; and page tabs,
a row of pages as buttons.

```csharp
picked = CoreWidgets.Segments(rect, new[] { "Ignore", "Attack", "Flee" }, picked, Theme.HighlightRed, "Hostility response", tip);
page = CoreWidgets.PageTabs(rect, pageLabels, pageIcons, page);
```

### Quiet picker

![Quiet pickers](Docs/Images/QuietPicker.png)

A quiet row of steps in one dark well, only the one in use lit, for a choice made on many rows at
once (a work priority). With `paint`, dragging across rows sets each.

```csharp
current = QuietPicker.Draw(rect, steps, current, "Hunting");      // steps: QuietStep(label or icon, colour, tip)
current = QuietPicker.Draw(rect, steps, current, "Hunting", TextAnchor.MiddleLeft, enabled: true, paint: true);
```

Also: `QuietPicker.Width(count, cell)`.

### Sliders

![Sliders](Docs/Images/Sliders.png)

The theme's slider: a filled track with quarter marks and a square handle, smooth or stepped; a
two-way slider for a range; and a range shaded through colours (a quality range from awful's brown
to legendary's purple).

```csharp
opacity = CoreWidgets.Slider(rect, 0x5A01, opacity, 0f, 1f, 0f, Theme.HighlightBlue);   // id: any number but 0
CoreWidgets.RangeSlider(rect, 0x5A03, ref min, ref max, 0f, 1f, 0.05f, Theme.HighlightGreen);
CoreWidgets.RangeSlider(rect, 0x5A04, ref low, ref high, 0f, 6f, 1f, qualityColours);
```

On a settings page, use the one-line slider of [settings cards](#settings-cards), with its name and reset.

### Search field

![Search fields](Docs/Images/SearchField.png)

The themed search well with its hint, a count of what it found, and a clear button; and the plain
text box in the same well.

```csharp
if (SearchField.Draw(rect, ref search, "MyMod_Search", "Search colonists", found: count + " found")) Refilter();
SearchField.TextBox(rect, ref name, "MyMod_Name", "Name this template", TextAnchor.MiddleCenter);
```

Also: `SearchField.StopOnClickAway()`.

### Chips

![Chips](Docs/Images/Chips.png)

A filter as a chip: off, included, excluded (struck through), with a count; and chips laid out in a
grid that fills its rows, as a list's filters are. An area's chip wears the player's colour.

```csharp
if (CoreWidgets.Chip(rect, "Colonists", ChipState.Include, Theme.HighlightGreen, 8, tip, icon)) Cycle();
CoreWidgets.ChipGrid(ref y, x, width, areas, (rect, area) => DrawAreaChip(rect, area));
```

Also: `CoreWidgets.ChipHeight`, `Caption`.

### Tags

![Tags](Docs/Images/Tags.png)

Small labels with an icon in an accent: a tag that's clicked, a tag laid out in a row, a mini tag at
a row's end, a card's tag, and silver as the series writes it.

```csharp
CoreWidgets.Tag(rect, "Pyromaniac", Theme.TextRed, fireIcon, Theme.HighlightRed);
x += CoreWidgets.Tag(x, y, 20f, "Ally", icon, Theme.HighlightGreen, Theme.TextGreen, "Ally", "They send help when asked.") + 6f;
right = CoreWidgets.MiniTag(right, row.center.y, "Injured", Theme.HighlightRed, "A gunshot wound in the left leg.");
CoreWidgets.SilverTag(rect, 1250f, "Silver", "What the rewards are worth.");
```

Also: `CoreWidgets.TagWidth`, `CardTag`, `CardTagButton`, `SilverTagWidth`.

### Badges and pins

![Badges and pins](Docs/Images/Badges.png)

A badge on an icon's corner, a count beside an icon, an icon before words, the game's silver, and
the pin that keeps a row at the top of its list.

```csharp
CoreWidgets.Badge(corner, starIcon, Theme.HighlightYellow);
x = CoreWidgets.CountBadge(x, line, woundIcon, 3, Theme.TextRed, "Wounds", tip);
x = CoreWidgets.IconText(x, line, clockIcon, "3 days", Theme.TextDim);
if (CoreWidgets.Pin(rect, pinned, rowHovered, "Pin to the top")) pinned = !pinned;
```

Also: `CoreWidgets.SilverIcon`, `Amount`.

---

## Settings

### Settings cards

![Settings cards, one open](Docs/Images/SettingsCards.png)

A settings page as folding cards, the same in every mod: each card's header shows the gist of what's
set, and opens to its rows (ticks with options hanging under them, one-line sliders with a reset,
dropdowns, colour swatches, readouts, warnings and a reset for the card). Which cards are open is
kept in your settings.

```csharp
private static readonly SettingsCards Cards = new SettingsCards("MyMod", () => Settings.openSettings);

height = Cards.Column(rect, ref scroll, height, (y, width) =>
{
    y = Cards.Card(y, width, "Hunting", icon, "Hunting", "4 hunters", l =>
    {
        SettingsCards.Tick(l, "Hunt for meat", ref Settings.huntForMeat, "Hunters go out when meat runs low.");
        float rail = SettingsCards.SubTickRail(l);
        SettingsCards.SubTick(l, ref rail, "Leave predators alone", ref Settings.leavePredators, "...");
        Cards.Slider(l, "Meat to keep", "...", Settings.meatDays, 1f, 30f, 1f, d => d + " days", 10f, v => Settings.meatDays = v);
    });
    return Cards.ThemeLink(y, width);   // the line and button to Core's settings, at this mod's colours
});
Cards.Finish();
```

Also: `Dropdown`, `Swatch`, `Readout`, `ResetButton`, `Hint`, `Warning`, `Note`, `Subheading`, `PartTick`, `Percent`, `FollowSlider`, `TickList`, `PatternRow`, `Open(key)`, `SettingsWindow.UseTheme`.

### Order list

![An order list](Docs/Images/OrderList.png)

A short list players put in order: each row dragged by its handle or moved by its arrows,
Ctrl-click to the top or bottom, and an eye to hide it.

```csharp
private static readonly OrderList<string> Columns = new OrderList<string>(c => c, c => IconFor(c));

List<string> moved = Columns.Draw(rect, Settings.columns);
if (moved != null) Settings.columns = moved;
```

Also: `OrderList<T>.Height(count)`, `Hidden`, `ToggleHidden`, `Tip`, `IconAsIs`, and `ListDrag` for a longer list of your own.

### Colour picker

![The colour picker](Docs/Images/ColorPicker.png) ![The colour wheel button](Docs/Images/ColorWheelButton.png)

The colour picker for any colour of the player's: ready colours, a wheel, brightness and a hex code,
with "No colour" or "Use default"; and the colour wheel button for a layout editor's rows.

```csharp
Find.WindowStack.Add(new ColorPicker("Colour for Growing", "Growing", plantIcon, Settings.growingColor, hex => Settings.growingColor = hex));
if (ColorPicker.WheelButton(rect, color, "Colour", "Pick a colour for Growing.")) OpenPicker();
```

Also: `ColorPicker.Parse(hex, out colour)`, `ToHex`.

### Icon picker

![The icon picker](Docs/Images/IconPicker.png)

Picking an icon from pages of them: a tab for each page (Core's icons, any buildable's picture, a
mod's own), a search, the one in use lit, "Use default" and Cancel. `IconPicker` is the plain grid
at the mouse, for a short list.

![The plain icon picker](Docs/Images/IconPickerPlain.png)

```csharp
var pages = new List<IconPickerPage> { myIconsPage, PagedIconPicker.BuildablesPage("Buildings", tip, "build:") };
Find.WindowStack.Add(new PagedIconPicker("Icon for Hunting", pages, Settings.huntingIcon, key => Settings.huntingIcon = key, "Back to the default"));
```

Also: `IconPickerItem`, `PagedIconPicker.DrawBuildable`.

### Pattern picker

![The pattern picker](Docs/Images/PatternPicker.png)

Every pattern as a card in the theme's colours, the one in use lit: a click picks it. On a settings
page, `SettingsCards.PatternRow` is the row that opens it.

```csharp
Find.WindowStack.Add(new PatternPicker("Menu pattern", current, def => Settings.menuPattern = def?.defName));
```

---

## Lists and cards

### Lists

![Lists](Docs/Images/Lists.png)

List rows two-tone and lit when picked, with captions over parts of the list; groups that fold, their
rows on a rail; and what an empty part says.

```csharp
CoreWidgets.ListCaption(ref y, x, width, "Pinned");
float hover = CoreWidgets.ListRow(row, selected, odd: i % 2 == 1, Theme.HighlightGreen);
CoreWidgets.GroupRow(heading, folded);
CoreWidgets.Rail(row, railTop, railX, Theme.HighlightBlue);
```

Also: `CoreWidgets.GroupRowIndent`, `Caption`, `Empty`.

### Tables

![A table](Docs/Images/Table.png)

A table's heading strip: headings that sort (with the arrow on the sorted one), a heading as an
icon, and one that doesn't sort, over list rows.

```csharp
CoreWidgets.HeadingStrip(strip);
if (CoreWidgets.SortHeading(cell, "Name", null, sorted: true, descending: false, "Name", "Sort by name.", left: true)) SortBy(Name);
CoreWidgets.ColumnHeading(cell, "Bonded", "Who they're bonded to.");
```

Also: `CoreWidgets.SortMarker`, `Level`.

### Key strip

![A key strip](Docs/Images/KeyStrip.png)

A chart's key, its rows picked or switched off, and a strip of rows that each say a number with its
share.

```csharp
Rect strip = CoreWidgets.KeyStrip(x, y, width, rows: 4, out Rect row);
if (CoreWidgets.KeyRow(row, icon, colour, "Animals", "31", off: false, strike: false, picked: true, "Animals", tip)) Toggle();
CoreWidgets.StatRow(ref line, icon, Theme.TextGreen, "Buildings", CoreWidgets.Amount(81200f), tip, share: "65%");
```

### Cards

![Cards](Docs/Images/Cards.png)

A card off, on and in an accent; a card in the player's colour for something they've coloured;
a card with a heading and its summary; a group card of stat lines; and an icon card.

```csharp
float hover = CoreWidgets.Card(rect, on: picked, accent: Theme.HighlightBlue);
CoreWidgets.ColorCard(rect, areaColour, open: false);
CoreWidgets.CardHeading(header, "Gear", "4 of 6 slots", Theme.TextGreen);
Rect inside = Theme.GroupCard(rect, "Combat", "Good", Theme.TextGreen);
```

Also: `Theme.IconCard`, `Theme.StatLine`, `Theme.GroupHeight`.

### Trays

![Trays](Docs/Images/Tray.png)

A tray: the lighter panel a gallery of cards sits in, with a heading strip that folds it, and an edge
in green when what's in it has changed.

```csharp
Rect head = Tray.Draw(tray, 30f, changed ? Theme.HighlightGreen : (Color?)null);
Tray.Heading(head, folded, icon, Theme.HighlightGreen, "Rituals", Color.white, right);
var grid = new GalleryGrid(x, width, least: 150f, gap: 4f);   // cells that fill the row edge to edge
Rect cell = grid.Cell(top, index, rowHeight);
```

Fold it with `ThemeMotion.Unfold(key, open)`.

### Galleries

![A gallery](Docs/Images/Gallery.png)

Pictures in plain wells, faint until hovered, lit in a colour of their own for what they mean (worn,
wanted, can't be had), with a corner badge.

```csharp
Gallery.Draw(ref y, width, pictures, Theme.HighlightGreen);   // a list of GalleryPicture
```

Also: `GalleryPicture` (`draw`, `tip`, `click`, `lit`, `badge`), `Gallery.Square`, `Gallery.Height`, `Gallery.Grid`.

### Bulk bar

![Bulk bars](Docs/Images/BulkBar.png)

The strip over a list that acts on every row shown, or on the rows picked, with its actions on the
right; and a strip in an accent of its own (a dev-mode strip).

```csharp
Rect row = BulkBar.Strip(rect, picked: true, out float right);
BulkBar.Clear(row, ref right, "Clear", "Unpick the 3 animals.");
BulkBar.Action(row, ref right, "Hunt", huntIcon, true, "Hunt the 3 animals.", null, Theme.HighlightRed);
BulkBar.Who(row, right, "3 animals picked", pawIcon, true, "Muffalo, Alpaca and Husky.");
```

Also: `BulkBar.Height`, `ActionWidth`.

---

## Menus and hover cards

### Choice menu

![A choice menu](Docs/Images/ChoiceMenu.png)

The card picker: sections of lines, each with its icon or portrait in a slot coloured by what it
means, numbers by icons, how many already have it, and the one in use lit. A long list gets a search.

```csharp
Find.WindowStack.Add(new ChoiceMenu("Who handles 3 muffalo", userIcon, () => new List<ChoiceSection>
{
    new ChoiceSection { title = "Colonists", summary = "3 free", items =
    {
        new ChoiceItem { label = "Mira", pawn = mira, accent = Theme.HighlightGreen, on = true, action = () => Assign(mira) },
    } },
}));
```

Also: `ChoiceItem` (`note`, `stats`, `count`, `share`, `tick`, `value`, `bar`, `card`, `wear`), `ChoiceStat`.

### Sort menu

![A sort menu](Docs/Images/SortMenu.png)

The sort button and its menu: what to sort by, which way round, and what to group under.

```csharp
SortMenu.Button(rect, screenRect, "Market value", descending, "What the list is sorted by.", ReadSortChoices);
// ReadSortChoices returns a SortChoices: sorts and groups as SortOptions, the ones in use, and what a pick does
```

Also: `SortOption(key, label, icon, accent, tip)`, `SortChoices.more` (a More card with a search), `SortMenu.ButtonWidth`.

### Area picker

![The area picker](Docs/Images/AreaChoices.png)

Unrestricted and each area wearing its colour, the one in use lit, an area shown on the map while
hovered, and Manage areas at its foot.

```csharp
AreaChoices.Open("Area for 3 colonists", map, pawns, null, null, null, area => Restrict(pawns, area));   // opens itself
```

### Manage areas

![The themed Manage Areas window](Docs/Images/ManageAreasWindow.png)

The game's Manage Areas window in the theme.

```csharp
Find.WindowStack.Add(ManageAreasWindow.For(map));
```

### Dial

![A dial](Docs/Images/Dial.png)

A radial dial for things picked often: rings of items round a hub, the one hovered named in the hub,
the one in use lit, with badges and a right-click menu of each item's own.

```csharp
List<List<DialItem>> rings = Dial.InTurn(favourites, out int left);   // six, then twelve, then eighteen
Find.WindowStack.Add(new Dial(rings, new DialHub { label = "Favourites", icon = starIcon }, centre, "My dial", rightHeld: false));
```

Also: `DialItem` (`icon`, `badge`, `lit`, `faded`, `act`, `options`), `Wedge.Fill`, `Wedge.Border`.

### Hover cards

![A hover card](Docs/Images/HoverCards.png)

![A hover card with an accent](Docs/Images/HoverCardsAccent.png)

The theme's tooltip: a heading with a line under it, and the body. With an accent it takes the
colour of what it's about. Every tip in the game is drawn this way while Core is loaded; a mod asks
for one by the rect it's over.

```csharp
HoverCard.Region(rect, "Research", "Electricity: 1,240 of 1,600 points.", accent: Theme.HighlightBlue);
CoreWidgets.Tip(rect, "Settings", "Open this tab's settings.");        // the same, shorter
HoverCard.DrawPlaced(id, position, title, body, accent, "My part");    // placed by you, as a HUD column's cards are
```

Also: `HoverCard.ContentRegion` (a card of your own content), `HoverCard.Request` and `BeginRequests` / `EndRequests` (cards built only when wanted), `TextCard.Region`, `CoreWidgets.LazyTip`.

### Card parts

![Card parts](Docs/Images/CardParts.png)

Sections and rows for a richer hover card of your own.

```csharp
Rect section = CardParts.Section(rect, alpha, "Wealth", "48,210", Theme.TextYellow);
CardParts.Row(x, ref y, width, "Items", "21,460", Theme.TextBright, alpha);
```

Also: `CardParts.SectionHeight`, `Marker`, `TextHeight`.

---

## Numbers and charts

### Bars and gauges

![Bars and gauges](Docs/Images/Bars.png)

A bar with ticks where something changes (mood's breaks) and a marker where it's heading; a gradient
bar; a range with its average; gauges with quarter marks and a mark of their own; a flat level; and
rows of a name, a bar and a value, coloured by how full they are.

```csharp
Rect inner = Theme.Bar(rect, mood, moodColour);
Theme.BarTick(inner, breakAt, mood >= breakAt);
Theme.BarMarker(inner, heading, Color.white);
CoreWidgets.Gauge(rect, 0.45f, Theme.HighlightRed, 1f, null, 0.7f);
CoreWidgets.BarRow(row, icon, colour, "Food", 84f, "82%", 40f, 0.82f, 8f);
```

Also: `Theme.GradientBar`, `CoreWidgets.RangeBar`, `Level`, `Theme.LevelColor`.

### Bar looks

![Bar looks](Docs/Images/BarLooks.png)

A living look over a bar's fill, saying what the bar is without changing its colour or what it
means: a shield's hex field, psyfocus's mana, heat's glow and fuel's flow, each a `BarLookDef`. It's
drawn over what `Theme.Bar` filled, its patterns held to the bar's start so they stay put as the fill
slides, and its leading edge lit. Mana's motes, heat's embers and fuel's bubbles rise only while
animations are on. Every
look follows Living bars, under Effects in Core's settings.

```csharp
Rect inner = Theme.Bar(rect, level, colour, out float shown);
BarLooks.OverFill(look, inner, shown, colour, seed);
```

Also: `BarLooks.Draw` over any part of a bar, `BarLooks.Playing`, `BarLookWorker` and
`BarLookFrame` to draw your own, `SettingsCards.BarLooksTick` for the tick in your own settings.
`Common/Defs/BarLookDefs.xml` describes Core's three.

### Stat rows

![Stat rows](Docs/Images/StatRows.png)

Rows that say a number: on a key strip with shares, in a card's section, as stat lines with a bar on
a group card, and as info rows (a name, an icon, a value) lined up on their middle.

```csharp
CoreWidgets.StatRow(ref line, icon, Theme.TextGreen, "Buildings", "81,200", null, "65%");
Theme.StatLine(ref y, x, width, icon, "Accuracy, medium range", "87%", Color.white, 0.87f, Theme.HighlightBlue);
Theme.InfoRow(ref y, x, width, ref mid, "Leader", crownIcon, "Ayla Kesh");
```

### Readouts

![Readouts](Docs/Images/Readouts.png)

A summary strip of counts with how they moved, a readout with its bar (glowing when critical),
two sides head to head, and numbers as the series writes them, with a trend arrow.

```csharp
CoreWidgets.Readout(rect, icon, Theme.HighlightRed, "Starving", 0.04f, critical: true);
CoreWidgets.HeadToHead(rect, "Raids", tip, won, lost, "12 won", "3 lost", Theme.HighlightGreen, Theme.HighlightRed);
string text = CoreWidgets.ShortAmount(125400f) + " " + CoreWidgets.PercentChange(before, now);   // "125k +12%"
Color colour = CoreWidgets.ChangeColor(before, now);
```

Also: `CoreWidgets.TrendArrow`, `Silver`, `Amount`, `GameDate`, `ShortGameDate`, `Duration`, `LabelOf`.

### Charts

![Charts](Docs/Images/Charts.png)

`LinePlot`: a chart's lines drawn smooth into a texture of their own, made again only when they
change. `DonutChart`: a ring split by value, the hovered part standing out. Axes and labels are
yours to draw.

```csharp
private static readonly LinePlot Plot = new LinePlot();
private static readonly DonutChart Ring = new DonutChart();

if (Plot.Begin(plotRect, dataVersion))            // only when the data changed
{
    Plot.Line(wealth, Theme.HighlightYellow, 2f, fill: 0.22f);
    Plot.Line(buildings, Theme.HighlightGreen, 2f, 0f);
    Plot.End();
}
Plot.Draw(plotRect);
Ring.Draw(ringRect, values, colours, hovered);
```

### Trends

![Trend cards](Docs/Images/Trends.png)

A number over time on a card. `TrendBook` is a game component a mod subclasses to sample numbers four
times a day for a year, kept in the save by id; `TrendCard` draws one, on a fixed range or its own.

```csharp
TrendCard.Draw(rect, "Kesh Union goodwill", icon, Theme.HighlightGreen, Theme.TextGreen, series, new IntRange(-100, 100), true);
```

Also: `TrendBook`, `TrendSeries`.

### Beams

![Beams](Docs/Images/Beams.png)

The theme's lines, as the research tree draws them: dim at rest, lit where something's happening,
with pulses running along them (still in the picture, as animations were off), rounded corners on
square paths.

```csharp
Vector2[] path = Beams.Round(squarePath);
Beams.Rest(path, zoom, offset, Beams.RestColor, Beams.Width);                    // at rest
Beams.Along(path, Beams.Length(path), zoom, offset, Theme.HighlightGreen, Beams.Width);   // pulsing
```

Also: `Beams.Link`, `Stretch`, `DoneAlpha`, `ThinWidth`; the pulses follow the player's pulse speed.

### Hub graph

![A hub graph](Docs/Images/HubGraph.png)

A hub with bubbles round it and bubbles off those, on the theme's lines: dragged, zoomed, searched,
with levels as arcs. The hovered bubble's ties light up.

```csharp
private static readonly HubGraph Graph = new HubGraph();

Graph.Draw(rect, key, Theme.HighlightBlue, picked, (nodes, levels) => BuildGraph(nodes, levels), search);
```

Also: `GraphNode` (its label, icon, accent, parent, level, `also` ties), `HubGraph.Arrange`, `Hint`.

### Graph list

![A graph as a list](Docs/Images/GraphList.png)

The same graph as a list, for players who'd rather read: the hub, the inner ring as group cards that
fold, what hangs off them as rows on a rail.

```csharp
private static readonly GraphList List = new GraphList(page, () => Settings.folded, () => MyMod.Instance.WriteSettings());

List.Draw(rect, key, picked, (nodes, levels) => BuildGraph(nodes, levels));
```

### Zoom view

![A zoom view](Docs/Images/ZoomView.png)

Drag to move and the wheel to zoom about the mouse, smooth or in steps, fitted to the panel, with a
reset once it's moved.

```csharp
private static readonly ZoomView View = new ZoomView(0.6f, 3f, 0.05f);

View.HandleInput(viewRect);
Vector2 onScreen = View.ToScreen(point);
if (View.Moved && CoreWidgets.IconButton(reset, CoreWidgets.ResetTex, "Reset view")) View.ResetView();
```

Also: `ZoomView.Fit`, `Visible`, `offset`.

### Details flow

![A details panel](Docs/Images/DetailsFlow.png)

A details panel's parts down a column, or across a strip at a tab's top: a band with its face, a pair
of gauges, cards of fact rows (the rows run on into the next column), and a description cut to fit.

![Details across a strip](Docs/Images/DetailsFlowStrip.png)

```csharp
private static readonly DetailsFlow Flow = new DetailsFlow();

Flow.BeginColumn(inner, shownThing);
Rect band = Flow.Band(76f);
Flow.Pair(true, 44f, out Rect first, out Rect second);
Flow.Card("Built from", hammerIcon, Theme.TextDim, "one | all four", Theme.TextFaint, rows);   // a list of FactRow
Flow.TextCard(description);
Flow.EndColumn();
```

Also: `DetailsFlow.BeginStrip`, `BandFace`, `BandText`, `Heading`, `FactRow`.

---

## Pawns and the game

These need a game, so they were drawn with the colonists of a quick-test map.

### Portraits

![Portraits](Docs/Images/Portraits.png)

A pawn's portrait framed as the Bio tab's, in a card or a row, its frame in mood's colour; any pawn
whole in a slot (a person, an animal, a mech); and mood's colour at each level by the pawn's own
break thresholds.

```csharp
Color mood = CoreWidgets.MoodColor(pawn, level, CoreWidgets.MajorBreakColor);
CoreWidgets.Portrait(slot, pawn, mood);
CoreWidgets.PawnPicture(slot, animal, Theme.HighlightBlue);
```

Also: `CoreWidgets.PortraitPicture`, `PawnPictureInside`.

### Skill rows

![Skill rows](Docs/Images/SkillRows.png)

A skill's row as Colonist Card draws it, with passions; options show the next level in gold and a
fill that slides when the level changes.

```csharp
SkillRow.Draw(rect, skillRecord, labelWidth);
SkillRow.Draw(rect, skillRecord, labelWidth, new SkillRowLook { nextStretch = true, slide = true });
```

Also: `SkillRow.RowHeight`, `PassionLooks.Icon`, `PassionLooks.Wash`, `SkillCapDef` (skills past 20).

### Skill card

![A skill's hover card](Docs/Images/SkillCard.png)

A skill's hover card: its level, and the stats it drives with the skill's part in each, as bars. A
mod's own stats come too.

```csharp
SkillCard.Region(rowRect, id, skillRecord, "Click to see every stat.");
SkillEffects.For(skillDef, pawn, effects);        // what it reads: a List<SkillEffect> to fill
```

### Need rows

![Need rows](Docs/Images/NeedRows.png)

A need's row with the game's thresholds ticked; options add its trend, where it's heading, a sliding
fill and mood's colour by the pawn's breaks.

```csharp
NeedRow.Draw(rect, need, pawn, labelWidth, valueWidth);
NeedRow.Draw(rect, need, pawn, labelWidth, valueWidth, new NeedRowLook { trend = true, instantMarker = true, slide = true });
```

Also: `NeedRow.RowHeight`, `NeedRow.Thresholds`.

### Mood bars

![Mood bars](Docs/Images/MoodBars.png)

A mood's bar through the moods it passes by the pawn's own break thresholds, with a marker where it's
heading.

```csharp
CoreWidgets.MoodBar(rect, pawn, mood.CurLevelPercentage, mood.CurInstantLevelPercentage);
```

### Relations

![Relations](Docs/Images/Relations.png)

Two pawns' opinions of each other on one bar, one opinion's lane in the colour of the kind it falls
in, and every kind of relation with its colour and icon.

```csharp
CoreWidgets.OpinionBar(rect, mine, theirs);
CoreWidgets.OpinionLane(rect, opinion);
RelationKindDef kind = RelationKindDef.ForRelation(relation) ?? RelationKindDef.ForOpinion(opinion);
```

Also: `RelationKindDef.All`.

### Traits

![Traits](Docs/Images/Traits.png)

An icon and colour for every trait, a mod's too. The colours are Core's own (good, bad, mixed, who
they are, psychic), the same under every palette; players change them in Core's settings.

```csharp
TraitLook look = TraitLooks.For(trait);
CoreWidgets.Tag(rect, trait.LabelCap, look.accent, look.icon, look.accent);
```

A mod's own traits get a look with a `TraitLookDef`, or its own icons with a `TraitLookHookDef`.

### Age and gender

![Age and gender](Docs/Images/AgeAndGender.png)

An age tag's colour, icon and words through a life (baby, child, adult, elder, ancient, and a blue
"age-proof" for a pawn who can never get an age condition), and a gender's symbol in a colour each.

```csharp
Color tint = AgeInfo.Tint(pawn, ageProof: true);
CoreWidgets.Tag(x, y, 22f, AgeInfo.Label(pawn), AgeInfo.Icon(pawn, true), tint, AgeInfo.TextColor(tint), null, null);
GenderLooks.Draw(rect, pawn.gender);
```

Also: `AgeInfo.Title`, `LifeShare`, `ColorAt`, `AgeProof`, `GenderLooks.Color`, `GenderLooks.Icon`.

### Age card

![An age tag](Docs/Images/AgeCard.png)

The age tag's hover card, with the next birthday's chance of a new age condition.

```csharp
AgeCard.Region(tagRect, pawn, AgeInfo.Title(pawn), ageProof: true);
```

### Activity

![Activity](Docs/Images/Activity.png)

What a pawn is doing, as a kind with a colour and an icon: danger, warning, drafted, rest,
recreation, eating, work or idle. Jobs and mental states map to kinds in XML
(`Common/Defs/ActivityLookDefs.xml`), so a mod's own jobs can join.

```csharp
ActivityLookDef look = ActivityLookDef.For(pawn);
CoreWidgets.IconSquare(square, look.Icon, look.color);
```

### Health

![Health](Docs/Images/Health.png)

The bleeding heart (blood left, draining while bleeding), and the facts a health card says: bleeding,
time to bleed out, when bleeding stops, when wounds will have healed, how an illness will go, and
the capacities worth a glance.

```csharp
CoreWidgets.BleedingHeart(rect, bloodLeft, bleedRate, bleeding);
string bleedOut = HealthFacts.BleedOut(pawn, false);
HealthFacts.Healing(pawn, forecast);              // fills a HealthFacts.HealingForecast
if (HealthFacts.TryPrognosis(hediff, out HealthFacts.Prognosis prognosis)) { ... }
```

Also: `HealthFacts.Bleeding`, `TicksToBleedOut`, `TicksUntilAllBleedingStops`, `AtAGlance`, `ShowsPercent`, `CoreWidgets.HeartBeat`.

A prognosis races immunity only where immunity can be built: toxic buildup, asthma and an artery
blockage carry the game's immunity comp only for how their severity changes, so they have none.
A chronic condition has no prognosis and no percentage, as its stage's words say how bad it is,
unless its def always shows its severity (organ decay). Nor does a level a mod counts in whole
numbers on a plain condition show a percentage.

### Medical care

![Medical care](Docs/Images/Care.png)

A medical care level's picture and label, and a row of buttons for the levels, levels a mod adds
included.

```csharp
CareLooks.Buttons(position, buttonSize, current);
string label = CareLooks.Label(current);
```

Also: `CareLooks.Levels`, `Icon`, `ButtonsWidth`, `AddLevels`, `AddIcons`.

### Quality

![Quality](Docs/Images/Quality.png)

A quality's colour, from XML, with Quality Colors' and Itemization Overhaul's colours loaded with
those mods.

```csharp
Color? colour = QualityColorDef.For(QualityCategory.Masterwork);
Color? framed = QualityColorDef.For(thing, out bool animated);
```

### Factions

![Factions](Docs/Images/Factions.png)

How a faction looks in every mod: its icon in its colour, a button for its info card, where it
stands with the player in Core's own colours (ally, neutral, hostile), its goodwill on a bar, and
its hover card.

```csharp
if (FactionLooks.Button(iconRect, faction)) { }      // opens its info card
FactionLooks.GoodwillBar(rect, faction.PlayerGoodwill, FactionLooks.RelationAccent(faction), 1f);
string standing = FactionLooks.Standing(faction);    // "Ally (+82)"
```

Also: `FactionLooks.Icon`, `RelationText`, `Tip`, `FactionCard`.

### A pawn's game icons

![Game icons for a pawn](Docs/Images/GameIconsColonist.png)

[Game icons](#game-icons) for everything about a pawn: work types, skills, needs, capacities, body
parts and thoughts.

```csharp
Texture icon = GameIcons.For(thought.def);
```

---

## Motion

### Reveals

Something coming into view: it fades in, rises or slides a short way to its place, or pops in, as
it's first drawn, again once it's been away, and again when what it shows changes. Its parts follow
it one after another, and touches can play as it lands. It's all done within 0.32 seconds
(`Reveal.Longest`), however many parts it has. Only what's drawn moves, never the layout,
and with animations off in Core's settings, or **Windows fade in** under them, it's all there at
once. With **Windows fade out** off, as it comes, a window closes at once, as the game's do. They're
two ticks, so a window can come in and close at once, or the other way round. Check `Reveal.On` for anything of your own that
moves in time with a reveal coming in, and `Reveal.OutOn` for a window of your own going out as it
closes. In dev mode, **Show the reveals**
under UI Rethemed in the debug actions plays each look and touch side by side.

```csharp
using (Reveal card = Reveal.In(this, picked, rect, RevealLook.Rise))     // again for each new pick
{
    DrawCard(card.rect);                                                 // draw at card.rect, not rect
    for (int i = 0; i < rows.Count; i++)
    {
        using (Reveal row = card.Part(i, RowRect(card.rect, i), RevealLook.FromLeft))
        {
            DrawRow(row.rect, rows[i]);
        }
    }
    DrawNumber(card.Count(harvest));                                     // counting up as it comes
    card.Shine(card.rect);                                               // a sheen across it as it lands
}
```

A themed window is the main card: `OpensWith(RevealLook.Rise)` in its constructor has the whole
window rise into place as it opens, and what's in it follows as parts of its `Opening`, a gallery's
cards rippling in from the top left. However it's closed, it plays all of that backwards first and
only then leaves the window stack; `Closing` says when, for anything it draws outside itself:

```csharp
using (Reveal tile = Opening.Part(row + column, cell, RevealLook.Rise))
{
    DrawTile(tile.rect);
}
```

What something else lays out, such as a details flow, takes the forms with no rect, which move
everything drawn inside them. A details panel's band leads and the rest follow it down the column,
each a part of its own. As the window opens, the band comes in with the window (`Still`):

```csharp
Reveal lead = Reveal.In(flow, picked, firstPick ? RevealLook.Still : RevealLook.Rise);  // again for each pick
using (lead) { DrawBand(flow.Band(84f)); }
using (lead.Part(0, RevealLook.Rise)) { flow.TextCard(description); }   // then each card under it
using (lead.Part(1, RevealLook.Rise)) { flow.Card(title, icon, color, null, color, rows); }
```

Looks: `RevealLook.Fade`, `Rise` (the theme's way in), `Drop`, `FromLeft`, `FromRight`, `Pop` (for
icons and buttons) and `Still` (nothing moves: a moment to time parts and touches by), each one
changeable (`look.time`, `Delayed`). Touches: `Shine`, `Ping` (a ring of light out from its edge),
`Flash` (a glow in from its edges), `Accent` (a title bar's line along its foot) and `Count`. Also:
`shown` (how far in it is, for a bar filling) and `Reveal.Again(id)`.

## Without a picture

These modules draw nothing of their own, or nothing that stands still for a picture:

| Module | What it's for |
| --- | --- |
| `ThemeMotion` | Hover fades, folds (`Unfold`), flyout pops, easing, and `Follow` for a value easing to its target; all off when the player turns animations off |
| `Failsafe` | The watch on a draw: `Run(part, draw)`, `Watch` / `Unwatch`, `Fail`, `Failed`, `Reload`, `Later` (run after the draw) and `Label` (a part's name in the player's language) |
| `ModCode` | A guard round calls into other mods' code (`Read`, `Run`), naming your mod in the log if it throws |
| `ModMember`, `MemberPath`, `ModCall`, `ModHooks` | Reading another mod's fields, properties and methods named in XML, and the base for your own hook defs (`ModHookDef`, `HookParts`, `HookColor`) |
| `UIModOverrides` | `UIModOverrideDef`: takes another UI mod's patches off what your theme draws, once loading is done, with one warning saying so |
| `PatchReport` | Names other mods patching what a theme replaces, for a warning and a settings line |
| `StartupLog` | The one line in the log saying your mod started, its version and how many methods it patched |
| `WindowHooks`, `Linger` | Two moments every frame a tab can count on (`EachFrame`, `BeforeWindows`), and details that stay a moment after the mouse leaves |
| `TabSize`, `ColumnShares`, `ColumnShare` | A main tab's size (fit to the screen or scaled, with its settings), and two or three columns' widths |
| `TrendBook` | A game component sampling numbers four times a day for a year, kept in the save (see [trends](#trends)) |
| `GameScope`, `Unpatched` | Caches that let go when a game is left, and a game method without other mods' prefixes |
| `PawnCardDef`, `PawnCards` | Cards of hediffs, genes or other defs a pawn can have, added in XML, with their hover card (`PawnCardTip`) |
| `StatLookDef`, `ThingIconDef`, `BuildableIconDef` | How a number looks as a bar or a fact, and a thing or buildable a mod draws itself, drawn by that mod's method |
| `PickSet<T>`, `ListDrag` | Which rows are picked (with drag and shift-click), and a list scrolled while a row is dragged near its edge |
| `SettingsWindow` | A mod's settings window at a size of its own, or drawn in the theme as Core's is and dragged by its name (`UseTheme`) |
| `ThemeLook`, `Theme.Override` | The look players pick; `Theme.Override(palette, pattern)` shows a look of your own for a while without touching theirs |
| `ThemePaletteDef`, `PatternDef` | Presets (colours, pattern and corners) and patterns as defs any mod can add |
| `ModThemeDef`, `ModColorsDef` | Your mod's own tab in Core's settings: which of the theme's colours it uses, colours and pattern picks of its own (`Theme.ModColor`, `Theme.ModPattern`), and colours you ship for it |

A mod that follows Core's theme with a `ModThemeDef` or `ModColorsDef` can show the "UI Rethemed -
Core, theming supported" banner on its Workshop page:

```bbcode
[url=https://steamcommunity.com/sharedfiles/filedetails/?id=3832843406][img]https://raw.githubusercontent.com/LazyFridayStudio/Rimworld-Mods-Images/main/UIRethemedCore/SupportsCore.png[/img][/url]
```

## Compatibility

Core is on the Workshop and other mods are built on it, so nothing public is removed, renamed or
given a new signature: what's added comes as new members and overloads. A mod that uses something
new needs that version of Core, which its changelog names. Core supports RimWorld 1.6 and 1.7.

The icons are [Phosphor](https://phosphoricons.com)'s, MIT licensed (`Licenses/Phosphor.txt`), bar
two drawn for Core in its style (`handcuffs`, and `prisoner-uniform` on its t-shirt); six of
the patterns are Inkscape's, public domain (`Licenses/InkscapePatterns.txt`).
