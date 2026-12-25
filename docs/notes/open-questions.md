# Open Questions

Decisions the owner has not made. Notes are never authoritative. Record resolved decisions as ADRs.

Known so far: the game is named Adventurer's Guild, is a Godot mobile app for Android and iOS, and has the owner premise recorded in [overview.md](../spec/overview.md).

## 1. Game design beyond the owner premise

The owner premise (thieves guild management sim) is in `overview.md`. Not decided:

- How control level rises and falls
- The control threshold value
- Rival guilds or city watch
- Mission resolution and risk
- Skill level range and stat values
- The full list of section types and their yields beyond market, docks and slums
- Pay amounts
- How a month passes (real time or turn based)
- Win/lose conditions
- Number of characters
- Whether the map is vector polygons or painted art with regions
- Session length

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

## 9. Save model

How game progress is saved (local only, cloud, account). Depends on items 3 and 4.
