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

Reading, all **chosen, owner may change** (docs ahead of code, not built; rules in [mission-resolution.md](mission-resolution.md)): every failed mission whose outcome is not Clean Getaway (Close Call, Fight Broke Out, Character Captured, Character Wounded, Character Killed) adds exactly 1 infamy, once per failed mission (not per affected character); a failed mission with the outcome Clean Getaway adds 0; a successful mission adds 0; infamy stays within 0 to 10 (owner cap, below), so at 10 it stays 10: ten failures reach 10 and the eleventh adds nothing. This is the first owner-stated way infamy rises, via the existing `GuildState.ChangeInfamy(+1)`. Infamy's effects (harder missions, authorities) are still undefined, so none is built, and the owner's chance formula has no infamy term. Open question: what infamy does ([open-questions.md](../notes/open-questions.md) item 1n).

## Owner Statement: the cap (2026-12-30, verbatim)

> "Infamy cap at 10."

The maximum infamy is 10. This replaces the MOCK maximum of 6 that the status bar's six pips had implied. Only the cap is stated: what infamy does at any value is still open ([open-questions.md](../notes/open-questions.md) item 1n).

## Owner Statement: the constabulary (2026-12-30)

Owner statement (2026-12-30): the constabulary works like a rival guild but without territory and takes actions such as stepping up patrols and rooting out your holdings; recorded verbatim in [constabulary.md](constabulary.md). Not built. Whether infamy drives its actions is implied, owner to confirm, not stated.

## Owner Statement: rivals have infamy (2026-12-30, later, verbatim)

> "Rivals get wages and infamy and should not know the whole map."

Reading, **chosen, owner may change** (BUILT in Core 2026-12-30, card 3 of 4: `MissionRunner` adds the infamy to the guild it runs missions for, so every rival has its own `GuildState.Infamy`, `GuildRecord.Infamy`; shown in the DEBUG panel; a test plays whole games and compares each rival's infamy to its failures; supersedes the earlier chosen "rivals have no infamy" of [rival-ai.md](rival-ai.md)): rivals have infamy exactly like the player: it starts at 0, adds 1 for every failed mission outcome except Clean Getaway, once per failed mission, cap 10 (REQ-039, REQ-040). It has no other effect yet: it is stored per rival guild and shown in the DEBUG panel only; it changes no chance and is never shown to the player. The future constabulary may use it ([constabulary.md](constabulary.md)). The owner's "makes missions harder and directs authorities to you more often" stays undefined for every guild.

## Requirements Satisfied

REQ-005, REQ-039, REQ-040, REQ-045 (rival infamy; built in Core 2026-12-30, owner statement verbatim above: "Rivals get wages and infamy and should not know the whole map.")

## Behaviour

Built 2026-12-30 (the starting value is owner-stated; the scale is MOCK; nothing else is decided):

- **Starting value: 0** at every New Game (owner statement above). The status bar shows it as lit pips: zero of the ten pips are lit at the start.
- **Scale (owner-stated cap, 2026-12-30):** whole numbers from 0 to 10 (`GuildState.InfamyMax` = 10). The status bar draws ten pips, 4 px wide with no gap (the six old pips were 6 px wide with a 1 px gap), so they still fit next to the date, gold and wages on 360 and 390 px wide phones (`tests/integration/main_ui_layout.gd` MUI-17, `game_clock.gd` GC-15). The pips are display only, so the 44 px touch rule does not apply. Nothing in the game changes at any value yet.
- **It is a real value** on the guild state (`GuildState.Infamy`), no longer a constant of the mock data. The status bar lights `Infamy` pips and follows the value when it changes.
- **Nothing changes infamy yet (as built).** Since 2026-12-30 the owner has said failed missions raise it (above); that is specified, not built. The owner has not said what lowers it, so no event or month end touches it. Core has `GuildState.ChangeInfamy(delta)` (a negative delta lowers it; the result is kept within 0 and the maximum; raises `Changed` only when the value moved) so a future mechanic can use it. It is unit tested and called by nothing in the game.
- Infamy still has no effect on missions: the success chance formula does not use it (open).

Not decided by the owner:

- How infamy rises and falls (listed as a question in [open-questions.md](../notes/open-questions.md) item 1a)
- What infamy does at high values, including at the cap of 10 (the cap itself is owner-stated)
- How much harder missions become
- What the "authorities" are and what they do when directed to the guild
- Whether infamy is guild-wide only (the owner wrote "your organization") or also per district

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

See [open-questions.md](../notes/open-questions.md); related: [missions.md](missions.md).
