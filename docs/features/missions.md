# Missions

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

- Characters can be put to work on missions in different sections, depending on the section and the character's skill set.
- Example: a character with Pickpocketing skill level 1 or more can be assigned to the market to pick pockets.

## Skill conflict (open)

The owner's 2026-12-25 statement above uses a Pickpocketing skill. The owner's skill list of 2026-12-28 ([characters.md](characters.md)) has 24 skills and **no Pickpocketing**; it has Thievery (Dex). Chosen, owner may change: until the owner says otherwise, Pickpocket mission eligibility uses Thievery level 1 or more, and the earlier MOCK skills (Pickpocketing, Lock Picking, Appraisal, Haggling, Observation, Brawling) are replaced by the 24 listed skills. The wording above and in REQ-001 is kept as the owner stated it. Built (2026-12-28): the code uses Thievery. See [open-questions.md](../notes/open-questions.md) item 1f.

Mission attempts and successes feed character levels ([character-progression.md](character-progression.md)); how a mission succeeds is undecided.

## Owner Statement: districts, intel and control (2026-12-25, verbatim)

> You have a level of intel and control in the different city districts that allow for more actions. You can pickpocket in the market with no infiltration or control, but you need a high level of control to do a shakedown of the merchants. Higher control and intel gives better chances of success as well. Higher intel gives you better chance to detect competitors' missions as well.

> Your organization has an infamy level, which makes missions harder and directs authorities to you more often. (see [infamy.md](infamy.md))

## Owner Statement: missions (2026-12-25, verbatim, name - description)

- Gather Intel - Case the district and increase your Intel level.
- Bribe Guards - Increase control by getting local constabulary on your side.
- Pickpocket - Steal smaller amounts of money from strangers.
- Burglary - Steal a larger amount of money and items from a rich home.
- Heist - Steal a significant item from a museum or important place.
- Blackmail - Increase control or get money in areas with very high intel.
- Make Contact with Supplier - Allow smuggling of certain contraband items.
- Purchase Contraband - Exchange money for contraband items.
- Smuggle Contraband - Get some contraband items.
- Fence Items - Sell items discreetly.
- Shakedown - Collect money from local merchants etc.
- Root Out Enemy Holding - Attempt to remove an enemy's holding from a district.
- Patrol - Increase chances of detecting enemy missions, increase control.
- Call in Hit - Eliminate an enemy agent.
- Assassinate Official - Increase control? (the question mark is the owner's own; open question)
- Scry - Use magic to find something or just increase Intel.
- Tail Agent - Get notified when missions start or agents move.

## Owner Statement: team size (2026-12-25, verbatim)

> Some missions are a single agent. Others require a team. You can put additional characters on some missions to improve success rate or yield.

Which missions are single-agent, which need a team, which accept extra characters, and the size or effect: TBD (not stated by the owner).

## Requirements Satisfied

REQ-001, REQ-002, REQ-003

## Behaviour

Only what the owner stated:

- Actions are unlocked by the guild's intel level and control level in a district. Examples: Pickpocket in the market needs no minimum control; Shakedown needs a high level of control.
- Higher control and higher intel give a better chance of success. Higher intel also gives a better chance to detect competitors' missions.
- Infamy makes missions harder (see [infamy.md](infamy.md)).
- Extra characters on some missions improve success rate or yield.

### Mission table

"Skill(s) / district / gate" is TBD unless the owner said. The owner wrote "infiltration" in the pickpocket sentence; whether that means intel is an open question, so no intel gate is assigned to any mission here. "Team size" and "Extra characters allowed" are TBD for every mission.

| Mission | Owner description | Skill(s) / district / gate | Team size | Extra characters allowed |
|---|---|---|---|---|
| Gather Intel | Case the district and increase your Intel level. | TBD | TBD | TBD |
| Bribe Guards | Increase control by getting local constabulary on your side. | TBD | TBD | TBD |
| Pickpocket | Steal smaller amounts of money from strangers. | Pickpocketing skill level 1 or more; market; no control needed (owner) | TBD | TBD |
| Burglary | Steal a larger amount of money and items from a rich home. | TBD | TBD | TBD |
| Heist | Steal a significant item from a museum or important place. | TBD | TBD | TBD |
| Blackmail | Increase control or get money in areas with very high intel. | Areas with very high intel (owner); value TBD | TBD | TBD |
| Make Contact with Supplier | Allow smuggling of certain contraband items. | TBD | TBD | TBD |
| Purchase Contraband | Exchange money for contraband items. | TBD | TBD | TBD |
| Smuggle Contraband | Get some contraband items. | TBD | TBD | TBD |
| Fence Items | Sell items discreetly. | TBD | TBD | TBD |
| Shakedown | Collect money from local merchants etc. | High level of control (owner); value TBD | TBD | TBD |
| Root Out Enemy Holding | Attempt to remove an enemy's holding from a district. | TBD | TBD | TBD |
| Patrol | Increase chances of detecting enemy missions, increase control. | TBD | TBD | TBD |
| Call in Hit | Eliminate an enemy agent. | TBD | TBD | TBD |
| Assassinate Official | Increase control? (owner's own question mark: open question) | TBD | TBD | TBD |
| Scry | Use magic to find something or just increase Intel. | TBD (magic skill? open question) | TBD | TBD |
| Tail Agent | Get notified when missions start or agents move. | TBD | TBD | TBD |

Numbers, thresholds, durations, costs, risk and outcomes: TBD.

Implemented so far (UI card 4): only the owner-stated eligibility rules (Pickpocket needs Thievery 1+ (chosen replacement for Pickpocketing, see above); away or injured characters cannot be sent) in `MissionEligibility` (Core). Team sizes shown in the mission dialog are MOCK placeholders, not the TBD values above.

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers. Full list in [open-questions.md](../notes/open-questions.md):

- Mission resolution and risk
- Mission duration and relation to the month, and how many missions per month
- Skill thresholds beyond the example (the stat requirements for skill levels are owner-stated, 10 / 13 / 16; which skills each mission needs is not)
- Pickpocketing versus Thievery (skill conflict above)
- Rewards and failure consequences (jail, injury, death, infamy?)
- Numeric rules, including what "high" and "very high" mean
- Per-mission team size and which missions accept extra characters
- Whether Assassinate Official raises control (owner's question mark)
- What Scry needs (a magic skill?)
- How Tail Agent notifies the player
- What contraband items exist and what Make Contact with Supplier unlocks
