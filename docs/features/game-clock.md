# Game Clock

**Status:** Draft

## Summary

The game clock drives time in the game: missions run as the clock ticks ([missions.md](missions.md)). This file holds only what the owner stated about the clock. The clock logic card extends it with the built behaviour. Everything the owner did not state is TBD.

## Owner Statements

Recorded 2026-12-28 from the task card that asked for the mission spec (the exact wording of the owner's clock statement is not in that card, so this is a paraphrase, not a verbatim quote):

- A game day is 1 second of real time at 1x speed.
- The date is shown like "20 January 1312".
- The game starts in the year 1312.

Mission durations count in game days (see [missions.md](missions.md)).

## Behaviour

Only the facts above are stated. Not stated by the owner, TBD: the 2x speed factor and what Pause does beyond stopping the clock, how long a month is, whether months roll over automatically (see [monthly-cycle.md](monthly-cycle.md)), and the start day and month within 1312. See [open-questions.md](../notes/open-questions.md) item 1g.

## Open Questions

See [open-questions.md](../notes/open-questions.md) item 1g.
