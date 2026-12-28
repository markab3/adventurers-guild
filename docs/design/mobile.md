# Mobile

Platform-specific design for Android and iOS. See also [frontend.md](frontend.md).

## Touch Input

TBD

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

TBD (Google Play, Apple App Store)
