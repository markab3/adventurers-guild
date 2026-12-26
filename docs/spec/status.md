# Implementation Status

Completed items are archived in [`status-completed.md`](status-completed.md). This file holds only active work.

## Foundation

Prerequisites before feature work can begin. Driven by `docs/design/` rather than feature specs.

- [ ] Godot 4 (C#) project scaffolded
- [ ] Android export builds
- [ ] iOS build path decided (see `../notes/open-questions.md`)
- [x] CI present: `.github/workflows/ci.yml` (job `build-and-test`: restore, build, `dotnet test` with hang timeout, Godot 4.3 mono headless import). Runs on pull requests into and pushes to `hermes`. No APK export, device or iOS in CI. See [`../testing.md`](../testing.md)

The items above are placeholders that follow from ADR-001 (chosen, owner may change).

## Milestones

TBD. Milestones are defined once the owner specifies the game.

## REQ Implementation Status

No requirements defined yet.
