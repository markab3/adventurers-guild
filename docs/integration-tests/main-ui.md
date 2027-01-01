# Integration tests: Main UI

Feature spec: [`docs/features/main-ui.md`](../features/main-ui.md) (Draft). Requirements: none defined (`docs/spec/requirements.md` has no UI REQ entries), so expected results come from the owner statements of 2026-12-26 and the mockup choices marked "chosen, owner may change".

**Spec basis:** map on top, action pane at the bottom, thin status bar at the top (owner, 2026-12-26); four tabs Map / Guild / Hires / Holdings (a fifth, Events, since 2026-12-30), portrait (mockup choices, owner approved the mockups). The old statement "map on the left, panel on the right" is **superseded**: the owner changed the layout, so the old left/right test (MUI-02..04 of the 2026-12-25 pass) is obsolete and was replaced, not adapted. All values shown (gold, wages, infamy, month) are MOCK placeholders.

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
| MUI-06 | Five tab buttons (Events added 2026-12-30; four before), each at least 44 px high, side by side | Check button sizes and x order | 5 buttons, height >= 44 | 5 buttons, 64 px high (headless metrics) | Passed |
| MUI-07 | Selecting a tab shows exactly that screen | Set each tab pressed, read screen visibility | One screen visible, the selected one | Map, Guild, Hires, Holdings, Events each show alone | Passed |
| MUI-18 | The five tab labels fit at 360, 390 and 1080 px wide (2026-12-30) | `main_ui_layout.gd`: each button at least as wide as its label's text, inside the tab bar, row minimum width within the viewport | No label clipped, no overflow | 360 px: buttons 59, 59, 59, 84, 67 px for texts of 34, 41, 41, 68, 51 px; the row needs 331 px | Passed |
| MUI-08 | Game starts on the main UI | Read `application/run/main_scene` | `res://scenes/main.tscn` | as expected | Passed |
| MUI-09 | Project display settings | Read project settings | Portrait, 390x844, `canvas_items`, `expand`, `gl_compatibility` | as expected | Passed |
| MUI-10 | Status bar shows the MOCK values and the date | Read the labels (updated 2026-12-28 by the game clock card) | Gold and wages from the Core guild state (`MockData.Guild`, 1,240 gold, 380 wages at the start; since 2026-12-29), infamy cap 10 from the guild state (10 pips); the date `1 January 1312` replaces the old MONTH item (no `%MonthLabel`) | `GOLD 1,240`, `(-380)`, `1 January 1312`, 10 pips | Passed |
| MUI-16 | Infamy pips come from the guild state; none lit at a New Game (2026-12-30) | `main_ui_layout.gd` | `GuildState.Infamy` is 0 at the start (owner: "Infamy starts at 0 for a new game."): 10 pips drawn (cap 10, owner), 0 lit | 10 pips, 0 lit | Passed (headless, not on a device) |
| MUI-17 | Ten infamy pips fit the thin status bar at 390 and 360 px wide (2026-12-30) | `main_ui_layout.gd` | 10 pips, 4 px wide, no gap; no status bar item leaves the bar or overlaps, the row needs 307 px (336 px with the longest date, GC-15) | Fits at 390x844, 360x640 and 1080x2340 | Passed (headless, not on a device) |
| MUI-11 | Pressed look, stone appearance, engraved headings | Look at the screen | Looks like pressed-in carved stone | Not executed: needs rendering (dummy renderer headless, no Xvfb, no device) | Not executed, blocked by environment |
| MUI-12 | Safe area on a notched phone | Run on a device with a cutout | UI clear of the cutout | Margin maths covered by unit tests (`SafeAreaTests`, `dotnet test`); on-device behaviour not executed | Not executed, blocked by environment (maths unit tested only) |
| MUI-13 | Touch input, real text heights, performance on a phone or emulator | Run app | Layout as MUI-02..07 | Not executed: no device or emulator. iOS: impossible on this host | Not executed, blocked by environment |
| MUI-14 | Map selection and gestures | Tap a district, drag, wheel, pinch (see `city-map.md` MAP-01..MAP-15) | The action pane fills on a tap; a drag or pinch never selects | Pane fills for the tapped district; drag, wheel and pinch behave as specified | Passed in headless Godot with pushed input events (2026-12-28). Real fingers on a device: not executed, blocked by environment |
| MUI-15 | Guild, Hires and Holdings screens (card 5) | `godot --headless --path game --script tests/integration/lists_screens.gd` (cases LS-01..LS-08) | Guild list of 6 rows with six stats and chips and no buttons; Hires 3 city + 1 slums with Hire; Hire moves a character to the Guild list; Holdings drill down and Back | All checks PASS (MOCK values). Look and touch scrolling not executed | Passed (headless only); rendering and touch blocked by environment |

