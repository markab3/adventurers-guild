# Monthly Cycle

**Status:** Draft. Pay at month end is built as Core logic and shown with a result card (2026-12-29); of the section yields only the owner-stated Docks gold and Slums recruits are built (2026-12-29).

## Summary

Owner-stated facts plus the month-end pay defined by the owner statement of 2026-12-29 (full behaviour in [guild-finances.md](guild-finances.md)). Everything else is TBD.

## Owner Statements

- At the end of each month each controlled section grants something appropriate to its type (see [section-types-and-yields.md](section-types-and-yields.md)).
- Characters must be paid at the end of each month.
- Verbatim (2026-12-25): "If you can't pay your characters they might leave at the end of the month." Recorded meaning: unpaid characters might leave at month end. The chance, which characters, and any warning: TBD.

Note (2026-12-29): the owner said most missions should be around 20 or 30 days ([missions.md](missions.md)); the MOCK durations are now 10 to 30 game days. A calendar month is 28 to 31 game days, so monthly pay now arrives after roughly one mission per character. MOCK numbers only; no rule changed.

Note (2026-12-28): missions run on the [game clock](game-clock.md) and their durations count in game days ([missions.md](missions.md)). The owner has not said how long a month is in game days (TBD, [open-questions.md](../notes/open-questions.md) items 1g and 1h); calendar months were chosen on 2026-12-29 (below).

Verbatim (owner, 2026-12-30), recorded also in [guild-finances.md](guild-finances.md) and [guild-assets.md](guild-assets.md):

> "New rule - HQ grants 80 gold/month. Characters cost 20 gold/month plus 5 / month per level past 1."

Built 2026-12-30: the Headquarters pays 80 gold at month end and a character's wage is 20 plus 5 per level past 1 (details and chosen readings: [guild-finances.md](guild-finances.md) interpretations 13 and 14).

Verbatim (owner, 2026-12-29), recorded also in [guild-finances.md](guild-finances.md) and [guild-roster.md](guild-roster.md):

> "If it is not already implemented I want to implement the actual data behind your guild. I want to have the gold that you have in your coffers be an actual value and when you hire someone it should decrease from the available gold. At the end of the month it should deduct the amount that your characters demand. If you don't have enough gold to pay everyone, pick a character at random and drop them from the list until you can afford to pay everyone you have"

This statement defines the earlier "might leave" rule: when the gold cannot pay everyone, random characters are dropped until the rest can be paid.

## Requirements Satisfied

REQ-007, REQ-017, REQ-018, REQ-053, REQ-054

## Behaviour

Built (Core `MonthEnd`, xUnit; interpretations chosen, owner may change, listed in [guild-finances.md](guild-finances.md)):

- **When a month ends:** when the game date moves from the last day of a calendar month to the first day of the next (31 January to 1 February, 28 February to 1 March, 31 December 1312 to 1 January 1313; the existing no-leap-year calendar, [game-clock.md](game-clock.md)). It fires once per month, in order when several days pass at once, and never at game start.
- **Pay:** total = sum of the monthly wages of everyone on the roster (busy, wounded and imprisoned included). While gold < total and the roster is not empty, one character is picked uniformly at random with a seeded random source and dropped from the roster; the total is recomputed. Then the remaining total is deducted from gold. Gold never goes below zero.
- **Result:** `MonthEndResult` (month and year paid for, total due before dropping, characters dropped in order, total paid, gold before and after) and an event for the UI.
- **Dropped on a mission:** removed from the mission; it continues with the others, or ends with no outcome and no reward when nobody remains.
- **Result card (built 2026-12-29, chosen, owner may change):** the game shows a stone result card on the first day of the new month: "Wages paid for <Month> <Year>: <amount>", each dropped character with portrait ("<Name> left the guild: wages could not be paid"), gold before and after, and a Dismiss button. Queued behind a showing mission result card. The game keeps running while it shows. Details: [guild-finances.md](guild-finances.md) "UI".
- **District rewards (built 2026-12-29; owner statements of 2026-12-29, REQ-024, REQ-025; details chosen, owner may change):** at each month end, for each district in the reward table ([section-types-and-yields.md](section-types-and-yields.md), `Data/district_rewards.json`) where the player's control is at or above the territory control threshold: the Docks' 30 gold is added to the guild's gold, and the Slums' 2 extra recruits go into the next hire list. Only those two districts have an entry.
- **Headquarters income (2026-12-30, REQ-053; chosen readings, owner may change):** at each month end every guild that owns a Headquarters (the player and every rival) is credited 80 gold (`Data/holding_income.json`), in addition to the income of the districts it holds, never instead of it. It appears on the player's card as `Headquarters: +80 gold`. A destroyed Headquarters stops it.
- **Wages (2026-12-30, REQ-054):** each character's wage is 20 + 5 x (level - 1), computed from the level at the moment of payment (`Data/wages.json`); a level-up raises it from the next month end. Four level 1 characters cost 80, which is the Headquarters income (an observation, not a rule).
- **Order inside month end (chosen):** 1. rewards, district income and Headquarters income are credited, 2. the wages are computed and, while gold is below them, random characters are dropped, 3. the remaining wages are deducted, 4. the hire list is regenerated. Rewards come before wages so the Docks gold can help pay the wages (a guild 10 gold short that holds the Docks loses nobody). Missions finishing on the first day of the month still resolve before month end, as before.
- **The hire list at month end:** before this work the hire list was made once, at the start of the game, and never changed (the owner's "changes every month" was not built). Now `MissionPlay` calls `MockData.RegenerateHires` on each month end: Core `MonthlyHires.Generate` makes the three base candidates (source City) plus the month's extra recruits (source Slums), seeded from the hire seed, the month and the year (reproducible, different each month), avoiding the roster's names and portraits. Candidates not hired are replaced. A New Game's first list is still the three base candidates.
- **Extra candidates in the UI:** the Hires screen already shows each candidate's source as a tag, so the two extras show SLUMS and the others CITY.
- **Month-end card:** after the gold line it adds `Headquarters: +80 gold`, `Docks: +30 gold` and/or `Slums: 2 extra recruits available` when they apply (text from the table). The gold line still reads `Gold before: A, after: B`, A being the gold before the rewards. No other line is added.
- Not built: any warning before month end; income or upkeep of holdings other than the Headquarters (open question).

## Data

See [guild-finances.md](guild-finances.md) and [data-model.md](../design/data-model.md) "Guild state".

## Edge Cases

See [guild-finances.md](guild-finances.md): exact gold pays everyone, zero gold drops everyone (the roster can become empty; the guild is then dissolved, see [victory-and-rivals.md](victory-and-rivals.md)), two month ends in one jump pay twice.

## Open Questions

Not decided by the owner; do not invent answers:

- How a month passes (real time or turn based): calendar months on the game clock were chosen, month length in game days is open
- Pay amounts: the owner formula since 2026-12-30 (20 + 5 per level past 1); starting gold (160, owner 2027-01-01); whether other holdings earn income or cost upkeep; whether the Headquarters income changes if it is relocated
- Whether the player gets a warning before month end
- What happens at zero characters beyond the built popover and return to the title (see [victory-and-rivals.md](victory-and-rivals.md))
- Whether pay applies to imprisoned and wounded characters (chosen: yes)
- What a dropped character on a mission does to the mission (chosen: see Behaviour)
- Win/lose conditions: see [victory-and-rivals.md](victory-and-rivals.md)
- Order of end-of-month processing (chosen: rewards, wages, new hire list)
