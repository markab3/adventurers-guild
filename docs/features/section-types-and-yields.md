# Section Types and Yields

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25 and 2026-12-29); everything else is TBD. The concierge's full district list is a PROPOSAL, kept apart in [district-proposals.md](../notes/district-proposals.md) (non-authoritative, owner has not accepted any of it); nothing in it is a requirement or a feature rule.

## Owner Statements

- Each section is different: a market square, a temple district, a slum, a docks, etc.
- At the end of each month each controlled section grants something appropriate to its type: money for the market, contraband items for the docks, recruitment opportunities for the slums.

## Owner Statement: intel and control per district (2026-12-25, verbatim)

> You have a level of intel and control in the different city districts that allow for more actions. You can pickpocket in the market with no infiltration or control, but you need a high level of control to do a shakedown of the merchants.

Intel is a second per-district value next to control (see [city-map.md](city-map.md)). Mission list: [missions.md](missions.md). Other guilds exist and compete for the city ([victory-and-rivals.md](victory-and-rivals.md)); their per-district presence is not defined by the owner.

## Owner Statement: slums and docks districts (2026-12-29, verbatim)

> Okay I want to specify a few map districts and outline what their rewards and available missions are:
> - There should be a slums district that, if you control it, provides 2 additional recruits per month. In the slums there are no special missions that you can run outside of missions that can be run anywhere, like patrol, gather intel, or bribe guards. You can pick pockets there. You don't have to do a different reward.
> - There should be a docks district where you could run a mission of Contact Supplier, which would give you a supplier contact for certain types of items. Then there should be a mission that was Smuggle, basically, where that would let you man the district with an agent or two. When it completes you get an item from a contact that you have. You have to make the contact first and then run the smuggle mission. If you hold the docks you get 30 gold a month.
>
> Add those and come up with a full list of districts. There should be upwards of 30 to 40. Also propose a more colorful name for slums than just "slums." For each one come up with an expected reward and a couple of suggested missions that could be run, unique to those districts.

Facts stated by the owner (a summary of the quote, not extra rules):

