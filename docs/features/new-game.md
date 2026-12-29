# New Game

**Status:** Core built and unit tested (2026-12-29); the map reads the world. New Game button wiring, a fresh seed per game, the DEBUG seed display and the visual changes are a separate card. All numbers are MOCK.

## Summary

New Game creates random starting conditions. Every guild, the player's and each rival's, starts the same way: four level 1 characters, one territory and one holding (its headquarters). Who controls a district is hidden from the player until they have a level of intel there.

## Owner Statements

## Owner Statement: random New Game, headquarters, four characters, intel (2026-12-29, verbatim)

> "I also want to make the New Game button actually create random conditions. When you click on New Game it should start you out with a single territory and a single holding and that should be called your headquarters. I think right now it's labeled Thieves' Warren so change it to headquarters."
>
> "You should start out with four characters, each of them level 1, with random stats and random skills. The number of enemy guilds is fine but I also want to implement a system where you have to have a level of intel on a territory to know if it is controlled by a rival guild. Right now it just shows on the map."
>
> "For every guild every other guild should start the same way: four characters, one territory each, and that's it"

(Note: the owner's last sentence reads "For every guild every other guild should start the same way"; recorded as written. Meaning taken, chosen, owner may change: every guild, the player's and every rival, starts the same way.)

Earlier owner statements this builds on: a recruit starts at level 1 with "a random skill that their stats allow" ([characters.md](characters.md), 2026-12-28); "Each character will get a random portrait and name when created" (same file); the map should "only show the last obtained information - which will diverge from reality" ([city-map.md](city-map.md)); Gather Intel: "Case the district and increase your Intel level" ([missions.md](missions.md)).

## Requirements Satisfied

REQ-020, REQ-021, REQ-022 (see [requirements.md](../spec/requirements.md))

## Behaviour

Interpretations (all chosen, owner may change; the PR lists the same):

1. **Guilds.** The player plus the three existing MOCK rival guilds (the owner: "The number of enemy guilds is fine"). Names and colours stay the existing MOCK ones (Crimson Hand, Silver Serpents, Iron Syndicate).
2. **Every guild starts with:** four characters at level 1 with random stats and ONE random level 1 skill their stats allow ("random skills" is read as each character having a random skill, not several); one territory, a district chosen at random, a different one for each guild, so no two guilds share a district; one holding, its headquarters, located in that territory (implied by "single holding" and "same way"). Nothing else: no storehouses, no extra territory, no extra characters.
3. **Portraits and names** come from the existing generators. No portrait is repeated across all 16 starting characters (and the hire candidates avoid them too) while unused portraits remain.
4. **Starting control** in a guild's own district is a MOCK value (60) above the territory threshold (MOCK 50), so it counts as territory. In every other district every guild has control 0.
5. **Starting gold** is unchanged MOCK 1,240 for the player (the owner stated no value). Rival gold is not modelled.
6. **Headquarters.** The player's holding is called "Headquarters". The district formerly named "Thieves' Warren" is now an ordinary district, "The Warrens" (type Slums, id `the_warrens`), because the headquarters is a holding placed in a random district. The Holdings screen shows only the Headquarters; the MOCK storehouses and their inventories are removed (the owner can ask for storehouses later; not built).
7. **Seed.** A world is generated from an integer seed; the same seed gives the identical world. The running game uses a fixed MOCK seed for now (`MockData.WorldSeed`). Intended (separate card): New Game draws a fresh seed from the system clock, stores it in the game state and shows it in the DEBUG panel so a start can be reproduced. Tests use fixed seeds.
8. **Hires.** The candidates on offer are generated fresh at New Game from the same random stream, avoiding every starting character's portrait and name (3 base candidates plus the MOCK extra from a controlled area, as before).
9. **Intel rule.** Intel level 1 or more in a district reveals who controls it (chosen threshold; the owner stated only that "a level of intel" is needed). Your own territories are always known. Starting intel is 0 in every district. Without it a district you do not own is UNKNOWN: drawn dark hatched with "no information" on the map, and the action pane shows "Unknown: need intel" for the owner and control lines. The rival's name is hidden too.
10. **Intel rises** when a Gather Intel mission succeeds in that district: +1, capped at the MOCK pip count (6). No other mission changes intel in this version. Intel does not decay (no owner statement).
11. **Last known information.** Per district the world keeps a snapshot of the owner, the control and the game date it was taken. The snapshot is taken the moment intel first reaches the revealing level and refreshed on every game day while intel in that district is 1 or more. With intel 0 no snapshot is shown (the district is unknown). A snapshot older than the current day is shown as "last known: <date>". Because intel never decays in this version, a known district is always fresh; the information only diverges from reality once rivals act and intel can fall, both future features.
12. **Rivals do not act yet** (the owner said the computer plays them but has not defined how). Rival territories do not change in this version.
13. **Mission availability.** The missions a district lists are derived from the mission catalogue for any district: every mission whose district types allow the district's type, locked by MOCK minimums of the player's control and intel there where the old MOCK lists stated one (Bribe Guards Control 10+, Make Contact with Supplier Control 20+, Tail Agent Intel 2+, Root Out Enemy Holding Intel 3+); Shakedown, Blackmail, Smuggle Contraband and Fence Items are listed but always locked with their old MOCK reason (their real requirement is undecided). Gather Intel has no minimum, so every district, however unknown, can be investigated.
14. **Until the wiring card**, the running game's roster, hire list and gold are still the MOCK six characters and MOCK candidates; the map, Holdings and mission lists read the generated world. The generated world's own four player characters are not yet the ones shown on the Guild screen.

## Data

Core (no Godot, xUnit tested): `WorldState` (districts from the city data, guilds with characters, territories and holdings, control per guild per district, the player's intel per district, snapshots), `NewGameGenerator.Generate(seed, settings)`, `WorldState.VisibleDistrictInfo(world, district)` returning `Known(owner, control, ageDays)` or `Unknown`, `MissionAvailability`, and the Gather Intel hook in `MissionRunner`. See [data-model.md](../design/data-model.md) "World state".

## Edge Cases

- Fewer districts than guilds is refused by the generator.
- A starting character with no legal skill (every stat below 10) is redrawn, so each starting character has exactly one skill.
- Control cannot go below 0 (a failed mission's control loss) or above the control scale; intel is capped at the pip count.
- A district's territory owner is whoever holds it as territory; a guild losing control below the threshold does not yet change territory (no rule exists for gaining or losing territory).

## Open Questions

Not decided by the owner; do not invent answers (also listed in [open-questions.md](../notes/open-questions.md)):

- Which intel level is needed to know a district's owner (chosen: 1)
- How intel rises other than Gather Intel (Tail Agent, Scry, Patrol, Make Contact?) and by how much
- Whether intel decays, and whether snapshots then go stale
- Whether neighbouring districts of a known district are visible
- How the computer plays the rival guilds
- How many starting skills a character has (chosen: one)
- The player's starting gold (chosen: unchanged MOCK 1,240) and whether rivals have gold
- Whether rivals have holdings other than a headquarters
- Whether the map shape (districts) is randomised or stays fixed (chosen: fixed city, random start positions)
- Whether control below the threshold ends a guild's hold on a district

## Tests

Unit: `tests/AdventurersGuild.Core.Tests/WorldTests.cs` (same seed identical, different seeds differ, four guilds each with four level 1 characters, one territory and one headquarters, no two guilds on one district over 300 seeds, every starting character legal over 200 seeds, no portrait repeats, visibility rule, snapshot date semantics, Gather Intel raises intel, mission availability for every district). Integration: [integration-tests/new-game.md](../integration-tests/new-game.md).
