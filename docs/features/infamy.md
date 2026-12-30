# Infamy

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

Verbatim:

> Your organization has an infamy level, which makes missions harder and directs authorities to you more often.

## Owner Statement: starting value (2026-12-30, verbatim)

> "Infamy starts at 0 for a new game."

## Owner Statement: failures raise infamy (2026-12-30, verbatim)

> "All failures other than clean Getaway add 1 to infamy."

Reading, all **chosen, owner may change** (docs ahead of code, not built; rules in [mission-resolution.md](mission-resolution.md)): every failed mission whose outcome is not Clean Getaway (Close Call, Fight Broke Out, Character Captured, Character Wounded, Character Killed) adds exactly 1 infamy, once per failed mission (not per affected character); a failed mission with the outcome Clean Getaway adds 0; a successful mission adds 0; infamy stays within the MOCK scale 0 to 6 (the owner gave no scale), so at 6 it stays 6. This is the first owner-stated way infamy rises, via the existing `GuildState.ChangeInfamy(+1)`. Infamy's effects (harder missions, authorities) are still undefined, so none is built, and the owner's chance formula has no infamy term. Open question: what infamy does ([open-questions.md](../notes/open-questions.md) item 1n).

## Requirements Satisfied

REQ-005, REQ-039

## Behaviour

Built 2026-12-30 (the starting value is owner-stated; the scale is MOCK; nothing else is decided):

- **Starting value: 0** at every New Game (owner statement above). The status bar shows it as lit pips: zero of the six pips are lit at the start.
- **Scale (MOCK, chosen, owner may change):** whole numbers from 0 to 6, the six pips the status bar already drew (`GuildState.InfamyMax`). The owner has not stated a scale.
- **It is a real value** on the guild state (`GuildState.Infamy`), no longer a constant of the mock data. The status bar lights `Infamy` pips and follows the value when it changes.
- **Nothing changes infamy yet (as built).** Since 2026-12-30 the owner has said failed missions raise it (above); that is specified, not built. The owner has not said what lowers it, so no event or month end touches it. Core has `GuildState.ChangeInfamy(delta)` (a negative delta lowers it; the result is kept within 0 and the maximum; raises `Changed` only when the value moved) so a future mechanic can use it. It is unit tested and called by nothing in the game.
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
