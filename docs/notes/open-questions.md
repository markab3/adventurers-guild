# Open Questions

Decisions the owner has not made. Notes are never authoritative. Record resolved decisions as ADRs.

Known so far (owner-stated): the game is named Adventurer's Guild and is a Godot mobile app for Android and iOS.

## 1. Game premise and genre

Nothing beyond the name is defined: premise, genre, core loop, session length, single or multiplayer.

## 2. Monetisation

Paid, free, ads, in-app purchases, or none.

## 3. Online vs offline

Whether the game needs a network connection, and whether it has any multiplayer or shared state.

## 4. Backend and persistence

Whether a backend exists, which technology, and how player data is stored and synced. Depends on item 3.

## 5. Art style

Visual direction, 2D or 3D, asset sources.

## 6. Target Android and iOS versions

Minimum supported OS versions and device classes.

## 7. iOS build path

iOS export and signing require macOS tooling that is not available on the Linux development host. How iOS builds are produced (for example a Mac or a hosted macOS CI service) is undecided.

## 8. Godot and .NET version pinning

The exact Godot 4.x and .NET versions are not chosen. Support for C# in mobile exports should be verified against the chosen version (separate tooling card).