## Pass: time controls and title screen (2026-12-28, run by implementer, branch `aguiv2title` on `hermes` 9766af9)

Spec basis: owner statements of 2026-12-28 in `main-ui.md` (time controls top right, floating over the map; title screen with New Game and Continue Game). Sizes, defaults and glyphs are chosen, owner may change. Script: `tests/integration/title_time_controls.gd`.

```bash
dotnet build game
godot --headless --path game --script "$PWD/tests/integration/title_time_controls.gd"   # exit 0 = pass
dotnet test AdventurersGuildCore.sln   # TimeStateTests (Core)
```

Result: **passed** (headless, real mouse and screen-touch events pushed into a SubViewport at 390x844 and 360x640; dummy renderer, so nothing is drawn). Mutation check: with the `MapView` guard against fingers on child controls removed, TC-07 and TC-08 failed, as intended.

| ID | Purpose | Expected | Observed | Status |
|---|---|---|---|---|
| TTL-01..03 | Project settings | Main scene is `title.tscn`; display name and Android label "Underhanded Empire"; package id `com.markab3.adventurersguild` unchanged | as expected | Passed |
| TTL-04..06 | Title layout | Text "Underhanded Empire" at 46 px, New Game and Continue Game at least 44 px high, all inside the viewport | label 260x156, buttons 76 px high (headless metrics inflated) | Passed |
| TTL-07, 08 | Continue Game | Looks disabled (dimmed), pressable, does nothing | alpha 0.45, signal seen, title unchanged | Passed |
| TTL-09, 10 | New Game | Scene changes to `main.tscn`, Map tab and map screen showing, title gone | as expected (no way back at the time; since 2026-12-29 the game-over popover returns to the title, see [victory-and-rivals.md](victory-and-rivals.md)) | Passed |
| TC-01, 02 | Placement | Inside the map area at its top right, not in the status bar; status bar has no buttons | 154x56 at the top right of the map | Passed |
| TC-03, 03b | Size | Three buttons, each at least 44 x 44; backing stops mouse input | 44x48 each; backing covers 5.8% of the map area at 390x844, 8.6% at 360x640 | Passed |
| TC-04, 05 | Behaviour | Default Pause; clicking switches, one pressed at a time, pressing the selected one changes nothing; `TimeSpeed` follows (Paused 0, Play 1, Double 2) | as expected | Passed |
| TC-06 | No effect underneath | A click and a drag on a button over a district (`museum_quarter`) selects nothing and leaves zoom and pan unchanged | as expected | Passed |
| TC-07 | No pinch from a button | A finger on a button plus a finger on the map does not zoom | zoom unchanged | Passed |
| TC-08 | Map still works | Tapping a district away from the controls selects it | `old_wall_gate` selected | Passed |
| TC-09 | Map screen only | Visible on Map, hidden on Guild and Holdings | as expected | Passed |
| TC-10 | Look, glyphs, readability over district colours, real touch on a phone, pressed-in look | Looks right and works with real fingers | Not executed: dummy renderer headless, no device, emulator or Xvfb | Not executed, blocked by environment |

Changes to existing scripts: `main_ui_layout.gd` MUI-08 now expects the title as the project main scene (owner change: the game launches on the title); `map_select.gd` MAP-02 skips district label points that lie under the time controls (3 skips across the two sizes, printed as `SKIP`), because those points are no longer tappable by design. Their hit test is still covered by MAP-04.

## Pass: game clock and date display (2026-12-28, run by implementer, branch `agclock` on `hermes` 8aa116e)

Spec basis: owner statement of 2026-12-28 in `main-ui.md` and `game-clock.md` (date top left "20 January 1312", start year 1312, 1 day = 1 real second at 1x, wire the speed buttons). 2x doubling, the 1 January start, the calendar, the 1 s clamp and the speed default are chosen, owner may change. Script: `tests/integration/game_clock.gd`. It runs the real `main.tscn` in a SubViewport and advances the clock with `Main.AdvanceClock` (the call `_Process` makes), one real second per call, so it does not wait in real time.

```bash
dotnet build game
godot --headless --path game --script "$PWD/tests/integration/game_clock.gd"   # exit 0 = pass
dotnet test AdventurersGuildCore.sln   # GameDateTests, GameClockTests (Core)
```

