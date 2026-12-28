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
│       ├── StatusBar                 # thin: gold, wages due, infamy pips, month
│       ├── Content                   # exactly one screen visible at a time
│       │   ├── MapScreen             # map area on top, action pane below
│       │   ├── GuildScreen           # placeholder
│       │   ├── HiresScreen           # placeholder
│       │   └── HoldingsScreen        # placeholder
│       └── TabBar                    # four toggle buttons in one ButtonGroup: Map, Guild, Hires, Holdings
└── StoneGrain (TextureRect)          # generated noise overlay, ignores input
```

- Selecting a tab shows its screen and hides the others (`Main.ShowScreen`). Screens other than Map are placeholders.
- Status bar values come from `game/scripts/mock/MockData.cs`, the only place for MOCK values. All values are placeholders from the mockups, not game rules.
- Touch targets: tab buttons are at least 44 px high (`StoneTheme.MinTouchHeight`). Safe-area maths is plain logic in `src/AdventurersGuild.Core/SafeArea.cs` (unit tested); `Main.cs` feeds it the OS values on Android and iOS only.
- The map area still holds the spike's placeholder polygons (Market, Docks, Slums, guild territory), rescaled to fit; real map art is a later card.

### Stone Theme

Chosen (owner may change). `game/scripts/ui/StoneTheme.cs` builds one `Theme` resource in code from procedural parts only: `StyleBoxFlat` borders and shadows, and a generated noise texture (`FastNoiseLite`) used as a low-opacity grain overlay. No imported art, no Baldur's Gate assets, default Godot font (no font files or licences added).

- Panels and buttons: raised stone (dark outline, drop shadow). Pressed or toggled buttons: darker face, thick top-left edge, no shadow, content nudged down, so they look pressed in.
- Type variations: `HeadingLabel` (gold, dark outline, light lip: engraved), `StatusLabel`, `StatusWarnLabel`, `HintLabel`, `StatusBarPanel`, `TabBarPanel`, `TabButton`.
- Colours follow the approved mockups; they are look-and-feel choices.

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

Open: character detail view, what happens after a mission is sent, control saturation scale, how stale information is aged, fantasy city map art direction (see [../notes/open-questions.md](../notes/open-questions.md) item 1c).

## Assets and Art Pipeline

TBD
