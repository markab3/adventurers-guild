# Integration tests: City Map

Feature spec: [`docs/features/city-map.md`](../features/city-map.md) (Draft). Requirements: none defined (`docs/spec/requirements.md` is empty), so expected results come from the owner statements only.

**Spec basis (the only defined behaviour):**
1. The city map is divided into many sections.
2. Sections follow the shapes of buildings and such, not a grid.
3. Each section is different (market, temple district, slum, docks; `section-types-and-yields.md`).
4. The guild has a level of control per section; at or above a threshold the section is guild territory, shaded with the guild's colour.

Not defined (open questions in the feature file, **not tested**): how control rises and falls, the threshold value, rivals/city watch, map representation (vector vs painted), city size and number of sections, map navigation. "Many" sections has no number, so only "more than one" is checked.

**Tested:** `hermes` at `c0d5141` plus this PR's script, 2026-12-25, Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8.
**Result: all executable cases passed; no findings.** Caveat: the sections tested are the spike's placeholder polygons in `game/scenes/main.tscn` (Market, Docks, Slums, plus a hard-coded shaded "GuildTerritory"). There is no city-map code or data model yet, so this verifies the placeholder scene against the owner statements, not a game system.

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/city_map_sections.gd"   # exit 0 = pass, 1 = fail
```

Headless uses the dummy renderer: geometry and node data are real, nothing is drawn. Not part of CI. The script was also run against a deliberately broken scene (Docks replaced by a rectangle overlapping Market, reverted afterwards): it failed CMP-03 and CMP-04 and exited 1, so the checks can fail.

## Cases

| ID | Purpose | Preconditions | Steps | Expected (from spec) | Observed | Status |
|---|---|---|---|---|---|---|
| CMP-01 | Map is divided into several sections | Project built and imported | Load main scene at 390x844; count `Polygon2D` children of the map area (`%MapArea`; was `Split/MapArea` at 720x1280 before the UI shell card) | More than one section (statement 1; "many" has no number) | 4 polygons: Market, Docks, Slums, GuildTerritory | Passed |
| CMP-02 | Owner-named section types are present | as above | Look up Market, Docks, Slums nodes | Market, docks, slums exist (statement 3) | All three exist as `Polygon2D` | Passed (temple district is named by the owner but has no section: see CMP-08) |
| CMP-03 | Sections follow shapes, not a grid | as above | For each polygon: >=3 vertices, non-zero area, not an axis-aligned rectangle | Irregular polygons (statement 2) | All 4 are 5-vertex irregular polygons, areas 36050 to 47400 | Passed |
| CMP-04 | Sections do not overlap | as above | `Geometry2D.intersect_polygons` for every pair | No overlap (derived from "divided into sections"; not stated outright) | 0 intersections in all 6 pairs | Passed |
| CMP-05 | Sections lie inside the map area | as above | Check every vertex is inside the MapArea rect (395x424 at 390x844, headless) | On the map (derived, not stated) | All vertices inside | Passed |
| CMP-06 | Sections are visually distinct | as above | Compare section colours | Each section is different (statement 3) | 4 distinct colours | Passed |
| CMP-07 | A section at or above the control threshold is shaded with the guild colour; below it, not | Control level and threshold exist | Raise control across the threshold, observe shading | Statement 4 | n/a | Not executed: spec undefined (no threshold, no control rules) and no control code. The scene's "GuildTerritory" polygon is a hard-coded placeholder, not a rule |
| CMP-08 | Temple district and other section types | n/a | n/a | Owner lists "a temple district, etc." | n/a | Not executed: no temple section in the scene; the full type list is an open question |
| CMP-09 | Sections follow building shapes, many sections, city scale | n/a | Look at the real map | Statements 1 and 2 on real art | n/a | Not executed: no real map data exists; needs a rendered view; representation is an open question |
| CMP-10 | Map rendering, shading look, pan/zoom/select a section by touch | Android device or emulator | Run app, touch | Undefined in spec (navigation open question) | n/a | Not executed, blocked by environment: no device, emulator or Xvfb (`docs/testing.md`). iOS: impossible on this host |

## Notes

- Existing unit tests (`dotnet test AdventurersGuildCore.sln`): 1 passed, 0 failed (the placeholder `Greeter` test). No city-map logic exists to unit test.
- CMP-04 and CMP-05 go slightly beyond the literal statements (a division implies no overlap; sections should be on the map). They are labelled derived; if the owner disagrees, drop them.

## Findings

None.

## Map screen pass (card 3 of 5, 2026-12-27, run by implementer)

The placeholder polygons above were replaced by the MOCK district data file (`game/data/maps/tor_caelis.json`, 11 districts, format in `docs/design/data-model.md`). `tests/integration/city_map_sections.gd` was rewritten to read that file: CMP-01..CMP-06 now check the 11 districts (CMP-02 also checks the temple district; CMP-03 adds "triangulates"; CMP-06 checks distinct ids and names, because fill colour now depends on owner state, not on the section). The table above records the earlier pass on the spike scene.

New script `tests/integration/map_select.gd` (real mouse-press events pushed into a SubViewport):

```bash
godot --headless --path game --script "$PWD/tests/integration/city_map_sections.gd"
godot --headless --path game --script "$PWD/tests/integration/map_select.gd"
```

| ID | Check | Result |
|---|---|---|
| MAP-01 | Nothing selected at start; pane shows the overview (390x844, 360x640) | Passed |
| MAP-02 | Tapping each district's label point selects that district and the pane shows its name (11 per size) | Passed |
| MAP-03 | A tap in the letterbox strip hits no district and keeps the selection | Passed |
| MAP-04 | The C# hit test agrees with Godot's `Geometry2D.is_point_in_polygon` on a 2548-point grid (concave shapes included) | Passed, 0 mismatches |
| MAP-05 | Legend strip directly under the map, full width, entries You / rivals / hatched | Passed |
| MAP-06 | Market Square pane: name, type tag, control bar value and threshold tick, 2 of 6 intel pips, bonus line, 6 missions, 2 locked (disabled, reason text shown) | Passed (MOCK values) |
| MAP-06 (2026-12-30) | Market pane lists only the missions its type allows: 10 rows (Pickpocket, Blackmail, Shakedown and the 7 anywhere missions), no Smuggle Contraband, 5 of them locked (Bribe Guards, Blackmail, Shakedown, Root Out Enemy Holding, Tail Agent) | Passed (`map_select.gd`, headless, not on a device) |
| MAP-06 (2026-12-30, control to establish) | The Market list now has 7 locked rows: Establish Safehouse reads "Need control of this district · 50 gold" because the player does not hold the Market |
| MAP-07 | Rival district (Docks) shows "last known Month 2" | Passed |
| MAP-08 | Unknown district shows "No information"; `Select(id)` rejects unknown ids | Passed |

Unit tests for the hit test (concave L and U shapes, border and vertex points, shared borders, JSON loading and validation, the fit maths, the MOCK file loads and every label lies in its own district) are in `tests/AdventurersGuild.Core.Tests/CityMapTests.cs`.

Not executed, blocked by environment: how the map and pane look (hatching, saturation, selection ring, legend wrap), touch on a device, anything iOS. Headless uses the dummy renderer, so draw calls run but nothing is rasterised.

## Larger map and gestures pass (2026-12-28, run by implementer)

The MOCK district file was regenerated by `docs/mockups/gen_city_map.py`: 28 districts on a 1000 x 1100 map (the 11 earlier ids kept). Scripts and unit tests re-run on this branch (Linux Mint, Godot 4.3.stable.mono, .NET SDK 8):

```bash
dotnet test AdventurersGuildCore.sln
godot --headless --path game --script "$PWD/tests/integration/city_map_sections.gd"
godot --headless --path game --script "$PWD/tests/integration/map_select.gd"
```

| ID | Check | Result |
|---|---|---|
| CMP-01..CMP-06 | Now run on 28 districts: valid, not grid, no overlap (all 378 pairs), inside the map, distinct ids and names | Passed |
| CMP-11 | At least 20 districts (owner, 2026-12-28) and the map is more than twice the view size in both directions | Passed (28; 1000x1100 vs view 390x383) |
| MAP-02, MAP-04 | Tap on every label point (28 per size, after `ShowAll()`); C# hit test agrees with `Geometry2D` on 3835 grid points | Passed, 0 mismatches |
| MAP-09 | Map opens at zoom 1, centred on the headquarters district; city larger than the view | Passed |
| MAP-10 | Mouse drag pans the map by the drag distance and selects nothing | Passed |
| MAP-11 | A 3 pixel wobble between press and release still selects | Passed |
| MAP-12 | A drag that starts on a district keeps the earlier selection | Passed |
| MAP-13 | Pan clamp: dragging far in each direction leaves the map corner at the view corner | Passed |
| MAP-14 | Wheel zooms about the cursor (map point under the cursor unchanged), clamped at max 2.5 and at min (whole city fits, centred) | Passed |
| MAP-15 | Two pushed screen-touch fingers moving apart 2x: zoom 2.0, map point under the pinch centre unchanged, selection unchanged, also with a mouse press and release emulated from finger 0 | Passed |

Unit tests (`dotnet test`, 78 passed): `MapCameraTests` (round trip, zoom about a point, clamps, pinch, view resize, hit test after zoom and pan), `TapDetectorTests`, `LabelPlacementTests`, `CityMapDataTests` (at least 20 districts, unique ids and names, simple polygons with one orientation, no district is an axis-aligned rectangle, every interior edge shared by exactly two districts so no gaps, total area equals the map area and every sample point lies in exactly one district so no overlaps).

Not executed, blocked by environment: real touch (pinch and drag with fingers) on a phone, the touch-to-mouse emulation interplay on a device, how the map looks and whether labels are readable and not cluttered when rendered (headless uses the dummy renderer), performance on a device. iOS: impossible on this host.

## Update (2026-12-29, random New Game card)

`map_select.gd` MAP-06 to MAP-08 changed: ownership, control and intel come from the generated world (MOCK seed 1) and a district without intel is unknown ("Unknown: need intel"), so the old expectations (Market Square control 18, Docks held by Crimson Hand "last known Month 2") no longer apply. See [new-game.md](new-game.md) for the new checks.

## Tor-Caelis 35-district map (2026-12-29, run by the implementer of card "New city map data")

`game/data/maps/tor_caelis.json` replaced the 28-district mock (1400 x 1000 map, 35 districts, sea, river, walls, gates; see `docs/design/data-model.md`). Commands run on the card branch (Linux Mint, Godot 4.3.stable.mono, .NET SDK 8):

```bash
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m     # 400 tests, 0 failed
python3 docs/mockups/gen_city_map.py --check                                   # up to date, deterministic
dotnet build game && godot --headless --path game --import
for t in tests/integration/*.gd; do godot --headless --path game --script "$PWD/$t"; done
```

All integration scripts were re-run after the data change. Changes to the scripts: district ids moved to the new map (`market_square` to `market`, `noble_quarter` to `pearl`, `smithy_close` to `smiths`, `temple_district` to `temple`, `graveyard` and `gardens` to `commons`, `warehouse_row` to `warehouse`, `customs_quay` to `docks`), "Old City" to "Tor-Caelis", the MOCK world seed 1 to 119 (so the legacy start is still Slums with Crimson Hand in Smiths), the New Game UI seeds 1 and 4 to 119 and 62, MAP-09 (the Slums lie near the south edge of the taller map, so the pan limit stops the centring: "label in view" is accepted) and MAP-10 (drag down-left instead of up-left for the same reason). Nothing was removed. Not run: a device or emulator (blocked by environment); the new map was not looked at on a phone.

## Coastal city map and district flavor text (2026-12-29, card "Coastal city map rendering and district flavor text", run by the implementer)

New script `tests/integration/coastal_map.gd` (real mouse events pushed into a SubViewport; expected districts computed with `Geometry2D` from the data file, probes nudged off the shared borders):

```bash
dotnet build game && godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/coastal_map.gd"   # exit 0 = pass
```

| ID | Purpose | Observed | Status |
|---|---|---|---|
| CST-01 | `CoastalMapRenderer` is the default and builds for the Tor-Caelis map; its five layers (sea, land, districts, decoration, labels) exist and are `Node2D`, so none can take input | 35 districts, 5 layers, geometry built once | Passed |
| CST-02 | A tap on each district's label point selects it | 35 of 35 selected, 0 wrong | Passed |
| CST-03 | Taps on open sea select nothing and leave an existing selection alone (the south-east sea point (1380, 950) was replaced by a south-west one, (80, 1100), 2026-12-30: there is no sea in the south-east now) | 5 sea taps, 0 selected; selection kept | Passed |
| CST-04 | The river never intercepts a tap: along the river centre line a tap gives the polygon answer; the mouth in the sea selects nothing | 39 taps, 0 differ (2 on open water: selection unchanged); mouth tap selected nothing | Passed |
| CST-05 | Walls and gates never intercept a tap | 11 taps on the three gates and wall points, 0 differ from the polygon answer | Passed |
| CST-06 | Flavor text: every district selected; those with flavor show exactly its text in a wrapped `FlavorLabel` right under the name and type tag, inside the scrolling pane; the four without show no such node | 31 with text, 4 without, 0 problems, pane is in a `ScrollContainer` | Passed |
| CST-06b | The owner's three flavor texts of 2026-12-31 (Docks, Artisans District, Smiths), written out literally in the script, shown exactly when each district is selected | 3 of 3 exact | Passed |
| CST-07 | Flavor is shown for an Unknown district (chosen, owner may change); a long text (Oerwall) wraps inside the pane width | Northreach (Unknown) shows its text, control line "Unknown: need intel"; Oerwall label 342 px in a 354 px pane, 203 px tall | Passed |
| CST-08 | Labels at minimum and maximum zoom (four focus points) do not crash | zoom 0.279 and 2.5, no crash | Passed |
| CST-09 | Pan does not redraw the static layers; selecting redraws only the district layer | 10 drags: sea, land and decoration redraws 0 (builds 1/1/1), district layer 0, labels redrawn every step; a selection adds 1 district redraw only | Passed |
| CST-10 | Flat renderer kept: `UseFlatRenderer(true)` swaps it (coastal layers removed), tap still selects, switching back rebuilds the layers; the DEBUG panel has the toggle | as stated | Passed |
| CST-11 | New Game with seeds 3, 7, 62, 119, 4242 (DEBUG new game, same path as New Game): coastal renderer, zoom 1, headquarters label in view | 5 of 5 (headquarters Academy, Market, Docks, Slums, Docks) | Passed |
| CST-12 | (2026-12-30) Taps on the open ground outside the wall (north, east, south-east, south margin) select nothing and leave the selection alone; the open ground is drawn in the cached back layer | 6 taps, 0 changed the selection; 9 field plots, 405 grass tufts | Passed |

All other integration scripts were re-run after the change (all 20 scripts pass) and `dotnet test AdventurersGuildCore.sln` passes (400 tests); no existing test was changed.

**Measured in the headless run (dummy renderer; CPU time of the draw code, NOT a device frame time):** building the static layers, per build: sea about 1.6 ms, land with the building texture about 3.1 ms, decoration about 1.0 ms, one-off geometry and building generation about 15 ms. Per change: district layer about 1.6 ms per redraw (only when the display data, selection or zoom step changes), labels about 0.5 ms per pass (every pan or zoom step), the `MapView` draw call itself 16 us (it only positions the cached layers). Numbers vary run to run. Phone performance was **not measured**.

**Run on the dev host with a real display (not part of CI, one-off look check):** the main scene was started with the Compatibility renderer on the host GPU (Mesa OpenGL 4.5, AMD) at 390 x 844 and the viewport saved to PNG; the sea, soft shoreline, wavy river with the bridge, cliff strokes, lighthouse, walls, towers, gates, building texture, owner colours, selection ring and the flavor text in the action pane were seen. These screenshots are not committed. Not tested on a phone or emulator.

Not executed, blocked by environment: touch on a device, frame rate on a phone, how readable the labels are on a real screen, the iOS build.

Findings: none that block. Notes for the owner: at the lowest zoom on a phone width no label fits its district, so none is shown (the existing label rule); "tap the river selects nothing" is implemented as "the river never intercepts a tap": the river lies on district borders, so a tap on it selects the district under that point, and only where the river runs over open water (its mouth) does a tap select nothing.

## Map fix: land to the south-east, full wall, land margin (2026-12-30, run by the implementer of the card)

Owner statement (verbatim in [../features/city-map.md](../features/city-map.md)): "There is not water to the southeast on the map. Slums, Stretch, and Commons have wall bordering them on that side and there is land on the other side. Also the wall should not extend to the edge of the map. Include some land between the edge and the wall". The map is now 1490 x 1180 (land margin 90, at least 80).

```bash
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m     # 541 tests, 0 failed
python3 docs/mockups/gen_city_map.py --check                                   # up to date
dotnet run --project tools/CityFile -- validate game/data/maps/tor_caelis.json # OK: 35 districts, 7 warnings (no flavor text), no gap warning
dotnet build game && godot --headless --path game --import
for t in tests/integration/*.gd; do godot --headless --path game --script "$PWD/$t"; done   # all 23 scripts: PASS
```

- **Unit tests (`CityWallTests`)**: no sea point in the south-east region and the sea only on the west and south-west; every wall point at least 80 from the north, east and south edges (and every district vertex too); Slums, The Stretch and Commons each have an edge lying on the wall on their east or south-east side; the wall is one polyline from the coast in the north to the coast in the south passing the north, east, south-east and south sides; the three gates are on the wall, on their own district's border; no district vertex or edge midpoint is outside the wall; taps on the margin, the south-east land and the corners select nothing, and a dense sample of the map selects a district exactly when the point is inside the wall.
- **Existing tests changed on purpose** (the world changed, per the owner statement): `CityMapDataTests` shared borders accept the wall as an outer border, and "districts + sea cover the map" became "districts tile the walled land, nothing is in two places, no district outside the wall"; `CityMapLayoutTests.Washer...` reads the river's first point on the map edge and its second at the wall; the south-east tap comment. No test was removed.
- **Integration**: CST-03 test point (1380, 950) was the old south-east sea and is now the south-west sea point (80, 1100); new CST-12 (taps on the open ground select nothing; the open ground is drawn in the cached back layer: 9 field plots, 405 grass tufts). CST-09 still shows the static layers drawn once during pan.
- **Look check on the dev host (real display, not CI):** the main scene rendered with the Compatibility renderer into a SubViewport and saved to PNG, plus the SVG from `city_preview.py`; see the card's attached description. Not tested on a device.
