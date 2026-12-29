# Changelog

## Map controls, time controls, title screen and new title (2026-12-28)

Docs only. Recorded three owner statements of 2026-12-28 verbatim in `docs/features/main-ui.md`: pinch to zoom and tap and drag to pan on a much larger city map (at least 20 zones), time controls at the top right, floating over the map (play, pause, 2x; clickable only, no timer or game loop yet), and a title screen reading "Underhanded Empire" with New Game (to the map view) and Continue Game (does nothing for now). Updated `docs/design/frontend.md`, `docs/design/mobile.md` and `docs/spec/status.md`. The game's display title is now "Underhanded Empire" (README, AGENTS.md heading, `docs/spec/overview.md` with the owner premise block unchanged plus a title-change note, `docs/mockups/README.md`); the repository, solution, namespaces, Android package id and folders were not renamed. Closed the pan and zoom open question and added open questions: package id, app name and repository rename (item 1d), save and continue behaviour, what the time speeds mean, zoom limits, final city size, title screen art and music. Nothing built; no design invented.

## Guild, Hires and Holdings screens (2026-12-27)

The three placeholder tabs are now real screens (`game/scripts/lists/`). Guild: plain scrolling list of the MOCK roster with portrait, name, role, status, wage, six ability scores and skill chips (no detail screen). Hires: candidate cards with fee, wage and a Hire button that moves the character into the MOCK roster. Holdings: buildings list with drill down into a storehouse inventory and a Back button. Added `HireGenerator`, `HirePool`, `HireCandidate` and `AbilityScores` to `src/AdventurersGuild.Core` (seeded `Random`, always 3 base candidates plus an extras parameter) with xUnit tests. `MockData.cs` gained stats and wages on characters, the hire pool and seed, and the buildings and items, all labelled MOCK. Added `tests/integration/lists_screens.gd`. Not built: the monthly refresh, fee payment, real portrait art.

## Mission agent-selection dialog (2026-12-27)

Tapping an unlocked mission in the map action pane opens a modal dialog (title, district, team-size line, scrollable character rows with portrait, name, role, skill and a tick, Cancel and Send). Ineligible characters are greyed out with the reason laid over the row. Added `MissionEligibility`, `AgentState`, `Eligibility` and `TeamSize` to `src/AdventurersGuild.Core` with xUnit tests: only the owner-stated rules are real (Pickpocket needs Pickpocketing 1+; away or injured characters are ineligible). The MOCK roster, per-mission team sizes and skill labels live in `MockData.cs`. Send marks the characters Away in mock state and closes; nothing is resolved (undecided by the owner). Added `game/scripts/missions/` and `tests/integration/mission_dialog.gd`.

## City map screen (2026-12-27)

The Map tab now shows the 11 mockup districts from a MOCK data file (`game/data/mock_city_districts.json`, format documented in `docs/design/data-model.md`) instead of the spike's placeholder polygons. Added `CityMap`, `District` (even-odd point-in-polygon hit test, concave shapes and shared borders handled) and `MapFit` in `src/AdventurersGuild.Core` with xUnit tests. Added `game/scripts/map/`: `MapView` (fit-to-area, tap to select), `IMapRenderer` with the placeholder `FlatMapRenderer` (owner colours, control saturation, territory border, hatching and "last known" labels for rivals, selection ring), a legend strip, and `ActionPaneView` (name, type tag, control bar with threshold tick, intel pips, bonus line, mission list with locked entries greyed and reasons shown). All control, intel, threshold, mission and rival values are MOCK placeholders in `MockData.cs`. No pan or zoom (open question). Added the `data/*.json` export include filter so the file ships in the APK. Rewrote `tests/integration/city_map_sections.gd` to read the district file and added `tests/integration/map_select.gd`.

## UI shell and stone theme (2026-12-27)

Replaced the spike scene with the portrait UI shell: thin status bar (MOCK gold, wages due, infamy pips, month from `game/scripts/mock/MockData.cs`), a content area switching between Map, Guild, Hires and Holdings placeholder screens, and a bottom tab bar. Added a procedural stone theme (`StoneTheme.cs`), safe-area handling (`SafeArea.cs` with unit tests) and a 390x844 base viewport. Rewrote `tests/integration/main_ui_layout.gd` and `docs/integration-tests/main-ui.md` for the new layout; the old left/right test is obsolete (the owner changed the layout). Pointed `city_map_sections.gd` at the new map node. Documented scene structure and theme in `docs/design/frontend.md`.

## UI mockups and owner UI design (2026-12-27)

Committed the owner-approved (2026-12-26) UI mockups to `docs/mockups/` with a README (placeholder values, hash routes, owner remark on a medieval fantasy city map look) and added them to the AGENTS.md documentation map. Recorded the owner UI statements verbatim in `docs/features/main-ui.md` (the earlier "map on the left, panel on the right" line is kept as superseded) with a "Mockup choices (chosen, owner may change)" section. Updated `docs/design/frontend.md`, `docs/design/mobile.md` (portrait chosen), guild-roster, guild-assets and characters, and added open questions (item 1c). No design was invented.

## Missions, intel, infamy, rivals (2026-12-25)

Recorded the owner's mission list, district intel and control, infamy, rival guilds, win/lose conditions and unpaid-character statements verbatim. Added `docs/features/infamy.md` and `docs/features/victory-and-rivals.md`, updated missions, city-map, section-types-and-yields and monthly-cycle, added REQ-001 to REQ-007, extended open questions. Government control is deferred. No design was invented.

## CI and test process (2026-12-25)

Added `.github/workflows/ci.yml` (job `build-and-test`), `docs/testing.md` and `docs/integration-tests/COVERAGE.md` (empty table). Marked CI present in `docs/spec/status.md`.

## Owner premise and feature skeletons (2026-12-25)

Recorded the owner's game premise verbatim in `docs/spec/overview.md`. Added feature skeletons: guild-roster, characters, city-map, section-types-and-yields, missions, guild-assets, monthly-cycle, main-ui. Extended `docs/notes/open-questions.md` with the undecided design questions. No design was invented.

## Spec documentation structure initialised (2026-12-25)

Created the documentation structure modelled on the sibling project Demesne: `AGENTS.md`, `docs/adr/` (index, ADR-001), `docs/spec/`, `docs/design/`, `docs/features/` (README and template), `docs/notes/open-questions.md`. Added `.gitignore` and `.gitattributes` for Godot.

Only owner-stated facts are recorded (name, Godot, Android and iOS). All other content is TBD. Anything chosen by the worker is marked "chosen, owner may change".
