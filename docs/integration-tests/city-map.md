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
