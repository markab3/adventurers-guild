# Mobile

Platform-specific design for Android and iOS. See also [frontend.md](frontend.md).

## Touch Input

Owner statement (2026-12-28, verbatim in [main-ui.md](../features/main-ui.md)): normal gesture-based map controls, pinch to zoom and tap and drag to pan. Built (2026-12-28), **not tested on a device**: one-finger drag pans, two-finger pinch zooms about the finger centre, mouse wheel and mouse drag work on desktop. Chosen, owner may change: a tap is a press that moves 10 pixels or less, a drag or pinch never selects, zoom is clamped between "whole city fits" and 2.5 pixels per map unit, pan cannot leave the map (details in [frontend.md](frontend.md) "City Map Screen"). Risk to check on a device: Godot also emulates a mouse from the first finger, so the map reads touch events for the pinch and ignores the single-pointer path while two fingers are down. The floating time controls (top right of the map, buttons 44 px wide and at least 44 px high) stop touches, so a touch on them does not pan, zoom or select; a finger that starts on them does not join a pinch. Not tested on a device. Everything else about touch input: TBD.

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