Result: **passed** (16 PASS lines, 0 FAIL; dummy renderer, nothing drawn).

| ID | Purpose | Expected | Observed | Status |
|---|---|---|---|---|
| GC-01..03 | Start | New game shows `1 January 1312`, Paused with Pause pressed; real frames at Paused do not move the date | as expected | Passed |
| GC-04 | 1x | 10 s -> 10 days later (`11 January 1312`) | as expected | Passed |
| GC-05 | 2x | 10 s -> 20 days later (`31 January 1312`) | as expected | Passed |
| GC-06 | Pause | 10 s -> unchanged | as expected | Passed |
| GC-07 | Fraction, month end | 0.5 s changes nothing, the second half moves `31 January` to `1 February 1312` | as expected | Passed |
| GC-08 | Clamp | one 100 s delta counts as 1 s (one day at 1x) | as expected | Passed |
| GC-09, 10 | Speed set from code | The pressed button follows (2x then Pause) | as expected | Passed |
| GC-11 | Real clicks | Play, 2x, Pause clicks change the speed at once; +1 day, +2 days, frozen | as expected | Passed |
| GC-12 | Other screens | The date keeps advancing on the Guild tab | as expected | Passed |
| GC-13 | Year rollover | 360 more days at 2x ends on `3 February 1313` (no leap years) | as expected | Passed |
| GC-14 | Placement | Date is the left-most status bar item; gold and 10 infamy pips kept | date at x 8 | Passed |
| GC-15 | Fit | With the longest date (`28 September 1312`) every status bar item stays inside the bar and the row's minimum width is within the viewport, at 390x844 and 360x640 | row needs 337 px; before compacting it needed 359 px plus margins and overflowed 360 px | Passed |

Changes to existing scripts: `main_ui_layout.gd` MUI-10 now expects the date instead of `MONTH 4` and no `%MonthLabel`; one comment in `title_time_controls.gd` updated. All 11 `tests/integration/*.gd` scripts exit 0 with no FAIL line. Not executed: real frames over real time on a device, touch on a phone, how the text looks (dummy renderer; headless text metrics are inflated in height only, widths come from the real default font). Not tested on a device.

## Notes

- Debug APK export (`godot --headless --export-debug Android`) completed and the APK verifies with `apksigner`; it was never installed or run on a device.
- The map area now draws the MOCK district file through `MapView` (see `city-map.md`, section "Map screen pass"); real map art is a later card.

## Pass: borderless time controls and Guild layout (2026-12-29, run by implementer, branch `agfixlayout1` on `hermes` 0caf737)

Spec basis: owner statements of 2026-12-29 in `main-ui.md` (no boxes behind the time control glyphs; level-up arrow under the portrait; clipping seen on a phone). Details chosen, owner may change. Scripts: `tests/integration/title_time_controls.gd` (TC-03b rewritten, TC-10 and TC-11 new) and the new `tests/integration/guild_layout.gd` (GL-00..GL-08, run at 360x740 and 390x844).

```bash
dotnet build game
godot --headless --path game --script "$PWD/tests/integration/guild_layout.gd"
godot --headless --path game --script "$PWD/tests/integration/title_time_controls.gd"
```

Result: **passed** (headless, dummy renderer: geometry is real, nothing is drawn, text metrics inflated). Mutation check: with the old `GuildScreen`, `ListScreen` and `ListWidgets` restored, `guild_layout.gd` reported 15 FAIL lines. All 14 `tests/integration/*.gd` scripts exit 0; `dotnet test` 238 passed.

