# Mobile

Platform-specific design for Android and iOS. See also [frontend.md](frontend.md).

## Touch Input

Owner statement (2026-12-28, verbatim in [main-ui.md](../features/main-ui.md)): normal gesture-based map controls, pinch to zoom and tap and drag to pan. Built (2026-12-28), **not tested on a device**: one-finger drag pans, two-finger pinch zooms about the finger centre, mouse wheel and mouse drag work on desktop. Chosen, owner may change: a tap is a press that moves 10 pixels or less, a drag or pinch never selects, zoom is clamped between "whole city fits" and 2.5 pixels per map unit, pan cannot leave the map (details in [frontend.md](frontend.md) "City Map Screen"). Risk to check on a device: Godot also emulates a mouse from the first finger, so the map reads touch events for the pinch and ignores the single-pointer path while two fingers are down. The floating time controls (top right of the map, buttons 44 px wide and at least 44 px high) stop touches, so a touch on them does not pan, zoom or select; a finger that starts on them does not join a pinch. Not tested on a device. Everything else about touch input: TBD.

## Time Controls Clipping

Owner report (2027-01-01, verbatim, also in [main-ui.md](../features/main-ui.md)): "Time buttons are cut off at the top. See screenshot". Fixed; **not tested on a device**. Rules that keep it fixed on a phone:

- The floating time controls are the last, top-most child of the map area (the renderer's layers are added after them, so `MapView` moves them back to the end after every draw) and sit 8 px from the map's top and right edge. Touch areas stay 48 x 48 px, 144 x 48 in all; they stop touches only inside that area.
- The top safe-area inset (notch or status bar) moves the status bar and the map down together (`Main.ApplySafeArea` sets the margin of `%Safe`), so it cannot cut the controls. `time_controls_clip.gd` checks this with a simulated 48 px inset at 390 x 844 and 360 x 740, and the layout at 360 x 740, 390 x 844 and 412 x 915 (glyph rects inside the map area's visible rect with an 8 px margin, top-most child).
- A `Control` created in code under a parent that is not laid out yet is 0 x 0: use `SetAnchorsAndOffsetsPreset`, not `SetAnchorsPreset`, which keeps the offsets and the size.
- Risk to check on a device: the real notch or gesture bar height and the real density; the layout is in viewport units, so a larger inset only moves the controls down.

## Touch Scrolling

Owner report (2026-12-31, verbatim, also in [main-ui.md](../features/main-ui.md)): "On the new game setup screen it has a scroll bar on the right but you have to tap that bar specifically and it won't scroll just swiping up on the main content. This seems to be the case elsewhere too. Want it to be more fluid and usable"

**Status.** Built (2027-01-01), tested headless with synthetic `InputEventScreenTouch` / `InputEventScreenDrag` (plus the emulated mouse a phone adds), **feel NOT tested on a device**: speed, friction, the 12 px tap limit and the look of the bar need a phone (checklist in the PR and in [../integration-tests/main-ui.md](../integration-tests/main-ui.md)).

**Cause (found, not guessed).**

- *Godot 4.3 `ScrollContainer` source* (`scene/gui/scroll_container.cpp`, tag `4.3-stable`, read 2027-01-01): `gui_input` handles mouse wheel, `InputEventMouseButton` and `InputEventMouseMotion` (the mouse Godot emulates from a finger, `input_devices/pointing/emulate_mouse_from_touch`, default true and not changed in `project.godot`) and `InputEventPanGesture`. It never reads `InputEventScreenTouch` or `InputEventScreenDrag`. Finger dragging exists only behind this gate, after the wheel code: `bool is_touchscreen_available = DisplayServer::get_singleton()->is_touchscreen_available(); if (!is_touchscreen_available) { return; }`; then it needs a left button press that reaches the container itself, and scrolls on the following motion once it passes `scroll_deadzone` (default 0 from `gui/common/default_scroll_deadzone`). Release glides at a fixed deceleration (`val_y -= 1000 * delta`). Read from the source file on GitHub; the class reference page was not consulted, so that wording is UNVERIFIED.
- *Mouse filter.* Godot sends a press to the top-most control under the finger that is not Ignore, and every later motion and the release to that same control (its mouse focus); only Pass lets the event continue to the parent. Buttons, `PanelContainer` and `LineEdit` default to Stop, so a finger that starts on any of them never reaches the container: the press is taken and the drag is lost. The New Game screen is built from `PanelContainer` sections (Stop) full of `Button`s and `LineEdit`s, so nearly every pixel of it is Stop; only the scroll bar (its own control) scrolled. The Guild, Hires, Holdings and Events rows were already Ignore, but their Hire, level-up and row buttons (Stop) have the same problem, and the dialog character rows are all buttons.
- *Evidence.* `tests/integration/touch_scroll.gd` TS-01 on a plain 4.3 `ScrollContainer`: a drag on a Stop `PanelContainer` is seen by the panel (3 mouse events) and 0 times by the container; on a Pass panel the container gets them but, headless (no touch screen), still does not scroll. The first run of the `MouseFilter` audit (TS-02) on the unchanged screens listed the Stop nodes that were not buttons: the five section panels and the bottom gap of the New Game screen, the overview panel of the action pane, the optional checklist panel of the mission dialog, and one more unnamed control directly under a scroll area (it no longer appeared after the fixes and I did not identify it); the named ones are now Pass.
- Suspects ruled in or out: (a) Stop children: **the cause**; (b) emulated mouse from touch: on (default), but not the fault; it is what the stock container relies on, together with (c) the touch-screen gate and press-only-on-itself rule, which make stock dragging fragile (no momentum beyond a fixed 1000 px/s deceleration, stops when a button is under the finger). No deadzone problem (default 0).

**Component.** `StoneScroll` (`game/scripts/ui/StoneScroll.cs`), a `ScrollContainer` subclass that reads `_Input` (`InputEventScreenTouch`, `InputEventScreenDrag`, and real mouse button and motion for desktop) so the children's mouse filters no longer matter. The stock finger scrolling is switched off (`ScrollDeadzone` huge) so content is not moved twice on a phone. The emulated mouse (device -1) is ignored except to swallow the tap that stops a glide.

| Rule | Value (chosen, owner may change) |
|---|---|
| Tap or drag | Press moving 12 px or less (straight distance) is a tap; more is a drag. Scrolling starts from the point where the limit was passed (no jump). |
| Drag from a button | The drag sends `NotificationScrollBegin` to the scroll area's subtree, which `BaseButton` answers by dropping its press: the button does not fire on release. A tap presses as before (toggles and tick boxes included). |
| Momentum | Speed over the last 100 ms of finger movement (zero if the finger rested that long before lifting), capped at 8000 px/s; then exponential decay, rate 3.5 per second (speed halves in about 0.2 s), stops below 30 px/s. |
| Touch again | Stops the glide at once; that touch (press and release) presses no button. |
| Ends | Clamped, no rubber band; a glide that reaches an end stops. |
| Who owns a touch | The top-most control under the finger decides (`StoneScroll.TopControlAt`, same order as Godot: last child first, visible, not Ignore, inside clipping parents). A dialog or pinned footer above a list, or a nested `StoneScroll`, gets it instead; a finger on the scroll bar belongs to the bar. So the mission dialog's scrim stops the map pane underneath scrolling. |
| Fingers and gestures | Only the first finger counts; events are never consumed (except the swallowed stopping tap), and no scroll area overlaps the map area, so the map's pan, pinch and tap (read by `MapView` for fingers that start in the map) are untouched. |
| Bar | 6 px wide (`StoneScroll.BarWidth`), opacity at most 0.55, fades in while the content moves, stays 0.8 s after the last movement, then fades out in about 0.3 s; transparent at rest. While transparent it ignores the mouse, so a finger at the right edge scrolls the content like anywhere else; while shown it takes the mouse and can be dragged (stock behaviour). The bar reserves 6 px of width where the list overflows. |
| Horizontal | Unchanged: every area has horizontal scrolling disabled. |
| Mouse filters inside scroll areas | Labels, rows, panels and containers are Ignore or Pass; Stop only on real buttons, tick-box rows and text boxes. The audit in `touch_scroll.gd` (TS-02) walks every scroll area and fails on any other Stop node. |
| Keyboard | The on-screen keyboard handling of the New Game screen is unchanged (the frame shrinks above the keyboard, Start stays reachable, a focused box is scrolled into view); a drag still scrolls with a box focused (TS-19). A drag that starts on a text box scrolls the list and can also move its caret (not tested on a device). |

Screens using it: New Game settings, Guild, Hires, Holdings, Events (`ListScreen`), level-up list, mission dialog character list, month-end card reward box, running missions list, map action pane (`main.tscn`). Desktop testing aid: mouse drag works the same, the wheel is the stock one.

## Screen Sizes and Orientation

Orientation: portrait (chosen, owner may change). The owner's notes of 2026-12-26 put the map on top and the action pane at the bottom, with a thin status bar at the top (see [main-ui.md](../features/main-ui.md)). Landscape is not designed.

Base viewport 390x844 with `canvas_items` stretch and `expand` aspect (chosen, owner may change). Safe areas: the main scene pads itself by the OS safe area (notch, system bars) on Android and iOS; maths in `src/AdventurersGuild.Core/SafeArea.cs`, on-device behaviour unverified. Small-phone behaviour beyond that: TBD.

## Application Lifecycle

TBD (backgrounding, interruptions, resume)

## Platform Versions

TBD (see `../notes/open-questions.md`)

## Build and Export

TBD. iOS builds cannot be produced on the Linux development host; the iOS build path is an open question.

## Store Release

TBD (Google Play, Apple App Store). The game's title is Underhanded Empire (2026-12-28) while the Android package id and app name still carry the old name; whether they change is an open question ([../notes/open-questions.md](../notes/open-questions.md) item 1d).
