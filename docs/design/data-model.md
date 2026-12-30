# Data Model

TBD. Entities are defined once the game design exists.

## Entities

TBD, except the district geometry file below.

### District geometry file (chosen, owner may change)

District polygons are data, not code. Chosen format: one JSON file per map, all in `game/data/maps/` (owner 2026-12-29: maps will be static and selectable at New Game). The file name without `.json` is the **map id** and the optional top-level `"name"` is its display name (the id when absent); `MapCatalogue` (Core) lists the files and loads a map by id, so a new map is added by dropping a file in the folder (every file must pass the map validity unit tests: valid polygons, no overlaps, at least 20 districts, unique ids). The current and only file, `game/data/maps/old_city.json` (id `old_city`, name "Old City"; before 2026-12-29 `game/data/mock_city_districts.json`), is **MOCK**: 28 placeholder districts (since 2026-12-28; before that the 11 districts of the approved mockups) on a 1000 x 1100 map, generated reproducibly by `docs/mockups/gen_city.py` (seed 2812: Voronoi cells of spread seed points, shared borders bent identically on both sides, one polygon orientation). The 11 original district ids were kept. `docs/mockups/gen.py` still builds the old 11-district mockup picture `map.svg.html`. Names, types and shapes are placeholders, not a real city and not game content. The file also carries `"mock": true` and a note saying so.

```json
{
  "mock": true,
  "name": "Old City",
  "note": "free text",
  "width": 360,
  "height": 340,
  "districts": [
    {
      "id": "market_square",
      "name": "Market Square",
      "shortName": "Market",
      "type": "Market",
      "label": [230, 143],
      "polygon": [[226.0, 54.2], [281.3, 54.1], [271.5, 137.0]]
    }
  ]
}
```

| Field | Meaning |
|---|---|
| `name` (top level, optional) | Display name of the map in the New Game map list. The file name is the id |
| `width`, `height` | Size of the map coordinate space. The view fits this into the map area, uniformly scaled and centred (no pan or zoom). |
| `id` | Unique, stable text id. Game state and mock state key on it. |
| `name` | Display name, shown in the action pane. |
| `shortName` | Optional; the label drawn on the map. Falls back to `name`. |
| `type` | District type as free text, shown as the type tag. The set of types is not decided (owner statements name market, temple district, slums, docks; see `docs/features/section-types-and-yields.md`). |
| `label` | `[x, y]` where the label is centred, in map space. |
| `polygon` | At least 3 `[x, y]` points in map space, in order around the border. Concave shapes are allowed; the polygon must not cross itself. |

Rules and code: `src/AdventurersGuild.Core/CityMap.cs` (`District`, `CityMap`, `MapFit`). `CityMap.FromJson` validates the file and throws `FormatException` on missing fields, fewer than 3 points or duplicate ids.

- **Hit test.** `District.Contains(x, y)` uses the even-odd rule and counts the border as inside. `CityMap.HitTest(x, y)` returns the first district in file order that contains the point, so a tap exactly on a border shared by two districts selects the one listed first (deterministic, chosen).
- Whether "district" and "section" are the same thing is an owner open question; the file and code say "district".
- Per-district state (owner, control, intel, last known age, missions, bonus) is **not** in this file. Until real game state exists it is MOCK, in `game/scripts/mock/MockData.cs`.

### Character identity (chosen, owner may change)

Whatever else a character becomes (stats, skills: TBD), its identity is plain data so a later save can store it:

| Field | Meaning |
|---|---|
| `name` | Display name, "First Surname" built from the first name and surname lists (MOCK: `game/data/mock_character_names.json`, format `{"mock": true, "note": "...", "firstNames": [...], "surnames": [...]}`) |
| `portraitId` | Integer 1 to 54. 1 is `game/assets/portraits/portrait_01.png`; the id stays valid if files are added at the end |