| ID | Purpose | Expected | Observed | Status |
|---|---|---|---|---|
| GL-00 | Rows with and without a pending level-up exist | Both kinds present (MOCK: Mira and Pim have one) | 2 with, 4 without | Passed |
| GL-01 | Same text column width in every row | Identical width with and without the arrow | 242 px at 360, 272 px at 390, all rows | Passed |
| GL-02 | Arrow under the portrait | Same parent column, directly below, same x and width as the portrait, at least 44 px high | 56 x 48 under the 56 x 56 portrait | Passed |
| GL-03 | No label wider than its container | Labels inside the card; non-wrapping, non-clipping labels not wider than their box; header inside the viewport and not overlapping the title | none outside; header on 1 line headless | Passed |
| GL-04 | Wage complete | Every wage ends with "g/mo" and is fully shown | 60g/mo, 75g/mo, 70g/mo, 80g/mo, 55g/mo, 40g/mo | Passed |
| GL-05 | Stat boxes fit | Six cells, at least 4 px between grid and card edge on both sides, inside the viewport with margin | as expected at both sizes | Passed |
| GL-06 | DEBUG buttons (debug builds) | Stacked, inside the card, text not cut | as expected | Passed |
| GL-07 | Bottom row reachable | After scrolling to the end the last row ends above a 64 px bottom pad | 588 vs 658 at 360x740; 692 vs 762 at 390x844 | Passed |
| GL-08 | No overflow to the right | List no wider than the scroll area, inside the viewport | 336 of 344 px at 360 | Passed |
| TC-03b | Hit area | Mouse stop, 144 x 48, under 10% of the map | as expected | Passed |
| TC-10 | No visible box | No `PanelContainer` on or under the time controls; every button stylebox (normal, hover, pressed, hover_pressed, disabled, focus) is `StyleBoxEmpty` | all empty | Passed |
| TC-11 | Alignment | Three hit areas of at least 44 px, same y and height, evenly spaced, last one 6 px from the map's right edge, top 6 px from the map's top | as expected at 390x844 and 360x640 | Passed |
| GL-09 / TC-12 | Look on a phone: glyph legibility over district colours, header wrap, wage and stat fit with the real font, touch | Looks as specified | Not executed: no device, emulator or renderer | Not executed, blocked by environment |

## Pass: time buttons cut off (2027-01-01, run by implementer, branch `agtimeclip` on `hermes` 862e3b3)

Owner report 2027-01-01 (verbatim in [`../features/main-ui.md`](../features/main-ui.md)): "Time buttons are cut off at the top. See screenshot". Script `tests/integration/time_controls_clip.gd` (new), run with `godot --headless --path game --script "$PWD/tests/integration/time_controls_clip.gd"`. Headless draws nothing, so the script asserts real layout, real child order (paint order) and glyph rectangles bounded from the drawing code. Evidence of the cause came from a non-headless render of `main.tscn` in a SubViewport on the host display (Godot 4.3, Mesa/OpenGL): before the fix the three glyph controls measured 0 x 0 and the map layers were after `TimeControls`; after it the glyphs are whole and 8 px from the top (image look by the implementer only).

| ID | Purpose | Expected | Observed | Status |
|---|---|---|---|---|
| TCC-01 | Glyph ink bound and hit areas inside the map area's visible rect (clipped by every clipping ancestor and the viewport), at 360 x 740, 390 x 844, 412 x 915 and with a simulated 48 px top inset at 390 x 844 and 360 x 740 | inside, margin top and right at least 8 px | margin 8.0 top and 8.0 right in all five | Passed |
| TCC-02 | Touch areas | three 48 x 48, control 144 x 48, stops input | as stated | Passed |
| TCC-03 | Paint order | `TimeControls` is the last of the 8 children of `MapArea` | index 7 of 8 | Passed |
| TCC-04 | Status bar, map, notch | map directly under the status bar; status bar at the inset; controls 8 px under the status bar | status bar y 0 / 48, map y 43 / 91 | Passed |
| TCC-05 | Renderer swap | still last after the flat renderer and back to the coastal one | true, true | Passed |
| TCC-06 | Glyph control fills its button | glyph rect equals button rect | equal | Passed |

Regression proof: with the `MapView` change reverted TCC-03 and TCC-05 fail (8 failures); with the `TimeControls` change reverted TCC-01 and TCC-06 fail (10 failures); both restored, 0 failures. Changed existing check: `title_time_controls.gd` TC-11 now expects the 8 px inset (was 6), a deliberate spec change. Re-run unchanged and passing: `title_time_controls.gd`, `map_select.gd`, `coastal_map.gd`, `main_ui_layout.gd`, `game_clock.gd`, `touch_scroll.gd`, `guild_layout.gd`, `victory_and_targets.gd`; `dotnet test` 1092 passed.

Not executed, blocked by environment: a real phone (real notch, density, finger). Findings: the "MOCK map" hint label (child before the renderer layers) is painted over by the map layers for the same reason as defect 2 and was not changed (out of scope; a backlog item if it should show).

## Pass: touch scrolling (2027-01-01, run by implementer, branch `agscroll` on `hermes` 2ce092b)

