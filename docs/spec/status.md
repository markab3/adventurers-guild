# Implementation Status

Completed items are archived in [`status-completed.md`](status-completed.md). This file holds only active work.

## Foundation

Prerequisites before feature work can begin. Driven by `docs/design/` rather than feature specs.

- [ ] Godot 4 (C#) project scaffolded
- [ ] Android export builds
- [ ] iOS build path decided (see `../notes/open-questions.md`)
- [x] CI present: `.github/workflows/ci.yml` (job `build-and-test`: restore, build, `dotnet test` with hang timeout, Godot 4.3 mono headless import). Runs on pull requests into and pushes to `hermes`. No APK export, device or iOS in CI. See [`../testing.md`](../testing.md)

The items above are placeholders that follow from ADR-001 (chosen, owner may change).

## UI Design

- [x] Owner UI design notes (2026-12-26) recorded in [`../features/main-ui.md`](../features/main-ui.md); approved mockups committed in [`../mockups/README.md`](../mockups/README.md). Design only
- [x] UI shell (card 2 of 5): portrait main scene with status bar, four-screen content area, tab bar and stone theme, MOCK status values; other screens are placeholders. See [`../design/frontend.md`](../design/frontend.md)
- [x] City map screen (card 3 of 5): district polygons as MOCK data (`game/data/mock_city_districts.json`, format in [`../design/data-model.md`](../design/data-model.md)), Core hit test with unit tests, flat renderer behind `IMapRenderer`, legend strip, action pane with MOCK missions. Pan and zoom not built (the owner asked for them on 2026-12-28; see the next items). See [`../design/frontend.md`](../design/frontend.md)
- [x] Mission agent-selection dialog (card 4 of 5): modal dialog with portrait rows, ineligible rows greyed with the reason over them, team-size line, Cancel and Send (marks Away in MOCK state, no resolution). Eligibility in Core (`MissionEligibility`, xUnit). See [`../design/frontend.md`](../design/frontend.md) "Mission Dialog"
- [x] Guild, Hires and Holdings screens (card 5 of 5): scrolling character list, hire candidates from a seeded Core generator (`HireGenerator`, xUnit) with a Hire button into the MOCK roster, holdings list with storehouse inventory drill down and Back. All values MOCK. See [`../design/frontend.md`](../design/frontend.md) "List Screens"
- [ ] Title screen: text "Underhanded Empire", New Game to the map view, Continue Game does nothing for now (owner statement 2026-12-28, [`../features/main-ui.md`](../features/main-ui.md)). Not built
- [ ] Time controls at the top right, floating over the map: play, pause, 2x; clickable and switchable, no effect until a timer or game loop exists (owner statement 2026-12-28). Not built
- [ ] Map pinch to zoom and tap and drag to pan; city map much larger, at least 20 zones (owner statement 2026-12-28). Not built
- [x] Title change to Underhanded Empire recorded in the docs (2026-12-28); package id, app name and repository rename left as an open question (item 1d)
- [ ] Owner answers the open UI questions (see [`../notes/open-questions.md`](../notes/open-questions.md) item 1c)

## Milestones

TBD. Milestones are defined once the owner specifies the game.

## REQ Implementation Status

Specified from owner statements (2026-12-25), none implemented. Numeric values are TBD.

| REQ | Summary | Status |
|---|---|---|
| REQ-001 | Pickpocket in the market needs no minimum control | Specified, not implemented |
| REQ-002 | Shakedown needs high control (value TBD) | Specified, not implemented |
| REQ-003 | Higher control and intel improve success and detection | Specified, not implemented |
| REQ-004 | Win: destroy all other guilds or control all districts; lose: no characters or no holdings | Specified, not implemented |
| REQ-005 | Infamy makes missions harder, draws authorities | Specified, not implemented |
| REQ-006 | Other guilds exist, computer plays them | Specified, not implemented |
| REQ-007 | Unpaid characters might leave at month end | Specified, not implemented |
