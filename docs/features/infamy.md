# Infamy

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

Verbatim:

> Your organization has an infamy level, which makes missions harder and directs authorities to you more often.

## Owner Statement: starting value (2026-12-30, verbatim)

> "Infamy starts at 0 for a new game."

## Requirements Satisfied

REQ-005

## Behaviour

Built 2026-12-30 (the starting value is owner-stated; the scale is MOCK; nothing else is decided):

- **Starting value: 0** at every New Game (owner statement above). The status bar shows it as lit pips: zero of the six pips are lit at the start.
- **Scale (MOCK, chosen, owner may change):** whole numbers from 0 to 6, the six pips the status bar already drew (`GuildState.InfamyMax`). The owner has not stated a scale.
- **It is a real value** on the guild state (`GuildState.Infamy`), no longer a constant of the mock data. The status bar lights `Infamy` pips and follows the value when it changes.
- **Nothing changes infamy yet.** The owner has not said what raises or lowers it, so no mission, event or month end touches it. Core has `GuildState.ChangeInfamy(delta)` (a negative delta lowers it; the result is kept within 0 and the maximum; raises `Changed` only when the value moved) so a future mechanic can use it. It is unit tested and called by nothing in the game.
- Infamy still has no effect on missions: the success chance formula does not use it (open).

Not decided by the owner:

- How infamy rises and falls (listed as a question in [open-questions.md](../notes/open-questions.md) item 1a)
- Infamy scale (chosen MOCK: 0 to 6)
- How much harder missions become
- What the "authorities" are and what they do when directed to the guild
- Whether infamy is guild-wide only (the owner wrote "your organization") or also per district

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

See [open-questions.md](../notes/open-questions.md); related: [missions.md](missions.md).
