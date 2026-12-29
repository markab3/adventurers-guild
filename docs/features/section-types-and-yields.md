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

## Requirements Satisfied

REQ-001, REQ-002, REQ-024, REQ-025, REQ-026 (see [requirements.md](../spec/requirements.md))

## Behaviour

TBD

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Full list of section types
- Yields beyond the three examples (market, docks, slums)
- Yield amounts
- Which missions tie to which section type (only Pickpocket in the market and Shakedown of merchants are stated)
- Conflicts between the owner's statements, not resolved (details in [open-questions.md](../notes/open-questions.md) item 1j): the 2026-12-25 "contraband items for the docks" versus the 2026-12-29 "30 gold a month"; the mock Smuggle Contraband team size 2 to 3 versus "an agent or two"; the name "Contact Supplier" versus the existing "Make Contact with Supplier"; how a supplier contact is stored and which item types it covers
- Whether any part of [district-proposals.md](../notes/district-proposals.md) is accepted (a proposal only)
