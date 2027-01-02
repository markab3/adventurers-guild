# Frontend

## Technology

Godot 4 with C# (ADR-001).

## Responsibilities

TBD

## Godot Client Architecture

TBD

### Scene Structure

Chosen (owner may change). Portrait, base viewport 390x844, `canvas_items` stretch, `expand` aspect, Compatibility renderer. Implemented in `game/scenes/main.tscn` and `game/scripts/Main.cs`.

```
Main (Control, Main.cs; applies the stone Theme)
├── Background (ColorRect)
├── Safe (MarginContainer)            # margins = OS safe area (notch, system bars), phones only
│   └── VBox
│       ├── StatusBar                 # thin: date (left), gold, wages due, infamy pips
│       ├── Content                   # exactly one screen visible at a time
│       │   ├── MapScreen             # map area on top, action pane below
│       │   ├── GuildScreen           # list of all characters (see "List Screens")
│       │   ├── HiresScreen           # this month's candidates
│       │   └── HoldingsScreen        # buildings, drill down into a storehouse
│       └── TabBar                    # four toggle buttons in one ButtonGroup: Map, Guild, Hires, Holdings
└── StoneGrain (TextureRect)          # generated noise overlay, ignores input
```

- Selecting a tab shows its screen and hides the others (`Main.ShowScreen`).
- Status bar values come from `game/scripts/mock/MockData.cs`, the only place for MOCK values. All values are placeholders from the mockups, not game rules.
- Touch targets: tab buttons are at least 44 px high (`StoneTheme.MinTouchHeight`). Safe-area maths is plain logic in `src/AdventurersGuild.Core/SafeArea.cs` (unit tested); `Main.cs` feeds it the OS values on Android and iOS only.
- The map screen (card 3 of 5) is described under "City Map Screen" below. The game launches on a separate title scene (see "Title Screen"); this tree is the map view it leads to. `MapArea` also holds the floating `TimeControls` (see "Time Controls").

### City Map Screen

Chosen (owner may change). All values shown are MOCK (`game/scripts/mock/MockData.cs`, plus the MOCK district file `game/data/maps/tor_caelis.json`, format in [data-model.md](data-model.md)). Code in `game/scripts/map/`.

```
MapScreen (MapScreen.cs: loads the district file, builds display data from MOCK state, wires tap to pane)
└── Layout (VBox)
    ├── MapArea (MapView.cs, %MapArea)      # fits the map into its rectangle, handles taps, delegates drawing
    ├── Legend (%Legend, %LegendRow)        # strip under the map: You, rivals, "hatched: old report"
    └── ActionPane
        └── Scroll > ActionContent (ActionPaneView.cs, %ActionContent)
```

