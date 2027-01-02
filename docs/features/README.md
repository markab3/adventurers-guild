# Features

One file per game system. Each file defines how that system behaves and is the authority below `docs/spec/requirements.md` and above `docs/design/`.

## Files

| File | System |
|---|---|
| [guild-roster.md](guild-roster.md) | The guild's roster of characters |
| [characters.md](characters.md) | Stats, skills, levels, portraits |
| [character-progression.md](character-progression.md) | Levels, skill levels, level-up screen |
| [city-map.md](city-map.md) | Sections, control, territory |
| [intel-levels.md](intel-levels.md) | Intel levels 1 to 5, rival operation notices, character location (owner statements, docs only) |
| [districts.md](districts.md) | The 35 districts: owner descriptions, flavor text |
| [section-types-and-yields.md](section-types-and-yields.md) | Section types and monthly yields |
| [district-rewards.md](district-rewards.md) | Accepted district rewards: perks, district missions, Bribe Officials, items and contacts, stealthy missions (owner statements 2027-01-01 and 2027-01-02, docs only) |
| [missions.md](missions.md) | Assigning characters to work in sections, requirements, timer, outcomes |
| [mission-resolution.md](mission-resolution.md) | Success chance formula, failure outcomes and bands, infamy on failure, Establish missions |
| [game-clock.md](game-clock.md) | Game days, date display, clock speed |
| [guild-assets.md](guild-assets.md) | HQ, storehouses, items |
| [monthly-cycle.md](monthly-cycle.md) | Month-end income and pay |
| [guild-finances.md](guild-finances.md) | Guild gold, hiring cost, month-end wages and dropping |
| [main-ui.md](main-ui.md) | Map left, control panel right |
| [infamy.md](infamy.md) | Guild infamy level |
| [constabulary.md](constabulary.md) | The constabulary: works like a rival guild without territory (owner statement, docs only) |
| [rival-ai.md](rival-ai.md) | Rival goals (Territory, Domination, Income, Influence), the Income strategy, rival gold and income (docs only) |
| [victory-and-rivals.md](victory-and-rivals.md) | Rival guilds, win and lose conditions |
| [new-game.md](new-game.md) | Random New Game: four-guild start, headquarters, intel visibility |

These are skeletons: owner statements plus TBD. Do not create feature files for systems the owner has not specified.

## Conventions

- File name: lowercase, hyphenated, one system per file (e.g. `<system-name>.md`).
- Start from [`_template.md`](_template.md).
- Each file carries a `**Status:**` line (Draft, Agreed, Implemented).
- Each file lists the `REQ-xxx` entries it satisfies.
- Update the feature file before changing the code it describes.
