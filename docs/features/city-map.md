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

## Owner Statement: intel as contacts, and the New Game settings screen (2026-12-29, later, verbatim)

> "The Intel recommendations that you laid out there sound good. I think Intel should effectively represent the contacts and network that you have grown in an area rather than just a level of information. It doesn't necessarily need to decay though. Enemy guilds can disrupt your level of intel and drop it down if they do those particular missions"
>
> "Actually I like the idea of having a seed for a particular mission. I think after you click "New Game" we should probably show a screen that lets you customize some of the settings, like the number of different enemy organizations. It would let you select a map because maps, I expect, will be static. It would let you set your starting gold and starting number of recruits. That's probably it for now. I guess it would allow you to put in a seed and view the seed that's going to be used if you start a game"

(Note: the owner's "a seed for a particular mission" is read as "a seed for a particular game"; recorded as written.)

**Consequences for the map and intel.** The intel interpretations in "Behaviour" below are APPROVED by the owner (level 1 reveals the owner, +1 from a successful Gather Intel, your own territory is always known, starting intel 0). Intel represents the contacts and network the guild has grown in a district, not just a level of information; it does not need to decay. Enemy guilds can lower your intel in a district by performing "those particular missions": which missions, by how much and when the rivals act are NOT defined and not built (rivals still do not act); Core has `WorldState.LowerIntel(district, amount)` (floor 0, unit tested) for them, and nothing calls it yet. Maps are static (owner: "maps, I expect, will be static") and chosen on the New Game settings screen; each map is a data file in `game/data/maps/`, the only one now being `old_city.json` ("Old City"); see [new-game.md](new-game.md) "New Game settings".

## Owner Statements: the map sketch, water and walls, gates, district descriptions (2026-12-29, verbatim)

Seven statements, recorded exactly as written (numbered here for reference):

> (1) With the hand-drawn map sketch: "Attached is a drawing I made of a possible screen - pull layout for the map and districts from there. Think there's a lot of overlap with the proposed list. For any that are ambiguous, ask for clarification"
>
> (2) "I like water and walls. There is also a river coming in from the north bordering bridge district, south shore, warehouse, and washer. River doesn't really effect gameplay, but makes the map more immersive."
>
> (3) "Gates as shown are their own district. Gates coming in to the city could have missions similar to docks - smuggling, etc."
>
> (4) "Market is the standard bustling marketplace district. Off-market is the run down area next to the legitimate market that offers black market stuff and is a bit more seedy."
>
> (5) "Commons is kind of a green space where people graze animals etc."
>
> (6) "Traveler's Hearth is an area with several inns and stables positioned next to the east gate where most land traffic comes in."
>
> (7) "Ignore the UI elements. Picture is just for map content. We have surpassed the UI mockups. Mission times are fine in days, though the current mock data is a bit quick. Most missions should be around 20 or 30 days."

The sketch is [city-map-sketch.jpg](../mockups/city-map-sketch.jpg) (the owner's drawing; map content only, its UI elements are ignored by owner instruction, statement 7).

**Facts these statements give for the map (a summary of the quotes, not extra rules):**

- **Water and walls are part of the map look.** The owner likes them.
- **The river** enters the city from the north and borders the Bridge, South Shore, Warehouse and Washer districts. It does not affect gameplay (owner-stated); it is for immersion only.
- **Gates are their own districts** ("as shown" in the sketch). Gates may have missions similar to the docks (smuggling, etc.). Which missions: TBD.
- **Traveller's Hearth** is next to the east gate, where most land traffic comes in.
- District descriptions (Market, Off Market, Commons, Traveller's Hearth): [section-types-and-yields.md](section-types-and-yields.md).
- Mission times (statement 7): [missions.md](missions.md) and [open-questions.md](../notes/open-questions.md) items 1g and 1k.

**Provisional, not decided:** the district list read from the sketch is in [map-districts-provisional.md](../notes/map-districts-provisional.md), with the questions the owner asked to be asked ("ask for clarification"). Nothing is built: `game/data/maps/old_city.json`, the map file and the code are unchanged. How the river, water, walls and gates are drawn: open ([open-questions.md](../notes/open-questions.md) item 1k).

## Requirements Satisfied

REQ-002, REQ-003, REQ-020, REQ-021, REQ-022, REQ-023 (see [requirements.md](../spec/requirements.md))

## Behaviour

**Intel visibility rule** (built 2026-12-29; owner-stated that a level of intel is needed, the level and the rest chosen, owner may change; details in [new-game.md](new-game.md)):

- Your own territory is always known: its control is shown, live.
- For any other district the owner (a rival, or nobody), the control and the rival's name are shown only when your intel in that district is 1 or more (chosen level). With less intel the district is UNKNOWN: dark hatched with "no information" on the map, and "Unknown: need intel" for the control and owner in the action pane. Neutral districts are hidden the same way (you cannot tell neutral from rival without intel).
- The game keeps a **snapshot** per district: owner, control and the game date taken ("only show the last obtained information"). It is taken when intel first reaches 1 (a successful Gather Intel) and refreshed on every game day while intel in that district is 1 or more. A snapshot is not shown before it exists. A snapshot older than the current day is shown with "last known: <date>"; because intel does not decay and rivals do not act yet, a known district is always fresh in this version.
- Intel rises by 1 (cap: the MOCK pip count, 6) when a Gather Intel mission succeeds in the district; no other mission changes intel yet. Starting intel is 0 everywhere. Intel does not decay (owner: "It doesn't necessarily need to decay though"). Intel can be LOWERED by enemy guilds' missions (owner, 2026-12-29, later; `WorldState.LowerIntel`, floor 0): the missions, the amount and the timing are TBD and not built, so nothing lowers intel yet. With intel below 1 a district you do not own is Unknown again; the snapshot is kept but not shown.
- Each guild starts in one random district, never shared; every other district starts at control 0 for every guild. The map shape (the district list) is fixed, only the starting positions are random.
- The headquarters is marked with the star on the map in the player's starting district.

Everything else: TBD.

## Data

The district list, names and types come from `game/data/maps/old_city.json`; ownership, control, intel and snapshots live in the Core `WorldState` (see [data-model.md](../design/data-model.md) "World state"). The old MOCK ownership table is gone.

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- How control level rises and falls
- The threshold value
- Which missions enemy guilds perform to lower the player's intel and by how much (owner: "those particular missions"; undefined)
- How many maps there will be and the map selection data format (chosen: one file per map in `game/data/maps/`, id = file name; see [new-game.md](new-game.md))
- How intel rises (other than Gather Intel, +1) and decays, its scale, and whether intel is per district only
- Which intel level reveals a district's owner (chosen: 1), and whether neighbouring districts of a known district are visible
- Whether the map shape is randomised or fixed (chosen: fixed, only the starting positions are random)
- Rival guilds' number, names and behaviour: see [victory-and-rivals.md](victory-and-rivals.md). City watch: TBD (the owner said only "local constabulary" and "authorities")
- Whether "district" and "section" are the same thing
- Map representation: vector polygons or painted art with regions
- City size and number of sections
- Which districts the map has: a provisional list from the owner's sketch awaits answers ([map-districts-provisional.md](../notes/map-districts-provisional.md))
- How the river, water, walls and gates are drawn, and whether gates get missions (open-questions.md item 1k)
