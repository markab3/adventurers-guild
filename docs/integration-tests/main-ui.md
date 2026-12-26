# Integration tests: Main UI

Feature spec: [`docs/features/main-ui.md`](../features/main-ui.md) (Draft). Requirements: none defined (`docs/spec/requirements.md` is empty), so expected results come from the owner statement only.

**Spec basis (the only defined behaviour):** "Main UI: overhead map view of the city on the left, a panel on the right for controls." Everything else (panel contents, orientation, small screens, map navigation) is listed under Open Questions in the feature file and is **not tested**.

**Tested:** commit `568fff1` of `hermes` (plus this PR's test script), 2026-12-25, host Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8.
**Result: passed (automated headless layout checks), nothing failed. No findings.**

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/main_ui_layout.gd"   # exit 0 = pass, 1 = fail
```

`godot --headless` uses the dummy renderer: it computes real Control layout but draws nothing. The script instantiates `res://scenes/main.tscn` in a `SubViewport` of an exact size (so the project's window stretch does not alter the size under test) and checks rectangles. It is not part of CI; run it by hand. (The `EditorSettings` error printed by `--import` is harmless, see `docs/testing.md`.)

## Cases

| ID | Purpose | Preconditions | Steps | Expected (from spec) | Observed | Status |
|---|---|---|---|---|---|---|
| MUI-01 | Main screen has a map area and a control panel | Project built and imported | Load main scene at 720x1280, 1080x1920, 1920x1080 | Nodes `Split/MapArea` and `Split/ControlPanel` exist | Both exist at every size | Passed |
| MUI-02 | Map is on the left, panel on the right | as above | Compare left x of map and panel | map.x < panel.x | 720x1280: 0 < 443; 1080x1920: 0 < 664; 1920x1080: 0 < 1181 | Passed |
| MUI-03 | Map and panel do not overlap | as above | Compare map right edge with panel left edge | map right edge <= panel left edge | Equal at all three sizes (443, 664, 1181) | Passed |
| MUI-04 | Both areas are fully on screen at supported sizes | as above | Check both rects lie inside the viewport | Inside viewport | Inside at 720x1280 (the project design size), 1080x1920 and 1920x1080 | Passed |
| MUI-05 | Game starts on the main UI | `game/project.godot` | Read `application/run/main_scene` | `res://scenes/main.tscn` | `res://scenes/main.tscn` | Passed |
| MUI-06 | Map shows the city, split into differently shaped sections | Main scene | Not testable yet: the scene's Market/Docks/Slums polygons are a spike placeholder and the spec defines no sections, control or shading rules (`city-map.md` is TBD) | n/a | n/a | Not executed: spec undefined (belongs to the city-map feature) |
| MUI-07 | Phone screen sizes smaller than the design size | Raw 360x640 viewport, no stretch | Same rect checks | **Spec undefined** (open question "Behaviour on small phone screens") | Informational only: map has a minimum width of 440, so the map starts at x=-77 and the panel (x=363, width 74) is mostly off-screen. Not judged, not a failure. With the project's `canvas_items` stretch a real 360x640 screen is scaled to the 720x1280 design size, which this host cannot confirm (no window/device) | Not executed as a pass/fail case: spec undefined; informational output recorded |
| MUI-08 | Orientation lock, portrait vs landscape | n/a | `project.godot` sets `window/handheld/orientation=1` (portrait), but the spec leaves orientation open | n/a | n/a | Not executed: spec undefined |
| MUI-09 | Map navigation (pan, zoom, select a section) and panel controls by touch | Phone | Touch input | Undefined in spec | n/a | Not executed: spec undefined, and touch needs a device (blocked by environment) |
| MUI-10 | Layout on a real phone / emulator, touch target size, rendering, performance | Android device or emulator | Run app | Layout as MUI-02..04 | n/a | Not executed, blocked by environment: no device or emulator, no Xvfb (see `docs/testing.md`, `docs/notes/tooling-gaps.md`). iOS: impossible on this host |

## Notes

- The panel currently holds only a spike label and button ("Hello, Guild!" / "Press"). Nothing about their behaviour is specified, so they are not tested.
- Only one tested layout assumption goes beyond the spec text: "left/right" is checked by x position at both portrait and landscape sizes (the spec does not fix the orientation).
- Existing unit tests (`dotnet test AdventurersGuildCore.sln`): 1 passed, 0 failed (the placeholder `Greeter` test). Not game rules.

## Findings

None.
