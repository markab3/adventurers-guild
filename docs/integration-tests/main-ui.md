# Integration tests: Main UI

Feature spec: [`docs/features/main-ui.md`](../features/main-ui.md) (Draft). Requirements: none defined (`docs/spec/requirements.md` has no UI REQ entries), so expected results come from the owner statements of 2026-12-26 and the mockup choices marked "chosen, owner may change".

**Spec basis:** map on top, action pane at the bottom, thin status bar at the top (owner, 2026-12-26); four tabs Map / Guild / Hires / Holdings, portrait (mockup choices, owner approved the mockups). The old statement "map on the left, panel on the right" is **superseded**: the owner changed the layout, so the old left/right test (MUI-02..04 of the 2026-12-25 pass) is obsolete and was replaced, not adapted. All values shown (gold, wages, infamy, month) are MOCK placeholders.

**Tested:** the UI shell card branch `aguishell` (based on `hermes` 9af8543), 2026-12-27, host Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8. Run by the implementer.
**Result: passed (automated headless layout checks), nothing failed.**

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/main_ui_layout.gd"   # exit 0 = pass, 1 = fail
```

`godot --headless` uses the dummy renderer: it computes real Control layout but draws nothing. **Its text metrics are inflated** (a 13 px label measures about 39 px high), so the status bar measures 43 px instead of its real thin height; the thin-bar check therefore allows up to 50 px. Real device heights are unverified. The script instantiates `res://scenes/main.tscn` in a `SubViewport` of an exact size (so the project's window stretch does not alter the size under test) and checks rectangles. It is not part of CI; run it by hand. (The `EditorSettings` error printed by `--import` is harmless, see `docs/testing.md`.)

## Cases

| ID | Purpose | Steps | Expected | Observed | Status |
|---|---|---|---|---|---|
| MUI-01 | Status bar, content area and tab bar exist | Load main scene at 390x844, 360x640, 1080x2340 | Nodes `%StatusBar`, `%Content`, `%TabBar` exist | All exist at every size | Passed |
| MUI-02 | Status bar on top, tab bar at the bottom, content between | Compare y of the three | status.y < content.y < tabs.y | 390x844: 0 < 43 < 770 (other sizes also ordered) | Passed |
| MUI-03 | No overlap | Compare edges | Each ends at or before the next starts | Equal edges at all sizes | Passed |
| MUI-04 | Everything inside the viewport | Check rects | Inside viewport | Inside at all three sizes | Passed |
| MUI-05 | Status bar is thin and full width | Height <= 50 (headless metrics, see above), width = viewport | Thin, full width | 43 px high, full width | Passed |
| MUI-06 | Four tab buttons, each at least 44 px high, side by side | Check button sizes and x order | 4 buttons, height >= 44 | 4 buttons, 64 px high (headless metrics) | Passed |
| MUI-07 | Selecting a tab shows exactly that screen | Set each tab pressed, read screen visibility | One screen visible, the selected one | Map, Guild, Hires, Holdings each show alone | Passed |
| MUI-08 | Game starts on the main UI | Read `application/run/main_scene` | `res://scenes/main.tscn` | as expected | Passed |
| MUI-09 | Project display settings | Read project settings | Portrait, 390x844, `canvas_items`, `expand`, `gl_compatibility` | as expected | Passed |
| MUI-10 | Status bar shows the MOCK values | Read the labels | Text from `MockData` (1,240 gold, 380 due, month 4, 6 pips) | `GOLD 1,240`, `(-380 due)`, `MONTH 4`, 6 pips | Passed |
| MUI-11 | Pressed look, stone appearance, engraved headings | Look at the screen | Looks like pressed-in carved stone | Not executed: needs rendering (dummy renderer headless, no Xvfb, no device) | Not executed, blocked by environment |
| MUI-12 | Safe area on a notched phone | Run on a device with a cutout | UI clear of the cutout | Margin maths covered by unit tests (`SafeAreaTests`, `dotnet test`); on-device behaviour not executed | Not executed, blocked by environment (maths unit tested only) |
| MUI-13 | Touch input, real text heights, performance on a phone or emulator | Run app | Layout as MUI-02..07 | Not executed: no device or emulator. iOS: impossible on this host | Not executed, blocked by environment |
| MUI-14 | Map selection and gestures | Tap a district, drag, wheel, pinch (see `city-map.md` MAP-01..MAP-15) | The action pane fills on a tap; a drag or pinch never selects | Pane fills for the tapped district; drag, wheel and pinch behave as specified | Passed in headless Godot with pushed input events (2026-12-28). Real fingers on a device: not executed, blocked by environment |
| MUI-15 | Guild, Hires and Holdings screens (card 5) | `godot --headless --path game --script tests/integration/lists_screens.gd` (cases LS-01..LS-08) | Guild list of 6 rows with six stats and chips and no buttons; Hires 3 city + 1 slums with Hire; Hire moves a character to the Guild list; Holdings drill down and Back | All checks PASS (MOCK values). Look and touch scrolling not executed | Passed (headless only); rendering and touch blocked by environment |

## Notes

- Debug APK export (`godot --headless --export-debug Android`) completed and the APK verifies with `apksigner`; it was never installed or run on a device.
- The map area now draws the MOCK district file through `MapView` (see `city-map.md`, section "Map screen pass"); real map art is a later card.

## Findings

None.
