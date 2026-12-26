# Changelog

## Missions, intel, infamy, rivals (2026-12-25)

Recorded the owner's mission list, district intel and control, infamy, rival guilds, win/lose conditions and unpaid-character statements verbatim. Added `docs/features/infamy.md` and `docs/features/victory-and-rivals.md`, updated missions, city-map, section-types-and-yields and monthly-cycle, added REQ-001 to REQ-007, extended open questions. Government control is deferred. No design was invented.

## CI and test process (2026-12-25)

Added `.github/workflows/ci.yml` (job `build-and-test`), `docs/testing.md` and `docs/integration-tests/COVERAGE.md` (empty table). Marked CI present in `docs/spec/status.md`.

## Owner premise and feature skeletons (2026-12-25)

Recorded the owner's game premise verbatim in `docs/spec/overview.md`. Added feature skeletons: guild-roster, characters, city-map, section-types-and-yields, missions, guild-assets, monthly-cycle, main-ui. Extended `docs/notes/open-questions.md` with the undecided design questions. No design was invented.

## Spec documentation structure initialised (2026-12-25)

Created the documentation structure modelled on the sibling project Demesne: `AGENTS.md`, `docs/adr/` (index, ADR-001), `docs/spec/`, `docs/design/`, `docs/features/` (README and template), `docs/notes/open-questions.md`. Added `.gitignore` and `.gitattributes` for Godot.

Only owner-stated facts are recorded (name, Godot, Android and iOS). All other content is TBD. Anything chosen by the worker is marked "chosen, owner may change".