Code: `CharacterIdentity`, `CharacterNamePool` and `CharacterGenerator` in `src/AdventurersGuild.Core/CharacterGenerator.cs`; `HireCandidate.PortraitId` and the MOCK `Character.PortraitId`. The earlier MOCK field `PortraitIndex` (0 to 5, picked a colour) was replaced.

### Character progression (chosen, owner may change)

Owner-stated: a character has a level, running counts of missions attempted and successfully completed, and skills of up to three levels. The field names, types and the pending-level-ups field are chosen. Built as `CharacterProgression` in `src/AdventurersGuild.Core/Progression.cs` (not saved anywhere yet); the table names the concepts, the C# properties are `Level`, `MissionsAttempted`, `MissionsSucceeded`, `SuccessesSinceLevelUp`, `PendingLevelUps`, `SkillLevels`. Stats (`AbilityScores`) are static after generation (owner, 2026-12-28).

| Field | Meaning |
|---|---|
| `level` | Integer, at least 1. Characters start at 1 (chosen). No maximum (chosen) |
| `missionsAttempted` | Running count, integer, 0 or more. No source until mission resolution exists |
| `successesSinceLevelUp` | Successful missions counted towards the next level, restarts at 0 on each level-up (chosen) |
| `missionsSucceeded` | Running count of missions successfully completed, integer, 0 or more. Level-ups follow the thresholds in `docs/features/characters.md` (counted since the previous level-up, chosen) |
| `pendingLevelUps` | Levels earned whose skill level has not been taken yet, integer, 0 or more. Greater than 0 shows the green arrow button (chosen) |
| `skills` | Map from skill id to skill level, integer 0 to 3. A missing skill is 0. The 24 skills and their stat basis are in `docs/features/characters.md` (chosen: keys are the skill names exactly as in `src/AdventurersGuild.Core/Data/skills.json`, for example `Combat: Melee Weapons`; the 24 skills and their stat are data in that file) |

Stat requirement for skill level 1, 2, 3: 10, 13, 16 in the skill's stat (owner). Levels are taken in order (owner), so a saved value of 2 implies level 1 was held.

### Missions, active missions and character status (chosen, owner may change)

Owner-stated (2026-12-28, verbatim in [missions.md](../features/missions.md)): a mission has requirements about character assignments as (skill, minimum level) pairs, a time to complete counted on the game clock, and assigned characters are busy for its duration. Field names and shapes below are chosen. All concrete values are MOCK or TBD.

| Entity / field | Meaning |
|---|---|
| Mission definition | Data, not code: `id`, `name`, `requirements` (list of `{skill, minLevel}`, may be empty), `durationDays` (game days; TBD, MOCK values only), plus team size and outcome tables whose contents are TBD |
| `requirements[].skill` | A skill name from the 24-skill list in `docs/features/characters.md`, as in `Data/skills.json` |
| `requirements[].minLevel` | Integer 1 to 3. A requirement is covered when one assigned character holds the skill at this level or higher. Levels are never added across characters (owner) |
| Active mission | `missionId`, `districtId`, assigned character ids, start date and finish date in game time ([game-clock.md](../features/game-clock.md)). When the finish date passes, the success roll is made (formula TBD) |
| Character status | One of `available`, `busy`, `imprisoned`, `wounded`. `busy` while on an active mission, with the active mission id; a busy character cannot be assigned elsewhere (owner). How long `imprisoned` and `wounded` last is TBD |

The UI now shows these statuses from the Core mission logic (Guild screen and mission dialog; 2026-12-28). Nothing here is saved yet.

#### Built as Core logic (2026-12-28; all values MOCK, field names chosen, owner may change)

Code: `Missions.cs` (`MissionDef`, `SkillRequirement`, `FailureOption`, `MissionCatalogue`, `CharacterStatus`, `MissionAgent`), `MissionCoverage.cs`, `MissionRunner.cs`, data in `src/AdventurersGuild.Core/Data/mock_missions.json` (embedded, loaded by `MissionCatalogue.Default`). No Godot dependency.