- **Slums:** controlling it provides 2 additional recruits per month. It has no special missions; only the missions that can be run anywhere (the owner's examples: patrol, gather intel, bribe guards) apply. Pickpocket can be run there. "You don't have to do a different reward" is recorded as said; its exact meaning is not decided.
- **Docks:** holding it gives 30 gold a month. Two docks missions: **Contact Supplier** (gives a supplier contact for certain types of items) and **Smuggle** (the district is manned by "an agent or two"; on completion you get an item from a contact you have; the contact must be made first, then Smuggle is run).

Requirements from these statements: REQ-024 to REQ-026 ([requirements.md](../spec/requirements.md)).

**Not owner statements, kept separate:** the owner also asked the concierge to propose a full list of 30 to 40 districts, a more colourful name for the slums, and for each an expected reward and a couple of unique missions. The answer is a PROPOSAL in [district-proposals.md](../notes/district-proposals.md). It is a note (lowest rank in the authority hierarchy): no district, mission, reward or name in it is adopted, and none is built or put in the requirements, data files or mock map until the owner accepts it.

## Owner Statements: district descriptions, gates, river, water and walls (2026-12-29, verbatim)

Quoted exactly; all seven statements of the day with the sketch are in [city-map.md](city-map.md).

> "Market is the standard bustling marketplace district. Off-market is the run down area next to the legitimate market that offers black market stuff and is a bit more seedy."
>
> "Commons is kind of a green space where people graze animals etc."
>
> "Traveler's Hearth is an area with several inns and stables positioned next to the east gate where most land traffic comes in."
>
> "Gates as shown are their own district. Gates coming in to the city could have missions similar to docks - smuggling, etc."
>
> "I like water and walls. There is also a river coming in from the north bordering bridge district, south shore, warehouse, and washer. River doesn't really effect gameplay, but makes the map more immersive."

Facts (a summary of the quotes, not extra rules):

- **Market:** the standard bustling marketplace district.
- **Off Market:** the run-down, more seedy area next to the legitimate Market; it offers black-market goods.
- **Commons:** a green space where people graze animals and so on.
- **Traveller's Hearth:** an area with several inns and stables, next to the east gate, where most land traffic comes in.
- **Gates:** each gate shown on the sketch is its own district. Gates may have missions like the docks (smuggling, etc.). Which missions, rewards and yields: TBD.
- **River:** comes in from the north and borders the Bridge, South Shore, Warehouse and Washer districts. It does not affect gameplay (owner-stated); it only makes the map more immersive.
- **Water and walls:** part of the map look (the owner likes them). No gameplay effect is stated for either.

No type, reward, mission or yield is set for these districts. The owner-confirmed list of 35 districts and every owner description are in [districts.md](districts.md) (the provisional list in [map-districts-provisional.md](../notes/map-districts-provisional.md) is SUPERSEDED).

**Market versus Off Market (owner, 2026-12-29):** two districts. Market is "the bustling central marketplace" that "sits between the docks and industry and the main gate"; Off Market is "the area south of the market where things get seedy. Stolen goods and black market transactions happen there, among some otherwise legitimate trade." The owner stated no rewards or missions for either. Which missions run in which (the only owner-stated market missions are Pickpocket, no control needed, and Shakedown of merchants, high control, both from 2026-12-25 and both said of "the market") is TBD: whether they belong to Market, Off Market or both is not stated.

**Missions per district type (2026-12-30).** Owner: "Don't show all missions for all districts - only the ones allowed for the district." The table of which missions each district type lists (owner-stated and chosen rows) is in [missions.md](missions.md). Off Market has its own type `BlackMarket` (the run-down seedy area with black market stuff; Market stays the standard bustling market). Docks and the gates list Make Contact with Supplier and Smuggle Contraband; the Docks chain is not built yet. Slums list Pickpocket (and the chosen Fence Items) and no other special mission. Update 2026-12-30: Scry is only in the Academy and Temple districts, and two Establish missions are added (below).

**Gate missions (chosen 2026-12-30; rewards and yields TBD).** The owner: "Gates coming in to the city could have missions similar to docks - smuggling, etc." There are three gate districts (North Gate, South Gate, Main Gate). Which missions, rewards and yields: TBD. The docks' own reward and missions stated by the owner are above; no gate has been given any of them.

**Not owner-stated for the 35 districts:** district types, rewards and mission lists. The mock map's types and the mission lists derived from them belong to the 28 MOCK districts; how they carry over to the 35 is open ([open-questions.md](../notes/open-questions.md) item 1l).

## Owner Statements: Scry and the Establish missions per district (2026-12-30, verbatim)

Quoted exactly as written. The rest of the 2026-12-30 statement (chance, failure outcomes) is in [missions.md](missions.md) and [mission-resolution.md](mission-resolution.md).

> "Scry is only academy and temple district."

> "Add "Establish Storehouse" mission to warehouse, docks, Marina, smugglers' Shore, and off market. This costs 50 gold and on success puts a Storehouse holding on the district."

> "Add "Establish Safehouse" mission to all districts except citadel, ironhold and old guard. This costs 50 gold and on success puts a Safehouse holding in the district."

Facts, by district (the ids are those of `game/data/maps/tor_caelis.json`; docs ahead of code, not built):

| Mission | Offered in | Count |
|---|---|---|
| Scry | Academy (`academy`), Temple (`temple`) only. This supersedes the earlier chosen rule that Scry is offered everywhere (the table in [missions.md](missions.md)) | 2 of 35 |
| Establish Storehouse | Warehouse (`warehouse`), Docks (`docks`), Marina (`marina`), Smugglers' Shore (`smugglers_shore`), Off Market (`off_market`) | 5 of 35 |
| Establish Safehouse | Every district except Citadel (`citadel`), Ironhold (`ironhold`) and Old Guard (`old_guard`): North Gate, Northreach, Washer District, North Lighthouse, Mist View, Bridge, Watch Cliffs, South Shore, Warehouse, Potters' Rise, Docks, Artisans District, Smiths, Big Hill, The Heights, Main Gate, Market, Off Market, Commons, Traveller's Hearth, Basin, Pearl, Oerwall, The Stretch, Slums, Temple, Moonstone, Academy, Marina, South Gate, Smugglers' Shore, The Brambles | 32 of 35 |

These three are listed by district id, not by district type (chosen, owner may change; data fields `districtIds` and `excludeDistrictIds`, [data-model.md](../design/data-model.md)). Cost, timing, limits and holdings: [guild-assets.md](guild-assets.md), [mission-resolution.md](mission-resolution.md). The district ids belong to the built-in city Tor-Caelis; a custom city file with other ids would not list these missions (open question, [open-questions.md](../notes/open-questions.md) item 1n).

## Requirements Satisfied

REQ-001, REQ-002, REQ-024, REQ-025, REQ-026, REQ-036, REQ-037, REQ-038 (see [requirements.md](../spec/requirements.md))

## Behaviour

Built 2026-12-29, only the two rewards the owner stated (chosen details, owner may change; full behaviour in [monthly-cycle.md](monthly-cycle.md) and [guild-finances.md](guild-finances.md)):

- **Slums** (district id `slums`): while the player controls it, the next month's hire list has 2 extra candidates on top of the three base candidates, tagged SLUMS.
- **Docks** (district id `docks`): while the player controls it, 30 gold is added to the guild's gold at each month end, before wages are paid.
- **Control** means the player's control in the district is at or above the territory control threshold (MOCK 50, the same threshold that makes a district territory). Exactly at the threshold counts; one below does not.
- **No other district gives a reward.** The rewards in [district-proposals.md](../notes/district-proposals.md) are a PROPOSAL and are not built. The mission lists of the Slums and Docks are unchanged by this work (Contact Supplier and Smuggle are not built).
- A New Game can start with the guild's one territory in the Slums or the Docks (its starting control is above the threshold), so the first month end pays the reward.

## Data

The rewards are data: a per-district table, `src/AdventurersGuild.Core/Data/district_rewards.json` (embedded; Core `DistrictRewardTable`). It is a Core data file rather than a field in the map file because the map file holds geometry and decoration only, and the numbers are game rules. Each entry: `districtId` (an id of `game/data/maps/tor_caelis.json`), `label` (the name on the month-end card and the source tag of the extra candidates), `gold`, `extraRecruits`. Two entries: `slums` with `extraRecruits` 2 and `docks` with `gold` 30. A unit test checks that every id exists in the shipped map. See also [data-model.md](../design/data-model.md).

## Owner Statements: default district reward and control to establish (2026-12-30, verbatim)

> "Give districts with no control reward a default 40 gold/ month reward."

> "You must have control over a district to be able to establish Storehouse or Safehouse"

Facts only: a district with no control reward earns 40 gold a month by default; Establish Storehouse and Establish Safehouse need control of the district. Everything else is interpretation, **chosen, owner may change**:

1. **Default reward.** A district that has NO control reward defined gives its holder 40 gold at each month end. "Has a reward" means: the district has an amount above 0 in the income table below, or the owner stated another reward for it (the Slums' 2 extra recruits: they have a reward and do not get the default). The MOCK table values are untouched (placeholders chosen earlier; the Docks 30 is owner-stated). The only district of the shipped map with no reward today is **Commons** (type Park, table 0): it earns 40. The default applies to the player and the rivals alike, to custom city files too ([city-files.md](../city-files.md)), and the month-end card lists it like any district income (`Commons: +40 gold`). Data: `defaultReward` in `Data/district_income.json`, one line (`{ "gold": 40 }`); the loader gives it to every district with no positive table amount and no non-gold reward (`DistrictIncomeTable.For`). **Alternative reading, not built:** the default replaces the whole MOCK table, so every district without an owner-stated reward would earn 40 (only Docks 30 and the Slums' recruits stay). That is a one-line data change (the amounts of the table set to 0 or removed); see [open-questions.md](../notes/open-questions.md) item 1h.
2. **Control to establish.** Establish Storehouse and Establish Safehouse can be started only by a guild that holds the district: control at or above the territory threshold and the highest there (a tie holds nobody). Otherwise the mission is listed locked "Need control of this district" and Start is refused with that text, for the player and the rivals through the same rule. This replaces the earlier chosen rule "allowed in a district whoever controls it". Holdings already built stay when control is later lost (chosen); a destroyed holding can be rebuilt only with control. The cost, the district lists below and the other rules are unchanged. Details: [mission-resolution.md](mission-resolution.md).

## District income (built 2026-12-30, card "Rival world rules"; MOCK except Docks; chosen, owner may change; default 40 added 2026-12-30)

Owner-stated: "money for the market" (2026-12-25) and "If you hold the docks you get 30 gold a month" (2026-12-29). Every other amount is MOCK, in a per-district monthly gold income table (data file), by district type. The rival income strategy ([rival-ai.md](rival-ai.md)) needs a value per district, so the table gives one:

| District type | Monthly gold (MOCK) | Note |
|---|---|---|
| Docks | 30 | **owner-stated** |
| Market | 25 | "money for the market" (owner); amount MOCK |
| BlackMarket | 20 | MOCK |
| Noble | 30 | MOCK |
| Pearl (district `pearl`) | 40 | MOCK: the wealthiest district, chosen |
| Craft | 15 | MOCK |
| Warehouses | 20 | MOCK |
| Inns | 15 | MOCK |
| Gate | 15 | MOCK |
| Civic | 10 | MOCK |
| Temple | 5 | MOCK |
| Academy | 5 | MOCK |
| Military | 5 | MOCK |
| Residential | 5 | MOCK |
| Coast | 5 | MOCK |
| Park | 0 in the table, so **40 by the default** (Commons) | MOCK 0; the default is owner-stated (above) |
| Slums | 0 | gives recruits instead (owner-stated, 2 per month), not gold: it has a reward, so no default |
| Museum | 0 in the table, so 40 by the default | no district of the shipped map has this type |

Final monthly gold of every district of the shipped map (the test `EveryDistrictsFinalMonthlyGold_IsListed_AndOnlyCommonsReceivedTheDefault` prints the same table): Commons 40 (default); Slums 0 (recruits); Docks 30; Pearl 40; Market 25; Warehouse 20; Off Market 20; Old Guard and Moonstone 30; Craft districts 15; Traveller's Hearth 15; Gates 15; Citadel 10; every Residential, Coast, Temple, Academy and Military district 5.

- **Who earns it.** Applied at month end to EVERY guild that holds the district (holding: control at or above the threshold and the highest there, [city-map.md](city-map.md)), rivals and the player alike. **So the player also earns these MOCK incomes** (new, flagged for the owner: [open-questions.md](../notes/open-questions.md) item 1p; the owner may change or zero the table).
- Docks 30 gold and Slums 2 recruits (built 2026-12-29) stay as they are; the table repeats them, and the Docks pay 30 once, not twice (chosen). Built that way: the Docks 30 comes ONLY from `Data/district_income.json` now (the separate Docks entry of `district_rewards.json` is removed, which keeps only the Slums recruits), and the month-end card lists it as before ("Docks: +30 gold"). The data file also carries a Museum entry of 0 (a legal district type with no district in the shipped map and no stated amount) and the `pearl` override of 40.

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Full list of section types
- Yields beyond the three examples (market, docks, slums)
- Yield amounts
- Which missions tie to which section type (only Pickpocket in the market and Shakedown of merchants are stated)
- Conflicts between the owner's statements, not resolved (details in [open-questions.md](../notes/open-questions.md) item 1j): the 2026-12-25 "contraband items for the docks" versus the 2026-12-29 "30 gold a month"; the mock Smuggle Contraband team size 2 to 3 versus "an agent or two"; the name "Contact Supplier" versus the existing "Make Contact with Supplier"; how a supplier contact is stored and which item types it covers
- Which missions gates have, and their yields (TBD); the rewards of Market, Off Market, Commons and Traveller's Hearth (the owner described them, not their rewards); whether Pickpocket and Shakedown belong to Market, Off Market or both
- Which missions each of the 35 districts offers, and the type, reward and yield of each ([open-questions.md](../notes/open-questions.md) item 1l)
- Whether the player should earn the MOCK district incomes above, and the real amounts ([open-questions.md](../notes/open-questions.md) item 1p)
- Whether any part of [district-proposals.md](../notes/district-proposals.md) is accepted (a proposal only)
