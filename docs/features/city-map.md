# City Map

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

- The guild is based in a large fantasy city (similar to Athkatla, Baldur's Gate, etc).
- The city map is divided into many sections. Sections are shaped to follow the shapes of buildings and such, not a grid.
- The guild has a level of control over each section. If the level of control meets a threshold, the section is part of the guild's territory and is shaded with the guild's colour.

## Owner Statement: intel and control per district (2026-12-25, verbatim)

> You have a level of intel and control in the different city districts that allow for more actions.

Each district therefore has two per-district values for the guild: **control** (see above) and **intel**. Whether "district" and "section" are the same thing is not stated by the owner (open question). Scale and how each rises and falls: TBD. See [missions.md](missions.md).

## Owner Statement: rival guilds (2026-12-25, verbatim)

> Yes there are other guilds. You are competing with them to take control of the whole city.

Rival guilds are described in [victory-and-rivals.md](victory-and-rivals.md). The owner's missions (Root Out Enemy Holding, Call in Hit, Patrol, Tail Agent) refer to enemy holdings, agents and missions in districts. Where exactly rival holdings appear on the map: TBD.

## Owner Statement: random New Game, headquarters, four characters, intel (2026-12-29, verbatim)

> "I also want to make the New Game button actually create random conditions. When you click on New Game it should start you out with a single territory and a single holding and that should be called your headquarters. I think right now it's labeled Thieves' Warren so change it to headquarters."
>
> "You should start out with four characters, each of them level 1, with random stats and random skills. The number of enemy guilds is fine but I also want to implement a system where you have to have a level of intel on a territory to know if it is controlled by a rival guild. Right now it just shows on the map."
>
> "For every guild every other guild should start the same way: four characters, one territory each, and that's it"

(Note: the owner's last sentence reads "For every guild every other guild should start the same way"; recorded as written. Meaning taken, chosen, owner may change: every guild, the player's and every rival, starts the same way.) How this is built and every interpretation: [new-game.md](new-game.md).

## Requirements Satisfied

REQ-002, REQ-003, REQ-020, REQ-021, REQ-022 (see [requirements.md](../spec/requirements.md))

## Behaviour

**Intel visibility rule** (built 2026-12-29; owner-stated that a level of intel is needed, the level and the rest chosen, owner may change; details in [new-game.md](new-game.md)):

- Your own territory is always known: its control is shown, live.
- For any other district the owner (a rival, or nobody), the control and the rival's name are shown only when your intel in that district is 1 or more (chosen level). With less intel the district is UNKNOWN: dark hatched with "no information" on the map, and "Unknown: need intel" for the control and owner in the action pane. Neutral districts are hidden the same way (you cannot tell neutral from rival without intel).
- The game keeps a **snapshot** per district: owner, control and the game date taken ("only show the last obtained information"). It is taken when intel first reaches 1 (a successful Gather Intel) and refreshed on every game day while intel in that district is 1 or more. A snapshot is not shown before it exists. A snapshot older than the current day is shown with "last known: <date>"; because intel does not decay and rivals do not act yet, a known district is always fresh in this version.
- Intel rises by 1 (cap: the MOCK pip count, 6) when a Gather Intel mission succeeds in the district; no other mission changes intel yet. Starting intel is 0 everywhere. Intel does not decay.
- Each guild starts in one random district, never shared; every other district starts at control 0 for every guild. The map shape (the district list) is fixed, only the starting positions are random.
- The headquarters is marked with the star on the map in the player's starting district.

Everything else: TBD.

## Data

The district list, names and types come from `game/data/mock_city_districts.json`; ownership, control, intel and snapshots live in the Core `WorldState` (see [data-model.md](../design/data-model.md) "World state"). The old MOCK ownership table is gone.

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- How control level rises and falls
- The threshold value
- How intel rises (other than Gather Intel, +1) and decays, its scale, and whether intel is per district only
- Which intel level reveals a district's owner (chosen: 1), and whether neighbouring districts of a known district are visible
- Whether the map shape is randomised or fixed (chosen: fixed, only the starting positions are random)
- Rival guilds' number, names and behaviour: see [victory-and-rivals.md](victory-and-rivals.md). City watch: TBD (the owner said only "local constabulary" and "authorities")
- Whether "district" and "section" are the same thing
- Map representation: vector polygons or painted art with regions
- City size and number of sections
