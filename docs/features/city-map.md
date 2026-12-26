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

## Requirements Satisfied

REQ-002, REQ-003 (see [requirements.md](../spec/requirements.md))

## Behaviour

TBD

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- How control level rises and falls
- The threshold value
- How intel rises and decays, its scale, and whether intel is per district only
- Rival guilds' number, names and behaviour: see [victory-and-rivals.md](victory-and-rivals.md). City watch: TBD (the owner said only "local constabulary" and "authorities")
- Whether "district" and "section" are the same thing
- Map representation: vector polygons or painted art with regions
- City size and number of sections