- **Renderer interface.** `IMapRenderer` (`Prepare`, `Draw`) is the only thing that knows how the map looks. `MapView` owns the layout fit, selection and hit testing and calls the renderer; `MapView.Renderer` can be swapped. `CoastalMapRenderer` (the default since 2026-12-29) is the coastal medieval city look; `FlatMapRenderer` is the placeholder look from the mockups, kept and switched on by the DEBUG panel toggle (`MapView.UseFlatRenderer`). `IMapRenderer` also has `Detach` (remove what the renderer added to the canvas when it is swapped) and `Counter` (work counters for tests). The coastal renderer adds `MapLayer` (`Node2D`, no input) children to the `MapView` and keeps the static picture in them (sea, land, districts, decoration; moved and scaled by the camera, redrawn only on change); only the label layer is redrawn per pan or zoom step. Details: [city-map.md](../features/city-map.md) "How the map is drawn". Renderers get `DistrictDisplay` (owner kind, colour, control, territory flag, age label), not rules.
- **Look (FlatMapRenderer).** Yours: player colour overlay whose opacity grows with control (`0.1 + 0.78 * control / max`, a placeholder scale; the saturation scale is an owner open question), solid light border at or above the mock threshold, thin dashed border below it. Other guilds: their colour plus diagonal hatching and the label `last known: M<n>`. Unknown: dark base, hatching, `no information`. Neutral: plain stone. Selected district: gold ring. Headquarters: star by the label.
- **Camera.** `MapCamera` in Core (plain C#, unit tested) holds zoom and pan: `view = map * Scale + Offset`. It converts screen to map and back, zooms about a point, applies a two-finger pinch step and clamps. `MapFit` (scale and offset) is the transform handed to renderers in `MapScene.Fit`, together with `MapScene.ViewSize`. Renderers cache geometry in map space (`Prepare`, called when the map or display data changes) and transform it in `Draw`, which runs on every pan or zoom step.
- **Zoom and pan limits (chosen, owner may change; owner question in main-ui.md).** Scale is in view pixels per map unit. Minimum: the whole city just fits the view (about 0.35 on the test phone sizes). Maximum: 2.5 (`MapCamera.DefaultMaxScale`). The map opens at scale 1 centred on the headquarters district. Pan clamp: where the city is larger than the view along an axis, the view stays inside the map (no empty border, it cannot be dragged off screen); where it is smaller, it is centred.
- **Gestures (not tested on a device).** `MapView` handles one pointer and two fingers. One pointer is the real mouse or the mouse Godot emulates from the first finger (default touch-to-mouse emulation). A press starts a `TapDetector` (Core, unit tested): moving more than 10 pixels (chosen) makes it a drag that pans the map by the pointer movement and can never become a tap, even if the pointer returns. Release without drag selects the district under the point (`CityMap.HitTest` on the camera-converted map point); selection happens on release, not on press. Pinch: the screen touch events (`InputEventScreenTouch` and `InputEventScreenDrag`, read in `_Input`, only fingers that start inside the map area) are tracked; with two fingers down the single-pointer gesture is cancelled and ignored until the pointer is released, and each drag step calls `MapCamera.Pinch` with the change in finger distance, zooming about the finger centre while the centre also pans. Desktop testing aid: left mouse drag pans, the mouse wheel zooms about the cursor (factor 1.15 per notch).
- **Labels.** District labels keep a fixed 12 px size. At each draw a label is shown only if its text box fits inside its district polygon on screen and does not overlap a label of higher priority (`LabelPlacement` in Core, unit tested; priority: headquarters, then yours, then rivals, then bigger on-screen area). Zooming in therefore reveals more labels; fully zoomed out few or none are shown. Districts outside the view are not drawn; hatch lines are left out below scale 0.45.
- **Tap outside.** A tap outside every district (outside the city, when zoomed out) changes nothing. `MapView.DistrictSelected` fires with the id; `MapScreen` fills the pane.
- **Action pane.** Overview hint until a district is selected. Then: name, type tag, control text and bar with a gold threshold tick, intel pips, rival note ("Held by X, last known Month N. Information may be out of date.") for rival districts, "If controlled" bonus line, and the mission list. Locked missions are disabled, dimmed, and show their reason text. Tapping an unlocked mission row opens the mission dialog (see "Mission Dialog" below). The pane scrolls.
- Mission availability, requirement texts, bonus text, control values, threshold (50) and rival names are mock placeholders; the code applies no rules to them.

### Mission Dialog

Chosen (owner may change). Code in `game/scripts/missions/`; rules in Core (`MissionCoverage`, `MissionRunner`, `MissionCatalogue`, `MissionProgress`). Behaviour: [main-ui.md](../features/main-ui.md) "Mission dialog". The 2026-12-28 owner statement (requirement checklist, Start only when covered) is built.

```
MissionDialog (full-rect Control, added under Main/Safe)
├── Scrim                      # dims, swallows taps (modal)
└── Margin > Frame > Layout (VBox)
    ├── Header (MissionTitle, DistrictLabel "<district> · takes N days (MOCK)")
    ├── TeamLabel              # MissionDialog.TeamText(def)
    ├── Checklist > Req_<i> (Tick, ReqLabel "Lockpicking 2", CoveredByLabel), ChecklistHint
    ├── CharacterScroll > CharacterList > Row_<id> ...   # toggle Buttons: PortraitView, name, role + contributing skills, TickBox, ReasonBand when unavailable
    ├── StartNote              # only when the runner refuses
    └── Footer (CancelButton, StartButton > StartLabel)   # the label wraps "what is missing"
```

- `ActionPaneView.MissionChosen(mission, district)` fires for unlocked rows; `MapScreen.OpenMissionDialog(mission, districtId)` looks the mission up in the Core catalogue (by name) and opens `MissionDialog` over `%Safe`. It is public so a test can open a mission no district lists (availability by district stays MOCK in `MockData.Districts`).
- **Session.** `MissionPlay` (static, like `MockData`) holds the Core `MissionRunner` attached to the `GameClock` that `Main` creates. `Main._Ready` calls `MissionPlay.Begin(clock)`: roster restored, runner with the MOCK seed (`MockData.MissionSeed`), the two MOCK starting situations (Sela on Burglary, Jory wounded 24 days, via `MissionRunner.Track`). `MissionPlay.Changed` (a day passed, a mission started or finished) and `MissionPlay.Finished` (a `MissionResult`) are static events; every subscriber unsubscribes in `_ExitTree`.
- **Character state.** `MockData.Character.Agent` is the Core `MissionAgent` (status and progression; `Progress` on the character is the same object, so level-ups and mission results are shared). `MockData.IsAway`, `IsInjured`, `SendAway`, `TeamFor` and the eligibility MOCK are gone. `MissionEligibility` and `TeamSize` stay in Core with their tests but the UI no longer uses them.
- **Checklist and Start** use `MissionCoverage.Evaluate` on the selected agents; Start text lists the team-size problem and the uncovered requirements. `MissionPlay.Start` calls `MissionRunner.Start` with the clock's date; a refusal (the runner re-checks everything) is shown in `StartNote` and the dialog stays open.
- **Running missions.** `RunningMissionsView` (node `%RunningMissions`) sits under the action pane's scroll area: `RunningToggle` button, `Active_<i>` cards (`ActiveName`, `ActiveLeft`, `ActiveTeam`, `ActiveBar`). Days left and fraction are `MissionProgress` (Core) from the clock's date and `DayFraction`.
- **Results.** `ResultToasts` (added by `Main` to `%Content`, above the screens) stacks one `ResultToast_<n>` card per `MissionFinished`, with `DismissButton`. `ResultToasts.Lines` builds the text from the `MissionResult`.
- **Control.** `MissionPlay.StateFor(id)` returns the MOCK district state with control reduced by the control lost (never below 0). `MapScreen` redraws the map (`MapView.UpdateDisplay`, camera and selection kept) and re-shows the open district panel when a mission lost control. Districts held by rivals have MOCK control 0, so a control loss there changes nothing visible (the card still reports it).
- Portraits are drawn by `PortraitView` (the owner's art, see List Screens), the tick in `TickBox`.
- Not verified: look on a device, the feel of touch scrolling of the character list (a `StoneScroll`, headless tested only), fit of the dialog on a 360 x 640 phone with a long checklist (headless font metrics are larger than real ones; the character list gets 68 px there headless, more with the real font).

### Events (screen, toast, badge), intel pane and locations

Chosen (owner may change). `EventsScreen` (`game/scripts/lists/`, a `ListScreen`) lists `MissionPlay.World.Events` newest first and raises `DistrictChosen`; `Main` shows the map and calls `MapScreen.ShowDistrict` (select and centre). `EventToasts` (`game/scripts/missions/`) queues the entries of `MissionPlay.EventAdded` (raised for every Events log entry of the running game) and shows one for 3 real seconds in `_Process`; `Advance(seconds)` lets tests skip the wait. `Main` keeps the unread count for the badge on `EventsTab`. `ActionPaneView` reads `DistrictView.Know`, the player's Core `IntelView` of the district (levels and level 5 contents; no rule lives in the view), and `ActionPaneView.Signature` lets the map screen show the pane again only when it changed. `GuildScreen.LocationText` and the dialog rows read `MissionPlay.LocationOf`. The DEBUG intel buttons are `MapScreen.DebugSetIntelLevel`.

### List Screens (Guild, Hires, Holdings)

Chosen (owner may change; layout per `mockups/roster.png`, `hires.png`, `holdings.png`, `storehouse.png`). Code in `game/scripts/lists/`; the scenes only attach the scripts, the contents are built in code.

```
ListScreen (base: Margin > Frame > Header (Title, Aside), Scroll > List; Rebuild() runs on show)
├── GuildScreen      # one Row_<id> card per character
├── HiresScreen      # one Hire_<id> card per candidate, plus a footnote
└── HoldingsScreen   # Building_<id> rows; tapping a storehouse swaps the list for its Inventory and a BackButton
```

- **Guild.** Plain scrolling list of the whole roster: portrait, name, monthly wage, role and status (Idle, Busy: mission in district, Wounded or Imprisoned with days left; `MissionPlay.StatusText`), level with missions attempted and succeeded (`ProgressLabel`), six ability scores (STR DEX CON INT WIS CHA) and skills as chips. No detail screen (the owner asked for a list only). The one button on a row is the level-up arrow (`LevelUpButton`, 48 px, drawn `GreenUpArrow`), shown while the character has pending level-ups, **under the portrait** in `LeftColumn` (portrait width 56 px, 48 px high; the column has the same width in every row); it swaps the list for `LevelUpScreen` (Margin > Frame: header with pending count, info card from `GuildScreen.BuildCard`, `Scroll` > `SkillList` of 24 `Skill_<name>` buttons with three `SkillCircle` each, footer with `CancelButton` and `SaveButton` outside the scroll). Debug builds add a DEBUG label with two stacked buttons per row (temporary, marked for removal in `GuildScreen.cs`). Details and chosen behaviour: [character-progression.md](../features/character-progression.md) "Built UI". The header shows the agent count and the sum of the listed wages.
- **Hires.** One card per candidate: portrait, name, source tag (City or the controlled area), role, six scores, skill chips, fee, wage and a Hire button. Hire calls `MockData.Hire`, which hires through the Core `GuildState.TryHire`: the fee is deducted from the guild gold and the character joins the roster (the card goes); when gold is short nothing happens (the disabled button with the reason is a separate card; see [guild-finances.md](../features/guild-finances.md)). Candidates come from `HireGenerator` in Core (`src/AdventurersGuild.Core/HireGenerator.cs`): a seeded `System.Random`, always 3 base candidates plus a caller-given number of extras; the same seed and inputs give the same candidates. The pools (names, roles, skills, stat, wage and fee ranges), the seed, the extra count (1, standing in for the slums) and the source labels are MOCK in `MockData.cs`. There is no month cycle yet, so the list is generated once; "changes every month" is not yet wired.
- **Holdings.** List of buildings (headquarters, storehouses) with the district as a tag and slot usage. Tapping a storehouse shows its inventory (letter glyph, item, count) under a Back button; Back returns to the list. The headquarters row is not tappable (the owner stated drill down for storehouses only). Buildings, slot counts and items are MOCK.
- **Portraits** use `PortraitView` (`game/scripts/missions/PortraitView.cs`): property `PortraitId` (1 to 54) loads `res://assets/portraits/portrait_NN.png` (54 owner-supplied square PNGs, 322 to 400 px, native size, mapping in `game/assets/portraits/SOURCE.md`) and draws it to fill a square 56 x 56 px frame with a dark outer line and a thin gold line (chosen, owner may change; the mockups were 6:7, the art is square so nothing is cropped). The control uses linear filtering with mipmaps and the `.import` files generate mipmaps; no upscaling. An unknown id draws an empty dark frame. The greyed-out handling in the mission dialog is the row's modulate and is unchanged. The procedural silhouette is gone.
- **Names and portraits for new characters** come from `CharacterGenerator` in Core (`src/AdventurersGuild.Core/CharacterGenerator.cs`): `Create(Random, CharacterNamePool, portraitCount, usedPortraits, usedNames)` returns a `CharacterIdentity(Name, PortraitId, Gender)`: the portrait is picked first, then the first name from the male or female list matching the portrait's gender (`CharacterNamePool.PortraitGenders`, a `PortraitGenderTable` loaded from `game/data/portrait_gender.json`; an unspecified portrait picks either list at random). `HireGenerator` calls it for every candidate; `MockData` calls it for the starting roster (seed 2813, MOCK) and passes the roster's portraits and names to the hire generator, so hires differ from the roster. Name lists are MOCK data in `game/data/mock_character_names.json`, loaded in `MockData` (`NamePool`, together with the portrait genders). Portrait count 54 is `MockData.PortraitCount`.
- Every scrolling area is a `StoneScroll` (`game/scripts/ui/StoneScroll.cs`, see [mobile.md](mobile.md) "Touch Scrolling"): drag anywhere on the content, momentum, a tap of 12 px or less still presses a button, a drag that starts on a button scrolls and cancels its press. The mouse filter of a child no longer decides whether a drag scrolls; non-interactive nodes are still Ignore or Pass, and Stop only on buttons and text boxes (audited by `tests/integration/touch_scroll.gd` TS-02). Not verified on a device.

### Stone Theme

Chosen (owner may change). `game/scripts/ui/StoneTheme.cs` builds one `Theme` resource in code from procedural parts only: `StyleBoxFlat` borders and shadows, and a generated noise texture (`FastNoiseLite`) used as a low-opacity grain overlay. No imported art, no Baldur's Gate assets, default Godot font (no font files or licences added).

- Panels and buttons: raised stone (dark outline, drop shadow). Pressed or toggled buttons: darker face, thick top-left edge, no shadow, content nudged down, so they look pressed in.
- Type variations: `HeadingLabel` (gold, dark outline, light lip: engraved), `StatusLabel`, `StatusWarnLabel`, `HintLabel`, `StatusBarPanel`, `TabBarPanel`, `TabButton`.
- Colours follow the approved mockups; they are look-and-feel choices.

### Time Controls

Chosen (owner may change; owner statement 2026-12-28 in [main-ui.md](../features/main-ui.md)). Code: `game/scripts/map/TimeControls.cs`, state in `src/AdventurersGuild.Core/TimeState.cs`.

- `TimeControls` is a plain `Control` (`%TimeControls`, no panel, no backing; changed 2026-12-29) added as a child of `MapArea`, anchored top right (8 px margin since 2027-01-01, was 6), 144 x 48 px. It must stay the last (top-most) child of `MapArea`: the map renderer adds its layers as children after it, so `MapView.KeepTimeControlsOnTop` moves it back to the end after every draw. `TimeGlyph` and its row use `SetAnchorsAndOffsetsPreset(FullRect)` (plain `SetAnchorsPreset` kept a 0 x 0 size and drew the glyph on the button's corner); see the owner report of 2027-01-01 in [main-ui.md](../features/main-ui.md). It stops mouse input, so a touch on it never reaches the map's pan, zoom or selection. `MapView` also ignores a finger that starts over such a child, so it cannot join a pinch.
- Three toggle `Button`s (`PauseButton`, `PlayButton`, `FastButton`) in one `ButtonGroup`, each a 48 x 48 px hit area with `StyleBoxEmpty` overrides in every state (nothing is drawn but the glyph). Glyphs are drawn in code by `TimeGlyph` (no font or image): gold with an underline bar when selected, pale stone otherwise, dark shadow, enlarged and brightened while a finger is down.
- `TimeState` (Core, xUnit tested) holds `Speed` (`TimeSpeed`: `Paused`, `Play`, `Double`; default `Paused`) and raises `SpeedChanged`. `TimeControls` redraws the pressed look from `SpeedChanged`, so it follows the speed however it is set (button or code). The game clock reads the same `TimeState` (see "Game Clock" below).
- It is a child of the map area, so it is visible on the Map tab only.

### Game Clock

Chosen values in [game-clock.md](../features/game-clock.md). Code: `src/AdventurersGuild.Core/GameDate.cs` and `GameClock.cs` (plain C#, xUnit tested, no Godot, no wall-clock access), `game/scripts/Main.cs`.

- `GameDate` is a `readonly record struct` holding whole days since 1 January 1312; `Day`, `Month`, `MonthName`, `Year` and `ToString()` ("20 January 1312", invariant culture). 365-day years, no leap years.
- `GameClock(TimeState)` holds the `Date`, a decimal day fraction and raises `DayAdvanced(GameDate)` once per whole day crossed, in order. `Tick(realSeconds)` clamps the delta to `MaxTickRealSeconds` (1.0) and multiplies by 0, 1 or 2.
- `Main` (the root of `main.tscn`, which only New Game loads) creates one `GameClock` sharing `%TimeControls`'s `TimeState`, calls `Tick(delta)` from `_Process` (on every tab) and rewrites `%DateLabel` on `DayAdvanced`. Test hooks on `Main`: `SetSpeed(int)`, `AdvanceClock(double)`, `DateText`.
- Status bar row: `DateLabel`, `GoldLabel`, `WagesLabel` ("(-380)" at the start: the live `GuildState.TotalMonthlyWages`), separator, `InfamyLabel`, `Pips` (ten, `GuildState.InfamyMax`, 4 px wide each, no gap), item gap 3 px. It fits 360 px wide with the longest date ("28 September 1312"); `tests/integration/game_clock.gd` GC-15 checks that no item leaves the bar, and `main_ui_layout.gd` MUI-17 checks the ten pips at 390, 360 and 1080 px wide.

### Title Screen

Chosen (owner may change). `res://scenes/title.tscn` is the project's main scene; `game/scripts/title/TitleScreen.cs` builds its contents in code with the stone theme: a plaque with a `HeadingLabel` reading "Underhanded Empire" at 46 px, `NewGameButton` and `ContinueButton` (56 px high), and the grain overlay. New Game calls `ChangeSceneToFile("res://scenes/new_game_settings.tscn")` (the settings screen, `NewGameScreen.cs`, built in code with the stone theme: a scrolling column of panels, Back and Start pinned below it; Start sets `MockData.PendingSettings` and changes to `res://scenes/main.tscn`, the map view; Back returns to the title). Continue Game is dimmed (alpha 0.45) but not disabled and only raises a `ContinuePressed` signal that nothing handles. The title is reached again only from the game-over popover (`DissolvedPopover`, added by `Main` when `GuildState.Dissolved` fires and no result card is showing; OK calls `ChangeSceneToFile(TitleScreen.Scene)`); New Game then loads `main.tscn` again, and `Main._Ready` runs `MissionPlay.Begin`, which rebuilds the MOCK guild, so every game starts fresh. `project.godot` `config/name` and the Android preset's `package/name` are "Underhanded Empire"; `package/unique_name` is unchanged.

### Autoloads / Singletons

TBD

## Display State

TBD

## UI and Navigation

Source: owner statements of 2026-12-26, recorded verbatim in [main-ui.md](../features/main-ui.md). Mockups: [../mockups/README.md](../mockups/README.md); all mockup values are placeholders.

Owner-stated:

- Android layout: map on top, action pane at the bottom, a thin status bar at the top showing budget and infamy.
- Style resembles Baldur's Gate 1 and 2 in look and feel (not an exact match): carved stone that is physically pressed in.
- Main screen shows the city map. Control is shown by saturating the area with the player colour. Zones controlled by other players are shown in their colours, but only with the last obtained information, which may diverge from reality.
- Selecting an area shows the bonus for controlling it and the available missions at the bottom. Selecting a mission opens a dialog listing available characters; ineligible characters are greyed out with the reason over the row.
- Further screens: a list of all characters; a list of available hires (changes every month, base 3 randomized candidates, possibly more from areas under the player's control); a list of holdings (buildings) with drill down into storehouses for inventory.

Mockup choices (chosen, owner may change): portrait orientation; status bar with budget and infamy; bottom tab bar Map / Guild / Hires / Holdings; legend strip; hatching for stale rival information; "no information" for unknown districts.

Owner-stated (2026-12-28, verbatim in [main-ui.md](../features/main-ui.md)), built, not tested on a device:

- Title screen reading "Underhanded Empire": New Game opens the New Game settings screen, whose Start goes to the map view; Continue Game does nothing for now (see "Title Screen").
- Time controls at the top right, floating over the map ("Put time controls at the top right - floating over the map"): play, pause, 2x. Wired to the game clock (see "Time Controls" and "Game Clock").
- Map pinch to zoom, tap and drag to pan, and a much larger MOCK city map (35 districts, Tor-Caelis) (see "City Map Screen").

Open: character detail view, what happens after a mission is sent, control saturation scale, how stale information is aged, fantasy city map art direction (see [../notes/open-questions.md](../notes/open-questions.md) item 1c).

## Assets and Art Pipeline

TBD