Mission data file (every number is MOCK; the file says so in its `note`):

```json
{
  "mock": true, "note": "...",
  "settings": { "woundedDays": 30, "imprisonedDays": 50, "controlLossAmount": 5,
                "extraAgentChanceBonus": 0.05, "maxSuccessChance": 0.95 },
  "missions": [
    { "id": "heist", "name": "Heist", "districtTypes": ["Museum", "Noble"],
      "requirements": [ { "skill": "Lockpicking", "minLevel": 2 }, { "skill": "Intimidation", "minLevel": 1 } ],
      "teamMin": 2, "teamMax": 4, "durationDays": 30, "successChance": 0.40, "rewardGold": 500,
      "failureTable": [ { "kind": "Imprisoned", "weight": 4 }, { "kind": "Wounded", "weight": 2 }, { "kind": "ControlLoss", "weight": 2 } ] }
  ]
}
```

| Field | Meaning |
|---|---|
| `minControl`, `minIntel`, `lockedReason` | Optional, MOCK. The player's control or intel in the district needed to start the mission, or a reason that keeps it always locked (see World state) |
| `districtTypes` | District types (as in `old_city.json`) the mission may run in; empty means any. MOCK |
| `requirements` | List of `{skill, minLevel}`; skill names must exist in `skills.json`; `minLevel` 1 to 3; may be empty |
| `teamMin`, `teamMax` | Team size limits, `1 <= teamMin <= teamMax`. MOCK |
| `durationDays` | Game days (at least 1). MOCK; 10 to 30 at present (table in [missions.md](../features/missions.md)) |
| `successChance` | 0 to 1. MOCK. Extra characters beyond `teamMin` add `settings.extraAgentChanceBonus` each, capped at `settings.maxSuccessChance` (a mission whose own chance is above the cap is not lowered). Control, intel and infamy do NOT enter the chance yet (formula TBD) |
| `rewardGold` | Gold added to the guild on success. MOCK; extras do not change it |
| `failureTable` | Weighted `Imprisoned`, `Wounded`, `ControlLoss`; exactly one is picked per failure. Empty or all-zero means no consequence |
| `settings.woundedDays`, `imprisonedDays` | Game days until a wounded or imprisoned character is Available again. MOCK; how imprisoned characters are freed is TBD (they simply recover) |
| `settings.controlLossAmount` | Control lost in the district on a `ControlLoss`. MOCK |