Owner report 2026-12-31 (verbatim in [`../features/main-ui.md`](../features/main-ui.md)). Script `tests/integration/touch_scroll.gd`, run with `godot --headless --path game --script "$PWD/tests/integration/touch_scroll.gd"` after `godot --headless --path game --import`. Headless has no OS touch, so the script pushes what a phone delivers for one finger: an `InputEventScreenTouch` / `InputEventScreenDrag` plus the mouse event Godot emulates from it (`device` -1), through `SubViewport.push_input`. **These are synthetic events: speed, friction, the 12 px limit and the look of the bar are NOT verified without a device.** Momentum steps are driven by `StoneScroll.Advance(seconds)` and a test clock, so the result does not depend on frame time. Viewport 390 x 844; the short MOCK lists get a tall filler so that every area overflows.

| ID | Purpose | Expected | Observed | Status |
|---|---|---|---|---|
| TS-01 | Cause, on a plain 4.3 `ScrollContainer` | A drag on a Stop panel never reaches the container; on a Pass panel it does but the stock container still does not scroll headless | panel saw 3 events, container 0; Pass: container saw 3, scroll stays 0 | Passed (characterisation) |
| TS-02 | MouseFilter audit of every scroll area (main scene, level-up list, mission dialog list, New Game) | No plain `ScrollContainer`; no Stop node except buttons and text boxes | first run on the old screens listed 8 offenders (see mobile.md); after the fixes none | Passed |
| TS-03 | Bar is 6 px wide and hidden at rest | width 6, alpha 0 | 6, 0 | Passed |
| TS-04 | Drag up 120 px on a row (not the bar) scrolls Guild, Hires, Holdings, Events; drag down scrolls back | about 100+ px | 103 to 104 px each | Passed |
| TS-05 | Action pane scrolls by drag; a drag that starts on the map does not touch it | pane scrolls, map drag leaves it | 83 px; unchanged | Passed |
| TS-06 | Tap on the level-up arrow inside the Guild scroll presses it | 1 press | 1 | Passed |
| TS-07 | Level-up list scrolls by drag, Cancel does not move | scrolls | 134 px, Cancel fixed | Passed |
| TS-08 | Drag that starts on a skill button scrolls and presses nothing; a tap presses once | 0 presses / 1 press | 0 / 1 | Passed |
| TS-09 | Mission dialog list scrolls by drag from a character row, row not picked; footer pinned; a tap picks the row | as stated | as stated | Passed |
| TS-10 | A drag on the open dialog does not scroll the action pane underneath | unchanged | unchanged | Passed |
| TS-11 | Momentum: coasts after a fast flick, slows, stops by itself, stays stopped; a finger that rested leaves none; touching a gliding list stops it at once and presses no button; never past the end | as stated | coast 712 px/s, 117 to 207 px after release, stop at 0, end clamped | Passed |
| TS-12 | The bar fades in while moving, is semi-transparent, can still be dragged, fades out and then ignores the mouse | as stated | alpha 0 at rest, dragging the bar 40 to 542 px | Passed |
| TS-13 | Desktop mouse drag | scrolls | 108 px | Passed |
| TS-14 | 8 px wobble is a tap; 40 px is a drag | tap presses, drag does not | pressed 1, scrolled 0; pressed 0, scrolled | Passed |
| TS-15 | A second finger is ignored | no scroll | no scroll | Passed |
| TS-16 | Month-end card reward box and running-missions list | StoneScroll, audit clean, reward box scrolls by drag | yes | Passed |
| TS-17 | New Game: many items (20 extra map buttons) scroll by a swipe that starts on a section panel; Start and Back pinned | scrolls, Start fixed | 133 px, Start at y 756 | Passed |
| TS-18 | New Game: tap on Enemies + presses, drag from it scrolls and does not press | 3 to 4; then 4 | 3 to 4; 4, scrolled 83 | Passed |
| TS-19 | New Game: drag with a text box focused (keyboard open on a phone) | scrolls | scrolls | Passed |
| TS-20 | Real finger feel: speed, friction, tap versus drag at 12 px, bar look, each screen, the real on-screen keyboard | feels like a phone app | Not executed: no device or emulator | Not executed, blocked by environment |

Map gestures: `coastal_map.gd`, `map_select.gd`, `city_map_sections.gd` and every other script re-run unchanged (table in the PR); no scroll area overlaps the map area.

## Pass: auto pause on result popups (2027-01-01, run by implementer, branch `agautopause` on `hermes` b7c9f62)

