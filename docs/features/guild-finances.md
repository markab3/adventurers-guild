# Guild Finances

**Status:** Core logic built with xUnit (2026-12-29); the UI work (disabled Hire, month-end result card, live wages) is a separate card.

## Summary

The guild's gold is a real value, hiring spends it, and at each month end the characters' wages are paid from it. When the gold cannot cover everyone, random characters are dropped until it can. One Core object, `GuildState`, owns the gold and the roster.

## Owner Statements

Verbatim (owner, 2026-12-29):

> "If it is not already implemented I want to implement the actual data behind your guild. I want to have the gold that you have in your coffers be an actual value and when you hire someone it should decrease from the available gold. At the end of the month it should deduct the amount that your characters demand. If you don't have enough gold to pay everyone, pick a character at random and drop them from the list until you can afford to pay everyone you have"

Earlier owner statements that still apply (2026-12-25): "Characters must be paid at the end of each month." and "If you can't pay your characters they might leave at the end of the month." (the 2026-12-29 statement defines the rule: random characters are dropped until the rest can be paid). Lose condition (owner, [victory-and-rivals.md](victory-and-rivals.md), REQ-004): no characters OR no holdings. It is **not built**, but paying can empty the roster (see Edge Cases).

## Requirements Satisfied

REQ-015, REQ-016, REQ-017, REQ-018 (and REQ-007, which the new statement defines). See [requirements.md](../spec/requirements.md).

## Interpretations (chosen, owner may change)

1. **End of the month** is the game calendar month boundary: the game date moves from the last day of a month to the first day of the next (31 January to 1 February, 28 February to 1 March, 31 December 1312 to 1 January 1313), using the existing calendar ([game-clock.md](game-clock.md), `GameDate`, no leap years). It fires once per month, in order if several days pass at once, and not at game start. The month paid for is the month that just ended.
2. **Hire cost** is the candidate's hire fee shown on the Hires screen (MOCK value). A hire is refused when gold is below the fee; the result carries the exact shortfall. The Hire button being disabled with the reason "Not enough gold (need N)" is the UI card's job.
3. **Wage** is each character's monthly wage (MOCK values). The month-end amount is the sum over **everyone on the roster**, including busy, wounded and imprisoned characters.
4. **Payment.** `total` = sum of wages. While gold < total and the roster is not empty: pick one character uniformly at random with the injected seeded `Random` (`Next(rosterCount)` over the roster in order), remove them from the roster, recompute `total`. Then deduct the remaining total from gold. Gold never goes below zero. Dropped characters are gone for good (no rehire list; a similar person may appear as a hire by chance).
5. **A dropped character on an active mission** is removed from it. If no participant remains the mission ends with no outcome and no reward (`MissionRunner.MissionCancelled`); otherwise it continues with the remaining participants (its success chance is computed from the remaining team size). Imprisoned and wounded characters stay on the roster and are paid.
6. **Mission rewards** add to gold (as before); mission failures cost no gold (no owner statement).
7. **Starting gold** stays the MOCK 1,240 (the owner has not stated one). Wages and fees are MOCK values.
8. **Order on the same day:** missions finishing on the first day of a month resolve (and pay their reward) before that month's wages are paid, because the runner is attached to the clock before the month end handler (chosen).

## Behaviour (built, Core)

Code: `src/AdventurersGuild.Core/GuildState.cs`, `MonthEnd.cs`; `MissionRunner` takes the `GuildState` and credits rewards to it (it no longer holds gold). No Godot dependency.

- `GuildState(startingGold, roster)`: `Gold` (int, never negative), `Roster` (`GuildMember`: id, name, role, portrait, ability scores, monthly wage, and the `MissionAgent` that holds status and progression), `TotalMonthlyWages`, `TryHire(candidate, id)`, `AddGold(amount)` (rewards; a negative amount throws), `Pay(amount)` (throws when it would go below zero), `RemoveCharacter(id)`, `Changed` event.
- `TryHire` returns `HireResult(Outcome, Shortfall, Member)`: `Hired` deducts the fee exactly once and adds the character with the candidate's name, role, portrait, scores, skills and wage; `NotEnoughGold` changes nothing and reports `fee - gold`.
- `MonthEnd(guild, rng, start, runner)`: `Attach(clock)` subscribes to `GameClock.DayAdvanced`; `OnDayAdvanced(date)` compares each new day with the previous one and runs `PayMonth(month, year)` for every month boundary crossed; the `MonthPaid` event gives the UI a `MonthEndResult`.
- `MonthEndResult`: month and year paid for, `TotalDue` (before dropping), `Dropped` (in the order dropped), `TotalPaid`, `GoldBefore`, `GoldAfter`, `RosterEmpty`.
- The game wires it in `MissionPlay.Begin` with MOCK seed `MockData.MonthEndSeed`; the status bar gold and wages come from `MockData.Guild` (`GuildState`). Hiring on the Hires screen now deducts the fee; a hire the guild cannot afford does nothing (no message yet).

## Data

See [data-model.md](../design/data-model.md) "Guild state".

## Edge Cases

- Gold exactly equal to the total: nobody is dropped and gold becomes 0.
- Gold 0 or too low for anyone: every character is dropped, the roster becomes empty, gold stays at its value (never negative). `MonthEndResult.RosterEmpty` is true. The lose condition (no characters) is **not built**; nothing ends the game today.
- An empty roster owes nothing.
- Wounded and imprisoned characters recover on their date as before; a dropped one is no longer tracked.
- Two month ends in one jump of the date pay twice, in order; the second sees the gold left by the first.

## Open Questions

Not decided by the owner; do not invent answers (mirrored in [open-questions.md](../notes/open-questions.md) item 1h):

- Starting gold; the real wage and fee values
- Whether the player gets a warning before month end, and whether dropping can be avoided
- What happens at zero characters (lose condition not built)
- Whether wages apply to imprisoned and wounded characters (chosen: yes)
- What a dropped character on a mission does to the mission (chosen: it continues, or ends with no outcome when empty)
- Month length in game days (calendar months were chosen)
- Whether failed missions or other events cost gold