The 17 owner mission names are all in the file. MOCK requirements: Heist = Lockpicking 2 and Intimidation 1 (the owner's bank-heist EXAMPLE), Pickpocket = Thievery 1, Assassinate Official = Poisons 1 and Stealth 2, Gather Intel = Gather Information 1, and so on; Purchase Contraband and Patrol have none.

**Character status** (`CharacterStatus`): `Available`, `Busy` (with the mission id), `Wounded` and `Imprisoned` (each with an `Until` game date). Only Available characters may be assigned; the runner returns Wounded and Imprisoned characters to Available on the day the clock reaches `Until`.

**Coverage** (`MissionCoverage.Evaluate`): per requirement, the list of assigned characters who hold the skill at the level or more (never added up across characters; one character may cover several). `CanStart` needs every requirement covered, `teamMin <= team <= teamMax` and everyone Available; `Problems` gives the reasons. `Contributions` maps each roster character to the requirements they could cover alone (for the dialog).

**Runner** (`MissionRunner`): `Start(mission, team, district, today)` validates (district type, no duplicate character, coverage, size, availability), marks the team Busy and records `finish = today + durationDays`. `Advance(date)` (hooked to `GameClock.DayAdvanced` with `Attach`) first frees recovered characters, then resolves every mission with `finish <= date` in start order. Rolls from the injected `Random`: `NextDouble() < chance` is success; on failure `NextDouble()` picks the weighted consequence and, for Wounded or Imprisoned, `Next(teamSize)` picks ONE victim. Success: gold credited to the `GuildState` (the runner holds no gold; see "Guild state" below), attempt and success counted for every participant through `CharacterProgression.RecordMission` (so a pending level-up appears at the thresholds). Failure: attempt counted. Result record `MissionResult` (success, chance, roll, gold, failure kind, control lost, per-character outcome, level-up gained, summary text). Control lost is accumulated per district (`ControlLost(districtId)`); the caller applies it.

Recruit generation: a new recruit has level 1 and ONE random skill at level 1 among those whose stat is at least 10 (`HireGenerator`, tested over 300 seeds). When no stat reaches 10 no skill is legal and the recruit has no skill (chosen: never an illegal skill; the random stat ranges make this rare). Stats are never changed after generation.

### Guild state (chosen, owner may change; built as Core logic 2026-12-29)

Owner-stated (verbatim in [guild-finances.md](../features/guild-finances.md)): the gold is an actual value, hiring decreases it, wages are deducted at month end, random characters are dropped when it cannot cover everyone. Field names and shapes below are chosen. Code: `GuildState.cs`, `MonthEnd.cs` in `src/AdventurersGuild.Core`; no Godot dependency. Nothing is saved yet.

| Entity / field | Meaning |
|---|---|
| `GuildState.Gold` | Int, never negative. Starts at the MOCK 1,240 (`MockData.Gold`); hire fees and wages reduce it, mission rewards raise it |
| `GuildState.Roster` | List of `GuildMember`, in the order they joined |
| `GuildMember` | `Id`, `Name`, `Role`, `PortraitId`, ability scores, `MonthlyWage` and a `MissionAgent` (status and progression, see above). Wage and scores come from the hire candidate (MOCK values) |
| `GuildState.TotalMonthlyWages` | Sum of `MonthlyWage` over the whole roster, whatever the status |
| `GuildState.IsDissolved` / `Dissolved` | True once a removal leaves the roster empty (never before any change, never reverts); the event fires once. The GameOver state: `TimeState.Lock()`, runner discards missions, no month end, hiring refused (2026-12-29, REQ-019) |
| `HireResult` | `Hired`, `NotEnoughGold` with `Shortfall` (fee minus gold), or `GameOver` (guild dissolved); and the new member |
| `MonthEndResult` | `Month`, `Year` (the month paid for), `TotalDue` (before dropping), `Dropped` (members, in drop order), `TotalPaid`, `GoldBefore`, `GoldAfter`, `RosterEmpty` |

`MissionRunner` holds no gold: it credits rewards to the `GuildState` it is given. In the game, `MockData.Guild` holds the `GuildState`, `MockData.Characters` are UI views of its roster, and `MissionPlay.Begin` wires `MonthEnd` to the clock.

### World state (chosen, owner may change; built as Core logic 2026-12-29)

Owner-stated (verbatim in [new-game.md](../features/new-game.md)): a New Game starts every guild with four level 1 characters, one territory and one holding (the headquarters); a level of intel is needed to know whether a rival controls a district. Everything below is chosen and every number is MOCK. Code: `WorldState.cs`, `NewGameGenerator.cs`, `MissionAvailability.cs` in `src/AdventurersGuild.Core`; tests `WorldTests.cs`.

| Entity / field | Meaning |
|---|---|
| `WorldSettings` | `ControlThreshold` (MOCK 50), `ControlMax` (MOCK 100), `IntelMax` (the pip count, MOCK 6), `IntelToKnowOwner` (chosen 1). Supplied by the caller; Core holds no defaults (MOCK values in `MockData`) |
| `WorldState` | The `CityMap` (district list: id, name, type; from `old_city.json`), `Seed`, `Today`, `Guilds` and the `Player` among them |
| `GuildRecord` | `Id`, `Name`, `ColorId` (hex colour), `IsPlayer`, `Characters` (`GuildMember`s; the live roster for the player), `Territories` (district ids), `Holdings`. The player's record carries a `GuildState` (gold); a rival has none (rival gold is not modelled) |
| `Holding` | `Id`, `Kind` (only `Headquarters`), `Name` (`Headquarters`), `DistrictId` |
| Control | Per guild per district, 0..`ControlMax`; `ControlOf(guildId, districtId)`. Absent means 0 |
| Intel | The player's intel per district (the contacts and network the guild has grown there, owner 2026-12-29), 0..`IntelMax`; `IntelOf(districtId)`. Raised by 1 per successful Gather Intel (`RaiseIntel`), lowered by `LowerIntel` (not called yet), no decay |
| `DistrictSnapshot` | Owner guild id (or null), control and `TakenOn` (game date); taken when intel first reaches the revealing level, refreshed on `DayAdvanced` (`WorldState.Attach(clock)`) while intel is at that level or more |
| `WorldState.VisibleDistrictInfo(world, district)` | Pure. `DistrictVisibility.Known(OwnerGuildId, Control, AgeDays)` for your own territory (live, age 0) and for a district with intel at the revealing level and a snapshot (age in days since the snapshot); otherwise `Unknown` |
| `NewGameSettings` | The player's New Game choices (owner statement 2026-12-29, later): `EnemyGuildCount` (MOCK default 3, range 1 to 5), `MapId` (default: the catalogue's default map), `StartingGold` (1,240; 0 to 10,000), `StartingRecruits` (4; 1 to 8; per guild, every guild), `Seed`. `Default(content, seed)`, `RandomSeed()`, `Problems(content)` (reasons it is refused), `Clamped(content)` (forced into range), `MaxEnemiesFor(content, mapId)` |
| `NewGameContent` | What the generator draws from besides the choices: the `MapCatalogue`, world settings, the guild definitions (player first, then the rivals in the order used; at least five rivals for the full range), the `HirePool` (names, roles, stat range, skill catalogue), starting control (MOCK 60), extra hire count and sources. Supplied by the caller (MOCK in `MockData`) |
| `NewGameGenerator(settings, content).Generate()` | Throws `ArgumentException` with the reasons for invalid settings. Returns `NewGame(World, Hires)`: the player plus the first `EnemyGuildCount` rivals, each with `StartingRecruits` characters, the player's gold `StartingGold`, on map `MapId`. Draw order from one `Random(Seed)`: shuffle the districts (guild i gets the i-th), characters per guild through `HireGenerator` (one legal level 1 skill; redrawn when none is legal), then the fresh hire candidates. Same settings, same world |
| `MapCatalogue` / `MapInfo` | Static maps by id: built from `(id, json)` pairs or `FromDirectory`; `Maps` (id, display name, id order), `DefaultMapId` (first id), `Contains`, `Load(id)`. Throws `FormatException` for an empty or duplicate id, an invalid map or an empty catalogue |
| `SeedText.ToSeed(text)` | Seed box text to number: blank is null (use the seed shown), digits (fitting an int) are that number, anything else is `Hash` (FNV-1a over the UTF-8 text, non-negative) |
| `WorldState.LowerIntel(districtId, amount)` | Lowers the player's intel in a district, floor 0, returns the new level; negative amount refused. For the future rival missions (owner: enemy guilds can lower your intel); nothing calls it yet. Snapshots are kept |
| `MissionAvailability.For(catalogue, district, control, intel)` | The `MissionOffer`s of a district: every mission whose `districtTypes` allow the district type, with `Locked` and the requirement text from the MOCK `minControl`, `minIntel` and `lockedReason` fields of `mock_missions.json` |
| `MissionRunner.World` | When set, a successful Gather Intel (`gather_intel`) raises the player's intel in its district by 1 and a control loss lowers the player's control there |

In the game, `MissionPlay.World` holds the world (MOCK seed `MockData.WorldSeed` until the wiring card) and `MissionPlay.ViewOf(district)` builds what the map and action pane draw. The old per-district MOCK table, the MOCK buildings and the inventory data are removed from `MockData`.

## Persistence and Save Format

TBD