Spec: [game-clock.md](../features/game-clock.md) "Auto pause" (owner statement verbatim there and in [main-ui.md](../features/main-ui.md); all readings beyond the one sentence are chosen, owner may change). Host Linux Mint, Godot 4.3.stable.mono, .NET 8. Headless (dummy renderer): nodes, state and text are real. Script: `tests/integration/auto_pause.gd`, real `main.tscn` with real taps on the time buttons and the mission dialog.

```bash
godot --headless --path game --script "$PWD/tests/integration/auto_pause.gd"
```

| ID | Purpose | Expected | Observed | Status |
|---|---|---|---|---|
| AP-01 | A player mission (the MOCK start's Burglary) finishes at 2x, the finishing day the first of the two days of a tick | Card shows; clock Paused, Pause glyph the only one pressed; the second day of that tick is not run (date stays 21 January); 5 more real seconds change nothing; dismissing returns to 2x (Fast glyph); the day still owed runs first (24 January after 1 s) | As expected | Passed |
| AP-02 | Two missions finish the same day (Burglary and a Pickpocket started through the dialog) | Two cards, one pause, pending 2; one dismissed: still Paused, still frozen; second dismissed: back to 2x | As expected | Passed |
| AP-03 | Month-end card (1 February) | Clock Paused while it shows, frozen, back to 2x after Dismiss | As expected | Passed |
| AP-04 | Player taps Play with the card up | Speed Play, card stays, the date moves; dismissing leaves Play (not 2x) | As expected | Passed |
| AP-05 | Player taps Pause (already Paused by the card), then dismisses | Stays Paused | As expected (failed before `TimeState.SpeedSelected` existed, fixed) | Passed |
| AP-06 | A rival operation notice toast (New Game flow, intel 4, rival Patrol) | Toast shows; clock keeps running at 2x; no pending popup; date still moves | As expected | Passed |
| AP-07 | A real phone: the pause is noticed, the speed returns, a tap on Play with a card up | as described | Not executed: no device | Not executed, blocked by environment |

Not covered by a script (covered by xUnit `AutoPauseTests`): a loss card, game over never restoring, a new card while the player runs the clock.

Other scripts: 8 existing headless scripts ran the clock with cards left up and stalled once auto pause existed (`game_clock`, `events_and_intel_ui`, `district_rewards_flow`, `mission_play`, `rivals_flow`, `victory_and_targets`, `gold_ui`, `mission_rules_ui`). They now call `scene.SetAutoPause(false)` right after the scene is made; no expected value was changed. All 37 scripts except the `rivals_performance.gd` measurement were run: 0 FAIL lines, 0 SCRIPT ERROR (the 8 above after the change, the other 29 unchanged). `dotnet test`: 1106 passed.

## Findings

(Auto pause card) The headless scripts of other features now need `SetAutoPause(false)`; a new script that runs the clock past a result or month-end card must do the same.

None.

None.

## Pass: tapping a rival notice (2027-01-01, implementer run)

Owner statement (verbatim): "Don't pause for rivals but when you tap a notification about a rival operation it should pause and select the district". Rules: [game-clock.md](../features/game-clock.md) "Notice tap".

Commands: `godot --headless --path game --import`, then `godot --headless --path game --script "$PWD/tests/integration/notice_tap.gd"` (NT-01..NT-08, all pass, exit 0). Covers: a result card still auto pauses and restores; a rival toast never pauses (clock runs at 2x); a tap on the toast pauses, shows the Map tab, selects and centres the district, dismisses the toast at once; the speed does not come back by itself and Play resumes; a tap on an Events entry does the same from the Events tab; a district tap outside the toast rectangle is unaffected; game over ignores taps.

Other scripts: all of `tests/integration/` except `long_soak.gd` and `year_stall_repro.gd` (not run) pass, except `rivals_performance.gd` RP-02 ("planner handled the days"), which fails the same way on the unchanged base (not caused by this change; separate work). `game_clock.gd` GC-11..GC-13 needed the toast to pass before clicking the time controls: a toast now stops the mouse inside its own rectangle and covers the time controls at the top right for up to 3 seconds (chosen trade-off; tapping the toast pauses). `dotnet test AdventurersGuildCore.sln`: 1116 passed, 0 failed.

Debug APK: `godot --headless --path game --export-debug Android` completed ("Signing debug APK", "Verifying APK", end); sha256 `5ce045f0a501695784fffd012e5136a98afca5267bad3487dc59494520a092d5`, copied to `~/.hermes/kanban/artifacts/adventurers-guild-debug.apk` and `~/.hermes/kanban/artifacts/ag-share/adventurers-guild-debug.apk` (same sha256). Never installed or run on a device.
