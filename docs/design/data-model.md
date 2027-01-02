# Data Model

TBD. Entities are defined once the game design exists.

## Entities

TBD, except the district geometry file below.

### District geometry file (chosen, owner may change)

> **City files (2026-12-29).** This file format is now the **city file** format, documented field by field in [../city-files.md](../city-files.md) (JSON Schema: [../city-file.schema.json](../city-file.schema.json)). It gained `formatVersion` (1), `id`, optional `author` and `notes` (the former free text `note` became `notes`), and a strict loader and writer in Core (`CityFile`, all problems reported with district id and JSON path). The sections below describe the geometry and are still correct; where they differ from city-files.md, city-files.md wins (for example the minimum is 8 districts for any city; the 20-district check below applies to the built-in maps only). Custom cities are read from `user://maps/`. District types are listed in `game/data/district_types.json`. The monthly district rewards are not in the file (`Data/district_rewards.json`, keyed by district id).

District polygons are data, not code. Chosen format: one JSON file per map, all in `game/data/maps/` (owner 2026-12-29: maps will be static and selectable at New Game). The file name without `.json` is the **map id** and the optional top-level `"name"` is its display name (the id when absent); `MapCatalogue` (Core) lists the files and loads a map by id, so a new map is added by dropping a file in the folder (every file must pass the map validity unit tests: valid polygons, no overlaps, at least 20 districts, unique ids). The current and only file is `game/data/maps/tor_caelis.json` (id `tor_caelis`, name "Tor-Caelis", owner statement 2026-12-29: "City name shall be Tor-Caelis"; it replaced `old_city.json`, which before that replaced `game/data/mock_city_districts.json`). It holds the owner-confirmed **35 districts** ([districts.md](../features/districts.md)) on a 1400 x 1000 map, laid out from the owner's sketch (`docs/mockups/city-map-sketch.jpg`) and the layout statements in [city-map.md](../features/city-map.md), generated reproducibly by `docs/mockups/gen_city_map.py` (seed 2935, standard library only; see "How the file is generated"). Geometry, types and elevation hints are **MOCK**; names and flavor text are the owner's. The file carries `"mock": true` and a note saying so. The 28-district mock (and the 11-district mockup map before it) is gone; the removed ids are listed in the CHANGELOG entry of 2026-12-29 ("The 35-district Tor-Caelis map").

```json
{
  "formatVersion": 1,
  "id": "tor_caelis",
  "name": "Tor-Caelis",
  "author": "optional",
  "notes": "free text",
  "mock": true,
  "width": 1490,
  "height": 1180,
  "sea": [ [[505.0, 0.0], [505.0, 90.0], [492.6, 115.6], "...", [170.0, 1090.0], [170.0, 1180.0], [0.0, 1180.0], [0.0, 0.0]] ],
  "river": { "width": 16, "points": [[942.6, 0.0], [942.6, 90.0], "...", [675.6, 516.5]] },
  "walls": [ { "id": "city_wall", "points": [[505.0, 90.0], "...", [170.0, 1090.0]] } ],
  "gates": [ { "id": "north_gate", "name": "North Gate", "districtId": "north_gate", "point": [655.0, 90.0] } ],
  "markers": [ { "kind": "bridge", "name": "Bridge", "districtId": "bridge", "point": [791.4, 309.0] } ],
  "cliffs": [ [[170.0, 1000.0], "..."] ],
  "districts": [
    {
      "id": "market",
      "name": "Market",
      "shortName": "Market",
      "type": "Market",
      "elevation": 40,
      "label": [1000, 640],
      "flavor": "Market district is the bustling central marketplace. ...",
      "polygon": [[950.0, 560.0], [1010.5, 570.2], [1004.0, 700.0]]
    }
  ]
}
```

Per district:

| Field | Meaning |
|---|---|
| `id` | Unique, stable text id: the snake_case of the name (apostrophes dropped: `potters_rise`, `travellers_hearth`, `smugglers_shore`, `the_heights`). Game state and mock state key on it |
| `name` | The owner's name of the district, shown in the action pane |
| `shortName` | Label drawn on the map, at most 12 characters; falls back to `name` |
| `type` | District type as free text, MOCK and chosen (below). Drives the mission catalogue's `districtTypes` |
| `label` | `[x, y]` where the label is centred, in map space; always inside the polygon |
| `polygon` | At least 3 `[x, y]` points in map space, in order around the border, one orientation for every district (positive signed area in y-down coordinates). Concave shapes are allowed; the polygon must not cross itself. Neighbours use identical points along a shared border |
| `flavor` | The owner's in-world description of the district, copied from the "Flavor text" lines of [districts.md](../features/districts.md) (owner words; one designer aside removed for Ironhold). **Empty string** where the owner has not described the district (North Gate, Main Gate, South Gate, Docks, Artisans District, Smiths, Potters' Rise): the UI shows nothing for it; no text is invented. Optional in the file (absent = empty) |
| `elevation` | Optional relative height hint, 0 to 100, MOCK (chosen). Only where the owner described heights: The Heights 90, Big Hill 70, Citadel 60 (rocky outcrop), North Lighthouse 55 (tall cliffs), Watch Cliffs 55, Main Gate 10 (low pass), The Brambles 8 (low and flat), Basin 5 (low). Decoration: no rule uses it |

Map level:

| Field | Meaning |
|---|---|
| `name` (optional) | Display name of the map in the New Game map list. The file name is the id |
| `width`, `height` | Size of the map coordinate space. The view fits this into the map area (letterboxed at zoom 1, with pan and zoom) |
| `sea` | Polygons (lists of `[x, y]`) of open water: the west and south-west coast only (from the north edge to the south edge, closed over the south-west and north-west corners). **There is no sea in the south-east** (owner 2026-12-30). Inside the wall the districts and the sea tile the land; the land **outside the wall** (the land margin on the north, east and south and the south-east beyond the wall) is open ground: it is in no district and no sea polygon and cannot be selected. The coast is the sea polygons' edges that are not on the map frame |
| `river` | `{ "width": w, "points": [...] }`: the centre line from the north edge (first point `y = 0`, then straight down through the land margin to the wall) to the sea (last point on a sea polygon). It is built from the shared borders between the north-west bank (Washer District, Bridge) and the south-east bank (South Shore, Warehouse, Potters' Rise), so Washer District, South Shore, Bridge and Warehouse each have an edge on it. The river is drawn **on top of** those borders; no district is cut by it |
| `walls` | City wall polylines `{ "id", "points" }`. The built-in city has one, `city_wall`: continuous from the coast in the north (`[505, 90]`) along the north, east, south-east (the border of The Stretch, Commons and the Slums) and south sides to the coast in the south (`[170, 1090]`). It is the outer border of the districts on those sides (no district goes beyond it) and lies **90 map units** (chosen, owner may change; at least 80) inside the north, east and south map edges. The walls moved outward once (Oerwall lay outside the old wall); only the current wall is drawn |
| `gates` | `{ "id", "name", "districtId", "point" }`: North Gate (north wall), Main Gate (east wall, in a low pass), South Gate (south wall). The point lies on the wall, on the border of the district that contains the gate (the wall is the district's outer border) (the owner: the gates are neighbourhoods containing city gates) |
| `markers` | `{ "kind", "name", "districtId", "point" }`: `bridge` (on the river, on the border of Bridge) and `lighthouse` (at the tip of North Lighthouse) |
| `cliffs` | Polylines along the west and south-west coast (the coast edges of North Lighthouse, Mist View and Watch Cliffs, and of Smugglers' Shore and The Brambles). Hints for drawing cliffs |

`sea`, `river`, `walls`, `gates`, `markers` and `cliffs` are **decoration with no gameplay effect** (owner: the river "doesn't really effect gameplay, but makes the map more immersive"). They are optional in the file; Core reads them into `CityMap.Decoration` (`MapDecoration`) and the flat renderer ignores them. `CoastalMapRenderer` draws them and the action pane shows `flavor` on selection (card "Coastal city map rendering and district flavor text", [city-map.md](../features/city-map.md) "How the map is drawn").

Rules and code: `src/AdventurersGuild.Core/CityMap.cs` (`District`, `CityMap`, `MapDecoration`, `MapFit`). `CityMap.FromJson` validates the file and throws `FormatException` on missing fields, fewer than 3 points or duplicate ids.

- **Hit test.** `District.Contains(x, y)` uses the even-odd rule and counts the border as inside. `CityMap.HitTest(x, y)` returns the first district in file order that contains the point, so a tap exactly on a border shared by two districts selects the one listed first (deterministic, chosen). A point in the sea belongs to no district (null: a tap on the sea selects nothing).
- Whether "district" and "section" are the same thing is an owner open question; the file and code say "district".
- Per-district state (owner, control, intel, last known age, missions, bonus) is **not** in this file. Until real game state exists it is MOCK, in `game/scripts/mock/MockData.cs`.

**District types (MOCK, chosen, owner may change).** The owner gave no types; these are placeholders that make the mission catalogue's `districtTypes` work. Gate: North Gate, Main Gate, South Gate. Residential: Northreach, Mist View, Bridge, South Shore, Big Hill, The Heights, Basin, Oerwall, The Stretch, The Brambles. Craft: Washer District, Potters' Rise, Artisans District, Smiths. Coast: North Lighthouse, Marina, Smugglers' Shore. Military: Watch Cliffs, Ironhold. Warehouses: Warehouse. Docks: Docks. Market: Market. BlackMarket: Off Market. Park: Commons. Inns: Traveller's Hearth. Civic: Citadel. Slums: Slums. Temple: Temple. Academy: Academy. **Noble: Pearl (the wealthiest district), Old Guard (administrative elites and military leaders) and Moonstone (many clerics and well-to-do people).** The mission catalogue lists Burglary and Assassinate Official for `Noble` only and Heist for `Museum` or `Noble`: the map has three Noble districts so each of those missions is offered somewhere (Heist through Noble; there is no Museum district, the Academy and Temple are not Museums). Off Market has the type `BlackMarket` (2026-12-30; owner: the run-down seedy area with black market stuff, versus the standard bustling Market). Since 2026-12-30 most missions carry a type list (owner: only the missions allowed for the district are listed); the full table with what is owner-stated and what is chosen is in [missions.md](../features/missions.md). The missions with an empty `districtTypes` (Gather Intel, Patrol, Bribe Guards, Scry, Root Out Enemy Holding, Call in Hit, Tail Agent) run anywhere, so every district lists at least Gather Intel, Patrol and Bribe Guards.

**How the file is generated** (`docs/mockups/gen_city_map.py`, deterministic, standard library only; run from the repo root, `python3 docs/mockups/gen_city_map.py`; `--check` compares with the committed file):

1. 35 hand-authored **site points** (one per district, in sketch pixels, converted to map units), placed from the owner's sketch and kept consistent with the layout statements.
2. A hand-authored **land outline** (the west and south-west coast, in sketch pixels) with seeded midpoint jitter; on the north, east, south-east and south the outline is the **city wall** (the old south-east coast line, now a nearly straight wall). Only the west and south-west is sea.
3. **Cells**: the land is cut into triangles; each triangle is clipped by the half-plane closer to a site than to every other site (convex, so connected), and the pieces of one district are merged again. This gives the Voronoi cells of the sites restricted to the land (concave where the coast bends). The same bisector lines serve both neighbours and vertices are snapped together: no gaps and no overlaps.
4. **Irregular borders**: every interior border longer than 55 units gets two sideways-bent points, identical for both neighbours, so cells are building-like, not a grid, and some are concave.
5. The **river** follows actual shared borders (above); the wall is the land outline's landward boundary; gates are points on it; markers and cliffs are derived from the coast and the districts. **Land margin:** the script builds the city inside its wall in a local 1400 x 1000 frame, then moves everything down by `LAND_MARGIN` (90) and enlarges the canvas (1490 x 1180), so the wall is 90 from the north, east and south edges; the sea and the river run on to the map edge. The script asserts the owner's adjacency statements before writing the file; the same statements are unit tested (`CityMapLayoutTests`).
6. District **flavor** is read from `docs/features/districts.md`, never written in the script.

### Character identity (chosen, owner may change)

Whatever else a character becomes (stats, skills: TBD), its identity is plain data so a later save can store it:

| Field | Meaning |
|---|---|
| `name` | Display name, "First Surname" built from a first name and a surname (MOCK: `game/data/mock_character_names.json`, format `{"mock": true, "note": "...", "maleFirstNames": [...], "femaleFirstNames": [...], "surnames": [...]}`; the first name comes from the list matching the portrait's gender, the surnames are one shared list; a missing or empty list is an error) |
| `portraitId` | Integer 1 to 54. 1 is `game/assets/portraits/portrait_01.png`; the id stays valid if files are added at the end |

**Portrait gender (chosen, owner may change; owner statement 2027-01-01 in [characters.md](../features/characters.md)).** Not a character field: the gender is **derived from the portrait** and is not stored on the character, so a corrected data file re-genders future characters only. `game/data/portrait_gender.json` has the shape `{"note": "...", "gender": {"1": "F", ..., "54": "M"}}`: each portrait id 1 to 54 maps to `M` or `F` (ids 1-27 female, 28-54 male, owner statement 2027-01-01; a portrait with no entry or another value is an error). Code: `PortraitGenderTable` and the enum `CharacterGender` (`Male`, `Female`) in `src/AdventurersGuild.Core/CharacterGenerator.cs`; `CharacterIdentity.Gender` is the gender the generator used.

Code: `CharacterIdentity`, `CharacterNamePool` and `CharacterGenerator` in `src/AdventurersGuild.Core/CharacterGenerator.cs`; `HireCandidate.PortraitId` and the MOCK `Character.PortraitId`. The earlier MOCK field `PortraitIndex` (0 to 5, picked a colour) was replaced.

### Character progression (chosen, owner may change)

Owner-stated: a character has a level, running counts of missions attempted and successfully completed, and skills of up to three levels. The field names, types and the pending-level-ups field are chosen. Built as `CharacterProgression` in `src/AdventurersGuild.Core/Progression.cs` (not saved anywhere yet); the table names the concepts, the C# properties are `Level`, `MissionsAttempted`, `MissionsSucceeded`, `SuccessesSinceLevelUp`, `PendingLevelUps`, `SkillLevels`. Stats (`AbilityScores`) are static after generation (owner, 2026-12-28).

| Field | Meaning |
|---|---|
| `level` | Integer, at least 1. Characters start at 1 (chosen). No maximum (chosen) |
| `missionsAttempted` | Running count, integer, 0 or more. No source until mission resolution exists |
| `experienceSinceLevelUp` | Decimal (`System.Decimal`, never floating point), 0 or more and below the threshold of the current level. Experience points counted towards the next level; the excess over a threshold carries over, so 1.5 points at a threshold of 1 gives a level and keeps 0.5 (chosen; replaces `successesSinceLevelUp`, 2027-01-01). Shares are rounded up to two decimals |
| `missionsSucceeded` | Running count of missions successfully completed, integer, 0 or more; a character who took part in a successful mission counts it once whatever their share. Level-ups follow the thresholds in `docs/features/characters.md` (1, 2, 3, 5, 8, 13, 21, 34, 55, 55; now experience points since the previous level-up, chosen) |
| `pendingLevelUps` | Levels earned whose skill level has not been taken yet, integer, 0 or more. Greater than 0 shows the green arrow button (chosen) |
| `skills` | Map from skill id to skill level, integer 0 to 3. A missing skill is 0. The 24 skills and their stat basis are in `docs/features/characters.md` (chosen: keys are the skill names exactly as in `src/AdventurersGuild.Core/Data/skills.json`, for example `Combat: Melee Weapons`; the 24 skills and their stat are data in that file) |

Stat requirement for skill level 1, 2, 3: 10, 13, 16 in the skill's stat (owner). Levels are taken in order (owner), so a saved value of 2 implies level 1 was held.

Experience data (2027-01-01, chosen, owner may change; see [character-progression.md](../features/character-progression.md)):

| Item | Meaning |
|---|---|
| Mission XP value | Not stored. Computed from the mission definition: distinct required skills + (minLevel - 1 summed over required skills) + max(0, `teamMin` - distinct required skills). Optional skills never count. `ExperienceRules.MissionPoints` |
| Participant share | Not stored on the mission. On success: value / participants (all characters sent, extras included), rounded up to 2 decimals (`ExperienceRules.Share`); recorded in the result (`ParticipantResult.Experience`, `LevelUps`; `MissionResult.ExperienceValue`) and added to the character's `experienceSinceLevelUp` |
| Level-up fee | `Data/progression.json`: `{"levelUpGold": 20}`, gold per skill level taken, charged on Save (player) or at month end (rival). `ProgressionSettings` |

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

Code: `Missions.cs` (`MissionDef`, `SkillRequirement`, `FailureOutcome`, `FailureBand`, `MissionCatalogue`, `CharacterStatus`, `MissionAgent`), `MissionChance.cs` (the success chance), `MissionCoverage.cs`, `MissionRunner.cs`, `MissionAvailability.cs`, data in `src/AdventurersGuild.Core/Data/mock_missions.json` (embedded, loaded by `MissionCatalogue.Default`). No Godot dependency.

Mission data file (every number is MOCK; the file says so in its `note`):

```json
{
  "mock": true, "note": "...",
  "settings": { "woundedDays": 30, "imprisonedDays": 50, "controlLossAmount": 5, "infamyPerPoint": 2, "intelPerLevel": 4 },
  "missions": [
    { "id": "heist", "stealthy": true, "name": "Heist", "districtTypes": ["Museum", "Noble"], "districtIds": [], "excludeDistrictIds": [],
      "requirements": [ { "skill": "Lockpicking", "minLevel": 2 }, { "skill": "Intimidation", "minLevel": 1 } ],
      "optionalSkills": ["Acrobatics", "Disguise"], "teamMin": 2, "durationDays": 30, "baseChance": 50, "rewardGold": 500, "cost": 0,
      "failureBands": [ { "outcome": "CharacterKilled", "upTo": 5 }, { "outcome": "CharacterCaptured", "upTo": 25 }, { "outcome": "CharacterWounded", "upTo": 40 },
                        { "outcome": "FightBrokeOut", "upTo": 55 }, { "outcome": "CloseCall", "upTo": 75 }, { "outcome": "CleanGetaway", "upTo": 100 } ] }
  ]
}
```

| Field | Meaning |
|---|---|
| `minControl`, `minIntel`, `lockedReason` | Optional, MOCK. The player's control or intel in the district needed to start the mission, or a reason that keeps it always locked (see World state) |
| `districtTypes` | District types (as in `tor_caelis.json`, see "District types" above) the mission may run in and is listed in; empty means any (the anywhere missions). MOCK except the owner-stated rows in [missions.md](../features/missions.md) |
| `requirements` | List of `{skill, minLevel}`; skill names must exist in `skills.json`; `minLevel` 1 to 3; may be empty |
| `teamMin` | At least 1: the characters the mission needs. The largest team is `teamMin` + 3 by rule (`MissionDef.TeamMax` is computed; the old `teamMax` field is gone). MOCK values |
| `durationDays` | Game days (at least 1). MOCK; 10 to 30 at present (table in [missions.md](../features/missions.md)) |
| `baseChance`, `optionalSkills`, `cost`, `producesHolding`, `failureBands`, `districtIds`, `excludeDistrictIds` | The 2026-12-30 resolution fields, see "Mission resolution data" below. They replace `successChance`, `failureTable`, `teamMax`, `settings.extraAgentChanceBonus` and `settings.maxSuccessChance`, which no longer exist. Control does NOT enter the chance (open question 1n); infamy and intel do, on stealthy missions only (`stealthy`, `settings.infamyPerPoint`, `settings.intelPerLevel`, below) |
| `rewardGold` | Gold added to the guild on success. MOCK; extras do not change it |
| `settings.woundedDays`, `imprisonedDays` | Game days until a wounded or imprisoned character is Available again. MOCK; how imprisoned characters are freed is TBD (they simply recover) |
| `settings.controlLossAmount` | Control lost in the district on a `FightBrokeOut`. MOCK |
| `stealthy` | REQUIRED on every mission, true or false (the loader refuses a mission without it, so a new mission decides it; built 2027-01-02, chosen, owner may change). A stealthy mission takes the infamy and intel terms of the success chance; the chosen set is in [missions.md](../features/missions.md) "The stealthy flag of each mission". Owner 2027-01-02: "Infamy makes stealthy missions harder. Intel makes them easier." |
| `settings.infamyPerPoint`, `settings.intelPerLevel` | REQUIRED, whole numbers of 0 or more (built 2027-01-02, MOCK 2 and 4): percentage points a stealthy mission LOSES per point of the acting guild's infamy (0 to 10) and GAINS per level of its own intel in the mission's district (0 to 5). 0 switches the term off from the data alone. `MissionSettings.InfamyPerPoint` and `IntelPerLevel` |

The 17 owner mission names are all in the file. MOCK requirements: Heist = Lockpicking 2 and Intimidation 1 (the owner's bank-heist EXAMPLE), Pickpocket = Thievery 1, Assassinate Official = Poisons 1 and Stealth 2, Gather Intel = Gather Information 1, and so on; Purchase Contraband and Patrol have none.

**Character status** (`CharacterStatus`): `Available`, `Busy` (with the mission id), `Wounded` and `Imprisoned` (each with an `Until` game date). Only Available characters may be assigned; the runner returns Wounded and Imprisoned characters to Available on the day the clock reaches `Until`.

**Coverage** (`MissionCoverage.Evaluate`): per requirement, the list of assigned characters who hold the skill at the level or more (never added up across characters; one character may cover several). `CanStart` needs every requirement covered, `teamMin <= team <= teamMin + 3` and everyone Available; `Problems` gives the reasons. `Contributions` maps each roster character to the requirements they could cover alone (for the dialog).

**Runner** (`MissionRunner`): `Start(mission, team, district, today)` validates (district by type or id, Establish holding not already there or being established, no duplicate character, coverage, size, availability, then gold for `cost`), charges `cost`, marks the team Busy and records `finish = today + durationDays`. `Advance(date)` (hooked to `GameClock.DayAdvanced` with `Attach`) first frees recovered characters, then resolves every mission with `finish <= date` in start order. Rolls from the injected `Random`, in this order: `NextDouble() * 100 < chance` is success (`MissionChance.SuccessChance`); on failure `Next(101)` is the score (0 to 100, plus 20 capped at 100 with the player's Safehouse in the district), the first band whose `upTo` is at or above the score is the outcome, and for Captured, Wounded or Killed `Next(teamSize)` picks ONE victim. Success: gold credited to the `GuildState` (the runner holds no gold; see "Guild state" below), the holding added for an Establish mission, attempt and success counted for every participant through `CharacterProgression.RecordMission` (so a pending level-up appears at the thresholds). Failure: attempt counted; infamy +1 through `GuildState.ChangeInfamy` unless the outcome is Clean Getaway. A killed character is removed with `GuildState.RemoveCharacter` after everyone else is freed (the last one dissolves the guild). Result record `MissionResult` (success, chance, roll, gold, outcome, score, whether the Safehouse bonus applied, control lost, infamy change, the affected character, the surviving participants with level-up gained, the holding added, summary text). Control lost is accumulated per district (`ControlLost(districtId)`); the caller applies it.

#### Mission resolution data (built as Core logic 2026-12-30; chosen, owner may change; every number MOCK unless the owner stated it)

Owner statement verbatim in [missions.md](../features/missions.md) and [mission-resolution.md](../features/mission-resolution.md), which hold the rules and worked examples. The fields below are built (`MissionDef`, `MissionChance`, `MissionRunner`, `MissionAvailability`); `successChance`, `teamMax`, `failureTable`, `settings.extraAgentChanceBonus` and `settings.maxSuccessChance` are gone from the data and the code.

| Field | Meaning |
|---|---|
| `baseChance` | Percentage points, 0 to 100. 50 for every mission except Gather Intel (80; owner). Replaces `successChance` (0 to 1) |
| `optionalSkills` | List of skill names from `skills.json` (may be empty). Each one that any assigned character holds at level 1 or more adds a flat 20 to the chance. Which missions have which optional skills is MOCK data chosen by the build card; the owner gave none |
| `teamMin` | The characters the mission needs (kept). Each assigned character beyond it is an extra, at most 3 (+10, +5, +5) |
| `teamMax` | Derived by rule as `teamMin` + 3; the stored field is dropped. The old MOCK values are replaced |
| `failureBands` | Ordered list, most severe first, of `{ "outcome", "upTo" }`. `outcome` is one of `CharacterKilled`, `CharacterCaptured`, `CharacterWounded`, `FightBrokeOut`, `CloseCall`, `CleanGetaway` (the `FailureOutcome` enum names, chosen), in that order of severity; a mission lists only the outcomes it can have; `upTo` is the highest score (0 to 100) the band holds, rising along the list; the last `upTo` is 100. Validated when the catalogue loads (non-empty, each outcome at most once, ordered, rising bounds 0 to 100, last 100: a malformed table is a `FormatException`). Replaces `failureTable`. MOCK numbers: the table per mission in [mission-resolution.md](../features/mission-resolution.md) |
| `districtIds` | List of district ids a mission is offered in IN ADDITION to `districtTypes` (Scry: `academy`, `temple`; Establish Storehouse: `warehouse`, `docks`, `marina`, `smugglers_shore`, `off_market`) |
| `excludeDistrictIds` | List of district ids where the mission is never offered (Establish Safehouse: `citadel`, `ironhold`, `old_guard`) |
| `cost` | Gold charged when the mission is started (Establish Storehouse and Establish Safehouse: 50; every other mission 0). Not refunded on failure (chosen). Start is refused with "Not enough gold (need 50)" when the gold is lower |
| `producesHolding` | Optional holding kind added to the district on success: `Storehouse` or `Safehouse` (name chosen; anything else is refused at load) |

A mission is offered in a district when the district's id is not in `excludeDistrictIds` AND (`districtTypes` and `districtIds` are both empty, OR `districtTypes` contains the district's type, OR `districtIds` contains the district's id) (`MissionDef.AllowsDistrict`). So Scry has an empty type list and two ids and is offered nowhere else; every earlier mission keeps its type rule unchanged. A mission with `producesHolding` whose holding already exists in the district is listed locked "Already established". The chance is `clamp(baseChance + required-skill levels above the minimum x 20 + optional skills covered x 20 + extras bonus, 0, 100)` (a `ChanceBreakdown` record carries each term for the UI), rolled as a uniform number from the seeded `Random`; on failure a score 0 to 100 is rolled, plus 20 (capped at 100) if the player has a Safehouse holding whose `DistrictId` is the mission's district, and the outcome is the first band whose `upTo` is at or above it. `settings.woundedDays`, `imprisonedDays` and `controlLossAmount` stay (Captured imprisons, Wounded wounds, Fight Broke Out loses control). The runner removes the Killed participant from the roster (`GuildState`), the same path as a dropped character.

**Holdings with a district.** `Holding` (World state below) has `Id`, `Kind`, `Name` and `DistrictId`. Kinds: `Headquarters` (a New Game gives exactly this one), `Storehouse` and `Safehouse` (chosen names; constants `Holding.StorehouseKind`, `Holding.SafehouseKind`), each with the id of the district it stands in; one of each kind per district at most (chosen). The guild's holdings (`GuildRecord.Holdings`) are the Headquarters plus every established Storehouse and Safehouse; the runner adds them to the player's record on success (`Holding.IdFor`). The Holdings screen already lists whatever the record holds. A Storehouse has no inventory data (items are not designed, [guild-assets.md](../features/guild-assets.md)).

Recruit generation: a new recruit has level 1 and ONE random skill at level 1 among those whose stat is at least 10 (`HireGenerator`, tested over 300 seeds). When no stat reaches 10 no skill is legal and the recruit has no skill (chosen: never an illegal skill; the random stat ranges make this rare). Stats are never changed after generation.

### Guild state (chosen, owner may change; built as Core logic 2026-12-29)

Owner-stated (verbatim in [guild-finances.md](../features/guild-finances.md)): the gold is an actual value, hiring decreases it, wages are deducted at month end, random characters are dropped when it cannot cover everyone. Field names and shapes below are chosen. Code: `GuildState.cs`, `MonthEnd.cs` in `src/AdventurersGuild.Core`; no Godot dependency. Nothing is saved yet.

| Entity / field | Meaning |
|---|---|
| `GuildState.Gold` | Int, never negative. Starts at the MOCK 1,240 for the legacy MOCK guild (`MockData.Gold`); a New Game starts at 160 (owner 2027-01-01); hire fees and wages reduce it, mission rewards raise it |
| `GuildState.Infamy` | Int, 0 to `GuildState.InfamyMax` (10, owner statement 2026-12-30: "Infamy cap at 10."; the status bar draws ten pips). 0 at a New Game (owner 2026-12-30). `ChangeInfamy(delta)` changes it within the range and raises `Changed` when it moved; nothing calls it yet (the owner has not defined how infamy rises or falls). The status bar lights `Infamy` pips |
| `GuildState.Roster` | List of `GuildMember`, in the order they joined |
| `GuildMember` | `Id`, `Name`, `PortraitId` (no role: removed 2027-01-01), ability scores and a `MissionAgent` (status and progression, see above). `MonthlyWage` is **not stored**: it is `WagePolicy.Default.For(Agent.Progress.Level)`, read on every access (2026-12-30). Scores come from the hire candidate (MOCK values) |
| `WagePolicy` | `BaseWage` 20, `PerLevel` 5 (`Data/wages.json`, embedded); `For(level)` = `BaseWage + PerLevel x (level - 1)`, level 1 or more, no cap. `Default` is the shipped data (owner 2026-12-30) |
| `HoldingIncomeTable` | Gold a holding KIND earns its guild at month end (`Data/holding_income.json`, embedded: `{"byKind": {"Headquarters": 80}}`, a kind with no entry earns 0); `EarnedBy(guild)` lists one `HoldingIncomeLine(HoldingId, Label, Gold)` per paying holding the guild owns. `MonthEnd` takes it as its last optional parameter and credits it with the district income, before wages (owner 2026-12-30) |
| `HireCandidate` | Name, scores, skills, `Fee`, source, portrait; `Wage` is a computed property: the level 1 wage from `WagePolicy` (a new recruit is level 1). `HirePool` has no wage range |
| `GuildState.TotalMonthlyWages` | Sum of `MonthlyWage` over the whole roster, whatever the status |
| `GuildState.IsDissolved` / `Dissolved` | True once a removal leaves the roster empty (never before any change, never reverts); the event fires once. The GameOver state: `TimeState.Lock()`, runner discards missions, no month end, hiring refused (2026-12-29, REQ-019) |
| `HireResult` | `Hired`, `NotEnoughGold` with `Shortfall` (fee minus gold), or `GameOver` (guild dissolved); and the new member |
| `MonthEndResult` | `Month`, `Year` (the month paid for), `TotalDue` (before dropping), `Dropped` (members, in drop order), `TotalPaid`, `GoldBefore`, `GoldAfter`, `RosterEmpty` |

`MissionRunner` holds no gold: it credits rewards to the `GuildState` it is given. In the game, `MockData.Guild` holds the `GuildState`, `MockData.Characters` are UI views of its roster, and `MissionPlay.Begin` wires `MonthEnd` to the clock.

### World state (chosen, owner may change; built as Core logic 2026-12-29)

Owner-stated (verbatim in [new-game.md](../features/new-game.md)): a New Game starts every guild with four level 1 characters, one territory and one holding (the headquarters); a level of intel is needed to know whether a rival controls a district. Everything below is chosen and every number is MOCK. Code: `WorldState.cs`, `NewGameGenerator.cs`, `MissionAvailability.cs` in `src/AdventurersGuild.Core`; tests `WorldTests.cs`.

| Entity / field | Meaning |
|---|---|
| `WorldSettings` | `ControlThreshold` (MOCK 50), `ControlMax` (MOCK 100), `IntelMax` (the pip count, MOCK 6; **chosen 5 since 2026-12-30, docs only: the owner's five levels, [intel-levels](../features/intel-levels.md)**), `IntelToKnowOwner` (chosen 1). Supplied by the caller; Core holds no defaults (MOCK values in `MockData`) |
| `WorldState` | The `CityMap` (district list: id, name, type; from `tor_caelis.json`), `Seed`, `Today`, `Guilds` and the `Player` among them |
| `GuildRecord` | `Id`, `Name`, `ColorId` (hex colour), `IsPlayer`, `Characters` (`GuildMember`s; the live roster for the player), `Territories` (district ids), `Holdings`. Every guild record carries a `GuildState` (gold and roster; a rival's starts at the New Game starting gold), plus `Goal` (rivals only), `Gold` and `IsEliminated` |
| `Holding` | `Id`, `Kind` (`Headquarters` as built; `Storehouse` and `Safehouse` are specified 2026-12-30 and not built), `Name` (`Headquarters` as built), `DistrictId` |
| Control | Per guild per district, 0..`ControlMax`; `ControlOf(guildId, districtId)`. Absent means 0 |
| Intel | The player's intel per district (the contacts and network the guild has grown there, owner 2026-12-29), 0..`IntelMax`; `IntelOf(districtId)`. Raised by 1 per successful Gather Intel (`RaiseIntel`), lowered by `LowerIntel` (not called yet), no decay |
| `DistrictSnapshot` | Owner guild id (or null), control and `TakenOn` (game date); taken when intel first reaches the revealing level, refreshed on `DayAdvanced` (`WorldState.Attach(clock)`) while intel is at that level or more |
| `WorldState.VisibleDistrictInfo(world, district)` | Pure. `DistrictVisibility.Known(OwnerGuildId, Control, AgeDays)` for your own territory (live, age 0) and for a district with intel at the revealing level and a snapshot (age in days since the snapshot); otherwise `Unknown` |
| `NewGameSettings` | The player's New Game choices (owner statement 2026-12-29, later): `EnemyGuildCount` (MOCK default 3, range 1 to 5), `MapId` (default: the catalogue's default map), `StartingGold` (160; 0 to 10,000; owner 2027-01-01, was 1,240), `StartingRecruits` (2; 1 to 8; owner 2027-01-01, was 4; per guild, every guild), `Seed`. `Default(content, seed)`, `RandomSeed()`, `Problems(content)` (reasons it is refused), `Clamped(content)` (forced into range), `MaxEnemiesFor(content, mapId)` |
| `NewGameContent` | What the generator draws from besides the choices: the `MapCatalogue`, world settings, the guild definitions (player first, then the rivals in the order used; at least five rivals for the full range), the `HirePool` (names, stat range, skill catalogue), starting control (MOCK 60), extra hire count and sources. Supplied by the caller (MOCK in `MockData`) |
| `NewGameGenerator(settings, content).Generate()` | Throws `ArgumentException` with the reasons for invalid settings. Returns `NewGame(World, Hires)`: the player plus the first `EnemyGuildCount` rivals, each with `StartingRecruits` characters, the player's gold `StartingGold`, on map `MapId`. Draw order from one `Random(Seed)`: shuffle the districts (guild i gets the i-th), characters per guild through `HireGenerator` (one legal level 1 skill; redrawn when none is legal), then the fresh hire candidates. Same settings, same world |
| `MapCatalogue` / `MapInfo` | Static maps by id: built from `(id, json)` pairs or `FromDirectory`; `Maps` (id, display name, id order), `DefaultMapId` (first id), `Contains`, `Load(id)`. Throws `FormatException` for an empty or duplicate id, an invalid map or an empty catalogue |
| `SeedText.ToSeed(text)` | Seed box text to number: blank is null (use the seed shown), digits (fitting an int) are that number, anything else is `Hash` (FNV-1a over the UTF-8 text, non-negative) |
| `WorldState.LowerIntel(districtId, amount)` | Lowers the player's intel in a district, floor 0, returns the new level; negative amount refused. For the future rival missions (owner: enemy guilds can lower your intel); nothing calls it yet. Snapshots are kept |
| `MissionAvailability.For(catalogue, district, control, intel)` | The `MissionOffer`s of a district: every mission whose `districtTypes` allow the district type, with `Locked` and the requirement text from the MOCK `minControl`, `minIntel` and `lockedReason` fields of `mock_missions.json` |
| `MissionRunner.World` | When set: a successful Gather Intel (`gather_intel`, player only) raises the player's intel in its district by 1; a control mission success adds `ControlGain` control for the runner's guild; a Fight Broke Out lowers that guild's control there |

In the game, `MissionPlay.World` holds the world (MOCK seed `MockData.WorldSeed` until the wiring card) and `MissionPlay.ViewOf(district)` builds what the map and action pane draw. The old per-district MOCK table, the MOCK buildings and the inventory data are removed from `MockData`.

### Rival guild state and district income (built 2026-12-30, card "Rival world rules"; chosen, owner may change; MOCK numbers)

Owner statement (verbatim in [rival-ai.md](../features/rival-ai.md)): rivals have a randomly assigned goal, not revealed to the player. Field names and shapes below are chosen.

| Entity / field | Meaning |
|---|---|
| `RivalGoal` | Enum `Territory`, `Domination`, `Income`, `Influence` |
| `GuildRecord.Goal` | Rival guilds only (null for the player). As built: drawn at New Game from the seeded stream, uniform, repeats allowed; saved with the world; never shown to the player (DEBUG panel and test output only). **Specified 2026-12-30 (docs only, not built): New Game assigns `Domination` to every rival unless the setting `rivalGoalAssignment` says `Random`** |
| `GuildRecord.Gold` | Rival gold (int, never negative), starting at `StartingGold`; the player's gold stays in `GuildState`. As built: rival wages and hiring are not modelled (specified 2026-12-30, below) |
| `GuildRecord.IsEliminated` | As built: true when the guild has zero characters; it stops acting; its control stays. **Specified 2026-12-30 (docs only, not built): see "Standing, rival knowledge and the win condition" below** |
| `WorldState.HolderOf(districtId)` | The guild whose control there is at or above `ControlThreshold` and the highest, or none; a tie for the highest holds nobody (chosen) |
| `WorldState.ChangeControl(guildId, districtId, delta)` | Returns the change applied to that guild. Negative: lowers only that guild, floor 0 (Fight Broke Out; `LoseControl` calls it for the player). Positive: adds (never above `ControlMax`) and takes the same amount from the other guilds, highest first (ties in guild order), floor 0; control the others lack comes from unclaimed control; the district total never exceeds `ControlMax` |
| `DistrictRewardTable` / `DistrictReward` | `Data/district_rewards.json` (embedded): rows keyed by district id (never by type): `districtId`, `label`, `gold`, `extraRecruits`, and since 2026-12-31 `grantIntel` (int) with `randomDistrict` (bool, must be true when `grantIntel` > 0). Shipped: `slums` (`extraRecruits` 2) and `travellers_hearth` (`grantIntel` 1, `randomDistrict` true). `GrantIntel(world, guildId, rng)` picks one district uniformly among those where the guild's intel is below `IntelMax` and raises it through `WorldState.RaiseIntel`; `MonthEnd` calls it for the player and every standing rival with its own seeded Random (world seed, guild index, month, year). The earned reward carries `IntelDistrictName` for the month-end card line (owner 2026-12-31, [section-types-and-yields.md](../features/section-types-and-yields.md)) |
| `DistrictIncomeTable` | `Data/district_income.json` (embedded): since 2027-01-02 (card "payout by district") only `byType` `Docks` 30 (owner-stated); optional `byType` and `byDistrict` (district id overrides) keys stay so a city can add amounts; no `defaultReward`, and a type or district with no entry pays 0. Listed types are validated against `DistrictTypeCatalogue` at load. `For(district)` and `EarnedBy(world, guildId)` list the held districts with income; paid at month end to every holder by `MonthEnd`. The rival planner uses `max(1, For(d))` as a district's worth. The Docks entry of `district_rewards.json` was removed (paid once) |
| `PayoutScaleTable` | `game/data/payout_scale.json` (embedded into Core): `byType` (decimal multiplier per district type, a type not listed is 1), `byDistrict` overrides, `byControl` rows (`missionId`, `districtIds`, `base`, `perControl`: multiplier `base + perControl x control` of the acting guild). `Apply(rewardGold, missionId, districtId, districtType, control)` = floor(reward x type scale x control scale). `MissionRunner.Payout` (default the shipped table; `PayoutScaleTable.Neutral` for tests) applies it on success for every guild. MOCK, chosen, owner may change. The file is named `payout_scale.json` (the planning note below called it `district_payout.json`) |
| `MissionDef.ControlGain` (`controlGain` in `mock_missions.json`) | MOCK control added on success (Bribe Guards 10, Patrol 5, Blackmail 10, Assassinate Official 10; others 0), in `mock_missions.json` |
| `RivalPlanner(world, catalogue, incomeTable, random)` | The computer player (built, card "Computer player"). `Attach(clock)` or `OnDayAdvanced(date)`: one `MissionRunner` per rival (the rival's `GuildState`, the world, its guild id; all share the injected seeded `Random`); each day every runner advances, then each non-eliminated rival, in guild order, plans (algorithm in [rival-ai.md](../features/rival-ai.md)). `StrategyFor(goal)` is `RivalStrategy.Income` for every goal (placeholder). `RunnerOf(guildId)`, `StartedBy(guildId)`, `RefusedTotal`, `Enabled` (default true; false = no new missions, DEBUG toggle), `SpreadPlanning` with `Pump(budgetMicroseconds)`, `Drain()` and `PendingPlans` (the game queues each rival's plan and works it within a per-frame budget; same results, tested), cost counters `DaysHandled`, `MeanDayMicroseconds`, `MaxDayMicroseconds`, `MaxPumpMicroseconds`, events `MissionStarted` (`RivalMissionStarted`) and `MissionFinished` for tests and tools only. No state of its own is saved: it reads the world, the rosters and the runners. Rivals' running missions live in their runners, not in the world snapshot |
| `MissionRunner(settings, rng, guild, world, guildId)` | `guildId` optional (default: the player); the runner's `GuildState` is that guild's. Own holdings only for the Safehouse bonus and Establish, own control for gains and losses, infamy and Gather Intel only for the player. `MissionResult.ControlGained` |

#### Built 2026-12-30 (card 2 of 4): standing, elimination, targets and the win condition (Core; chosen, owner may change)

| Entity / field | Meaning |
|---|---|
| `GuildRecord.Elimination` | `EliminationCause?` (`NoCharacters`, `NoHoldings`); null while standing; set once by `WorldState.Eliminate`, never reverts. Any guild, the player included. `IsStanding` is `Elimination == null`. `IsEliminated` is unchanged and rival-only |
| `WorldState.Eliminate(guild, cause)`, `CheckStanding`, `DestroyHolding(guildId, holdingId)`, `BeginSettle()` | Idempotent elimination: characters disbanded (`GuildState.Disband`), holdings removed, territory list emptied, control zeroed everywhere. Events `GuildEliminated(guild, cause)` and `StandingSettled`. A settle scope processes eliminations together, the player's first |
| `WorldState.StandingGuilds`, `IsOver` | Guilds not eliminated; `IsOver` is set by `GameState` and stops runners, month end and rival planning |
| `GameState(world)` | `Outcome` (`InProgress`, `Won`, `Lost`), `IsOver`, `LossCause`, `Standing`, event `Ended`. Won when exactly one guild stands and it is the player's; Lost when the player is eliminated; the player is judged first (tie rule) |
| `GuildState.CharacterRemoved(member)`, `Disband()` | The event is raised after any removal from the roster (the runner and the world listen); `Disband` is the elimination's roster wipe |
| `WorldState.IntelOf(guildId, districtId)`, `SetIntel(guildId, ...)`, `RaiseIntel(guildId, ...)` | Per-guild intel; the player's is the existing one; a rival's starts at 0 and a successful Gather Intel adds 1 |
| `MissionDef.NeedsTarget` (`needsTarget`: `"Holding"` or `"Guild"`), `NeedsIntel` (`needsIntel`: true) | Root Out Enemy Holding names a guild and one of its holdings; Call in Hit names a guild; both need the acting guild's intel 1 or more in the district. `minIntel` 3 of Root Out is replaced |
| `MissionTarget(GuildId, HoldingId?)`, `MissionTargets.Valid` / `IsValid` | The start request's target and the list of valid targets for a guild in a district |
| `ActiveMission.Target`; `MissionResult.TargetGuildId`, `DestroyedHolding`, `KilledCharacter`, `EliminatedGuildIds` | What was targeted and what the result did |

Rules: [mission-resolution.md](../features/mission-resolution.md) "Targets and elimination effects", [victory-and-rivals.md](../features/victory-and-rivals.md). Not built from the block below: rival infamy, rival snapshots, rival wages and hiring, the settings.

#### Standing, rival knowledge and the win condition (specified 2026-12-30, later; chosen, owner may change; the standing and elimination rows are built, see the block above, the rest is DOCS ONLY)

Owner statement (verbatim in [rival-ai.md](../features/rival-ai.md) and [victory-and-rivals.md](../features/victory-and-rivals.md)): "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out". Field names and shapes below are chosen.

| Entity / field | Meaning |
|---|---|
| `GuildRecord.IsStanding` | True while the guild has at least one character AND at least one holding (the Headquarters, Storehouses and Safehouses count). Computed, not stored |
| `GuildRecord.IsEliminated` | Stored. Set at once when the guild stops being standing; never reverts. On elimination: characters disbanded, holdings removed, the guild's control in all districts zeroed. The player's elimination is processed first when several happen in the same instant. The constabulary is not a guild |
| `WorldState.StandingGuilds` / win check | After every change that can remove a character or a holding, if exactly one guild is standing the game ends: a victory when it is the player (popover "Every rival guild has fallen. Tor-Caelis is yours."), otherwise the player's loss popover has already shown |
| `GuildRecord.Infamy` | Rival guilds: int 0 to 10, same rules as `GuildState.Infamy`; no other effect; DEBUG panel only |
| `GuildRecord.Intel` | Rival guilds: per-district intel level, like the player's (0 at the start, its own territory and holdings always known, +1 on a successful Gather Intel, the same cap) |
| `GuildRecord.Snapshots` | Rival guilds: last-known (owner, control, date) per district, refreshed each game day while that guild's intel there is 1 or more. The planner reads only intel and snapshots, never the true world |
| `GuildRecord.Characters`, `Gold` | Rivals pay wages at month end through the same drop rule as the player (shared `MonthEnd` logic) |
| Setting `rivalGoalAssignment` | `AllDomination` (default) or `Random` (the earlier assignment) |
| Setting `rivalsHire` | Boolean, default on (chosen); rivals hire at month end from a candidate list generated like the player's |
| `MissionDef` targets | ~~Root Out Enemy Holding names one holding; Call in Hit names one guild; both need the acting guild's intel 1 or more in the district~~ **Superseded 2026-12-30 (docs only): see "Intel levels, character location and the events log" below** ([missions.md](../features/missions.md)) |

#### Intel levels, character location and the events log (specified 2026-12-30; BUILT as Core logic 2026-12-30, UI not built; chosen, owner may change)

Owner statements (verbatim in [intel-levels.md](../features/intel-levels.md)): the five intel levels, "Characters have to be in a district. They start in your HQ district. They move to a district when sent on a mission there and stay until the next mission." and "I would rather the notice come at completion. You always get a message if it fails too (who and what)". Field names and shapes below are chosen.

| Entity / field | Meaning |
|---|---|
| Intel scale | **As built:** `WorldSettings.IntelMax` 5. 0 to `IntelMax` = 5 (supersedes the MOCK 6). The player's `IntelOf(districtId)` and a rival's `GuildRecord.Intel` use the same scale; both start at 0; +1 per successful Gather Intel; `LowerIntel` floor 0 (unchanged, nothing calls it) |
| `IntelLevel` thresholds | 1 `ShowsController`, 2 `NoticeWhere`, 3 `NoticeWhat`, 4 `NoticeWho`, 5 `ShowsContents` (holdings, characters, running missions). The revealing level `IntelToKnowOwner` stays 1 |
| `GuildMember.LocationDistrictId` | **As built** (`MissionAgent.LocationDistrictId`; `GuildState.HomeDistrictId` is the Headquarters district hires join). District id (string). Set to the guild's Headquarters district when the character is created (starting roster, hires, rivals' characters); set to the mission's district when a mission is STARTED; unchanged when it ends and while Wounded or Imprisoned. A killed or disbanded character is removed with the record |
| `WorldState.IntelViewOf(guildId, districtId)` | **As built** (replaces the planned `CharactersIn`): `IntelView(GuildId, DistrictId, Level, Owner, Notices, Holdings, Characters, Missions)`; at level 5 the other standing guilds' holdings (`VisibleHolding`), characters located in the district (`VisibleCharacter`: name, guild, portrait) and running missions (`VisibleMission`); empty below 5; never the viewer's own |
| `EventEntry` / `RivalOperationEvent` | **As built** (replaces the planned `GameEvent`): `EventEntry(Date, Text, DistrictId, Kind)` with `EventKind` `RivalOperation`, `RivalFailure`, `HoldingLost`, `CharacterLost`. `RivalOperationEvent(RecipientGuildId, DistrictId, IntelLevel, MissionName?, GuildId?, GuildName?, Failed, On, Text)`: the mission is null at level 2, the guild null below level 4, both always set for a failure |
| `EventLog`, `RivalOperationNotifier` | **As built:** `WorldState.Events` is one `EventLog` (the PLAYER's): a ring buffer, last 100 entries, oldest dropped, fed by the player's rival notices and loss notices (a rival destroyed a holding or killed a character of the player). `WorldState.Notifier` raises a `RivalOperationEvent` for each other standing guild when a mission COMPLETES (intel 2 or more at that moment: level 2 district only, 3 plus mission, 4 and 5 plus guild; a failure always, who and what, one entry) and keeps a per-rival feed (`FeedOf(guildId)`, last 100, information for the planner, never shown). The acting guild gets no entry (it has a result card). Specified earlier as one `EventLog` per guild with a read marker: the read marker and the per-guild log are not built |
| `MissionDef` targets | **As built:** `needsTarget` `"Holding"` or `"Character"`; `MissionTarget(GuildId, HoldingId?, CharacterId?)`. Root Out Enemy Holding names one holding; Call in Hit names one character located in the district; both need the acting guild's intel 5 in the district ([missions.md](../features/missions.md)). Supersedes the earlier "names one guild" and "intel 1" lines above |
| Planner knowledge | `RivalPlanner` reads holdings and characters of other guilds only in districts where that guild's intel is 5 |

#### Built 2026-12-30 (card 3 of 4): rival wages, infamy, hiring, knowledge, goals and the Domination strategy (Core; chosen, owner may change)

Owner statements (verbatim in [rival-ai.md](../features/rival-ai.md), [victory-and-rivals.md](../features/victory-and-rivals.md), [guild-finances.md](../features/guild-finances.md) and [infamy.md](../features/infamy.md)): "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out". The field names below replace the planned ones above where they differ.

| Entity / field | Meaning |
|---|---|
| `RivalSettings` (`Data/rival_settings.json`, embedded; `NewGameContent.Rivals`) | `Assignment` (`rivalGoalAssignment`: `AllDomination` default or `Random`), `RivalsHire` (`rivalsHire`, default true), `MaxHiresPerMonth` 2, `MaxRoster` 8, `HireReserveMonths` 3, `StartingGold` (`rivalStartingGold`, MOCK 10000; null = the player's starting gold). The planned "setting `rivalGoalAssignment`" and "setting `rivalsHire`" rows above are these |
| `GuildRecord.Goal` | As built: every rival gets `Domination` at New Game under `AllDomination`; `Random` draws uniformly as before (drawn last, so characters, territories and hires of a seed do not depend on the setting). Still never shown to the player |
| `GuildRecord.Infamy` (reads `GuildState.Infamy`) | Every guild's infamy, 0 to 10; `MissionRunner` adds 1 to the guild it runs for on a failure that is not Clean Getaway. No other effect; the DEBUG panel shows a rival's. The planned `GuildRecord.Infamy` field is this accessor; the value is stored in the guild's `GuildState` |
| Rival intel and snapshots | As built by the intel levels card: `WorldState.IntelOf/RaiseIntel/SetIntel/SnapshotOf(guildId, districtId)`, `VisibleDistrictInfo(world, guildId, district)` (the player's call is the same function with the player's id), refreshed daily by `RefreshSnapshots`. The planned `GuildRecord.Intel` and `GuildRecord.Snapshots` fields are these world-held maps |
| `RivalMonthEnd(world, settings, pool, rewards, rng, planner?)` | `Pay(month, year)`: for each standing rival in guild order, wages by the player's rule from its own `Random`, then hiring; `Hire(guild, month, year)` (public so the simulation can hire for a bot-played player); `CandidatesFor(guild, month, year)` (3 base, +2 when the rival holds the Slums); `PlanSkills` (the four skills the Domination plan uses); event `Paid(RivalMonthResult)`; it drains the planner's queued plans first and does nothing while `RivalPlanner.Enabled` is false. `MonthEnd` takes it as an optional last constructor argument and runs it after the player's pay |
| `RivalPlanner` | `RivalStrategy` is `Income` or `Domination`; `StrategyFor(goal)` is Domination only for goal Domination. `RivalMissionStarted.Target` (a `MissionTarget`) for Root Out and Call in Hit. Reads only the acting guild's own intel, view and notices. Constants `HoldMargin` 20 and `PoorMonths` 2 (MOCK). Constructor flag `controlPlayer` and `PlayerStrategy` are SIMULATION ONLY (the game never sets them) |
| `RivalSimulation.Run(content, options, catalogue?, setup?)` | A whole headless game: `RivalSimOptions(Seed, Enemies, Days, PlayerGold 10000, PlayerBot, StartingRecruits, MapId)`; returns `RivalSimResult` (outcome, end day, winner, `GuildSimStats` per guild: days alive, holdings destroyed, characters killed, missions by kind, intel reached, hires, wage drops, 90-day samples; `WorldHash`, refused starts) |
| `mock_missions.json` | `gather_intel` `durationDays` 15 to 10 (MOCK, tuned 2026-12-30) |

### District perks, items and contacts (perks A BUILT 2027-01-02; the rest specified, not built; chosen, owner may change; every number MOCK; field names chosen)

Behaviour: [district-rewards.md](../features/district-rewards.md). Data files in `src/AdventurersGuild.Core/Data/`, embedded like the others. No number lives in code.

**`mock_missions.json` additions AS BUILT (card 4 of 7, "Unique district missions and Bribe Officials", 2027-01-02).** Two optional fields on a mission row and 14 rows (33 missions now):

| field | type | meaning |
|---|---|---|
| `requiresHold` | true or false, default false | the mission is offered only to a guild that holds the district (Bribe Officials, Launder the Evidence); otherwise listed locked "Need control of this district" and refused at Start |
| `effects` | list of `{ "kind", "amount", "count" }` | success effects: `intelHere` (amount), `intelNeighbours` (count, amount), `intelChosen` (amount; the district is chosen at Start), `freePrisoner`, `infamyDelta` (amount, negative lowers), `bonusXp` (amount, XP points added to the mission's). Each kind at most once; the loader refuses an unknown kind, a missing number and a duplicate. Gold and control stay `rewardGold` and `controlGain` |

A mission listed by `districtIds` with no `districtTypes` is offered only in those districts (Core `MissionDef.AllowsDistrict`, unchanged). `rival_settings.json` gains `lowerInfamyAt` (MOCK 3): the infamy at which a rival plays Bribe Officials or Launder the Evidence. Runtime: `ActiveMission.ChosenDistrictId` (the district of `intelChosen`), `MissionResult.Intel` (`IntelGrant`: district and levels added) and `MissionResult.FreedCharacter`; `MissionRunner.Start(..., chosenDistrictId)`. Behaviour: [missions.md](../features/missions.md), [mission-resolution.md](../features/mission-resolution.md).

**`game/data/district_perks.json` AS BUILT (card "Perk engine A", 2027-01-02).** In `game/data/` (embedded into Core as `AdventurersGuild.Core.district_perks.json`, like `payout_scale.json`). `{ "mock": true, "note": "...", "entries": [ { "districtId": "<id in tor_caelis.json>", "label": "Display name", "perks": [ ... ] } ] }`, one entry per district (a duplicate is refused). A perk is an object with `kind` and:

| kind | fields | effect |
|---|---|---|
| `chanceBonus` | `missions` (ids or `"any"`), `where` (`anywhere`, `thisDistrict`, `districtTypes` with `districtTypes`, `districts` with `districts`), `amount` | points added to the success chance, a line `Perk: <label> +<amount>` |
| `failureScoreBonus` | `where` (`thisDistrict`, `thisAndNeighbours`, `types` with `districtTypes`, `anywhere`), `amount` | points added to the failure score, capped at 100 |
| `payoutScale` | `missions`, `where` (as chanceBonus), `factor` (above 0) | multiplies a mission's reward gold |
| `controlGainBonus` | `missions`, `where` (as chanceBonus plus `neighbours`), `amount`, optional `unit` (`points`, the default, or `percent`) | points added to the control gained, or a percent of it (Bridge: 50 percent); whole control, rounded down |
| `xpScale` | `where` (`charactersAtDistrict`, `anywhere`), `percent` | raises the mission's XP points before the split |
| `safehouseBonus` | `amount` | replaces the Safehouse +20 for the guild's Safehouses in this entry's district |

**Part B kinds (card "Perk engine B", BUILT 2027-01-02; same file, same loader):**

| kind | fields | effect |
|---|---|---|
| `costScale` | `what` (`establishStorehouse`, `establishSafehouse`, `levelUpFee`, `wages`), `factor` (above 0) | multiplies the holder's cost at the moment of payment, rounded down (wages per character); several multiply; line `Perk: <label> x<factor>` |
| `recoveryScale` | `status` (`wounded`, `imprisoned`), `factor` (above 0) | multiplies the days when the status is set, rounded up to whole days, at least 1 |
| `extraRecruits` | `count` (1 or more), `level` (1, or 2 with `second`), `skills` (`any`, `combat`, `second`) | adds `count` perk candidates to the monthly hire list; `combat` = a skill whose name starts `Combat:`; `second` = two different legal skills at level 1 each, a level 2 character |
| `extraCandidates` | `count` | adds `count` plain extra candidates (level 1, one random skill) |
| `freeNotices` | `level` (2 to 5), `where` (`districtTypes` with `districtTypes`, or `anywhere`) | the holder gets a notice of that intel level for rival operations completed there, even with less intel |

`costScale`, `recoveryScale`, `extraRecruits` and `extraCandidates` take no `where` (they act for the holder wherever it is). Core: `PerkDef` gained `Subject`, `Level`, `Skills`; `DistrictPerkTable.CostEffects`, `RecoveryEffects`, `Recruits`, `FreeNoticeLevel`, `ScaleCost`, `ScaleDays`, `ScaleWage`, `Cost`; `PerkRecruit(DistrictId, Label, Level, Skills)`; `WorldState.Perks` (guild-level perks) and `MissionRunner.Perks` (missions); `GuildState.WageScale`, `ScaleWage`, `WageOf`; `MissionRunner.CostOf`, `CostPerks`; `LevelUps.FeeFor`; `LevelUpDraft.FeePerLevel` is settable; `HireCandidate` gained `Level` (default 1; `Wage` follows it) and `PerkDistrict`; `HireGenerator.Generate(..., perkRecruits)`; `MonthEndResult.PerkRecruits`.

Validated at load with the path of the fault (`entries[i].perks[j].field`): kinds, `where` per kind, numbers, mission ids against `mock_missions.json`, district types against `district_types.json`, district ids against the map when the caller gives them (the shipped table is checked against `tor_caelis.json` in a test). Core types: `DistrictPerkTable`, `PerkDef`, `PerkEntry`, `PerkEffect`, `PerkValidation`; `MissionRunner.Perks`; `ChanceBreakdown.Perks`; `MissionResult.Perks` and `SafehouseBonus`; `CityMap.Neighbours(districtId)`. Nothing is stored in the save: perks are computed from the held districts at each resolution.

Planned layout for the remaining kinds (specified before the build; the schema above replaces it for the six kinds built):

| File | Content |
|---|---|
| `district_perks.json` (original plan) | One row per perk: `districtId` (an id of `game/data/maps/tor_caelis.json`, validated like `district_rewards.json`), `kind` (`missionChanceBonus`, `failureScoreBonus`, `payoutScale`, `controlGainBonus`, `xpBonus`, `costScale`, `recoveryTimeScale`, `extraRecruits`, `intelGrant`, `freeLevel2Notices`, `safehouseBonusScale`, `missionDurationScale`, `monthlyItemDrop`), `amount` (points for bonuses, a multiplier for scales, a count for recruits), and a scope: `missions` (mission ids, empty = all), `districtScope` (`anywhere`, `here`, `hereAndNeighbours`, `neighbours`, or a list of `districtIds` or `districtTypes`), and per kind `target` (`establishStorehouse`, `establishSafehouse`, `levelUpFee`, `wages`, `wounded`, `imprisoned`), `level` and `skillKind` for recruits, `randomDistrict` for intel. The existing rows of `district_rewards.json` (Slums `extraRecruits` 2, Traveller's Hearth `grantIntel` 1 `randomDistrict`) become perk rows and that file is merged into this one (chosen) |
| `payout_scale.json` (BUILT 2027-01-02, in `game/data/`) | `byType`: payout multiplier of a mission's `rewardGold` by district type (Noble 2, Slums 0.5, every other type 1), `byDistrict`, and `byControl` (Market's Shakedown). Replaces the gold role of `district_income.json` |
| `district_income.json` (BUILT 2027-01-02) | Reduced to the Docks: `byType` `Docks` 30 (chosen: by type, so a custom city's Docks-type district pays it too). `defaultReward`, the other `byType` amounts and the `byDistrict` row `pearl` 40 are REMOVED. `holding_income.json` (Headquarters 80) is unchanged |
| `mock_items.json` (BUILT 2027-01-02, card 5 of 7, `Data/`, embedded; replaces the planned `items.json`) | `storehouseCapacity` (item units one Storehouse holds, MOCK 40) and `items`: `id`, `name`, `kind` (`Contraband`, `Loot`, `Curio`, `Tool`), `value` (base gold, MOCK), `description`. 14 items. Read by `ItemCatalogue` (`FromJson` names the path of a fault: `items[3].kind`, `storehouseCapacity`, duplicate ids) |
| `district_stock.json` (BUILT 2027-01-02, card 5 of 7, `game/data/`, embedded; replaces the planned `contacts.json`) | `stock`: `{districtId, items}`, the Contraband item ids a supplier in that district deals in (MOCK: Docks, Smugglers' Shore, Marina, North Lighthouse, North Gate, Main Gate, South Gate, Off Market). A district with no entry has no supplier. Read by `DistrictStock`; the loader refuses an unknown item, a non-Contraband item, an empty or repeated list |
| `mock_missions.json` | New missions (Launder the Evidence: `districtIds` washer_district, `requiresHold` true, `costGold` 20, `infamyChange` -1; Bribe Officials: `districtIds` citadel and old_guard, `requiresHold` true, `costGold` 40, `infamyChange` -1, Persuasion 1, team 1, 20 days; the district missions of [missions.md](../features/missions.md)); new fields: `grantsItem`, `grantsIntel` (`stealthy` is BUILT 2027-01-02 and required on every row; the stealthy modifier numbers live in `settings.infamyPerPoint` and `settings.intelPerLevel`) |

**Items and contacts AS BUILT (card 5 of 7, 2027-01-02; chosen, owner may change).** Not stored on `Holding` or `GuildState`: two objects on `WorldState`, both pure state with no randomness of their own.
- `WorldState.Inventory` (`StorehouseInventory`): per guild id, per Storehouse holding id, item id to quantity (always above 0). `InventoryEntry(HoldingId, ItemId, Quantity)`. Reads: `StorehousesOf`, `Used`, `Free`, `Capacity`, `ItemsIn(guild, holding)`, `InventoryOf(guild)` (Storehouses in the order added, stacks in catalogue order), `CountOf`, `FindSpace(guild, units, districtId?)`, `StartBlock(guild, units, districtId?)` (null, or "No storehouse space"). Writes: `Add(guild, item, qty, districtId?)` and `AddTo(guild, holding, item, qty)` return `AddResult` (`Stored`, `NoStorehouseSpace`, `UnknownItem`, `InvalidQuantity`; nothing changes on a refusal), `Remove` and `RemoveFrom` (all or nothing). A stack goes whole into one Storehouse: the one in the wanted district when it has room, else the first with room. The Headquarters and Safehouses hold nothing. Move between Storehouses is NOT built. `WorldState.HoldingLost(guild, holding)` (raised by `DestroyHolding` and by an elimination) makes the inventory drop that holding's items. `Changed` is raised on every change.
- `WorldState.Contacts` (`SupplierContacts`): `SupplierContact(Id, GuildId, DistrictId, ItemKinds, CreatedDate)`, `Id` = `<guild>_contact_<district>`; `ContactsOf(guild)`, `Find`, `HasContact`, `DealingIn(guild, item)`, `MakeContact(guild, districtId, Random)` returns `ContactResult` (`Created`, `AlreadyKnown` "Already known" with the existing contact and nothing added, `NoSupplier` "No supplier here" for a district without stock). 1 or 2 item ids (`MaxItemKinds` 2) are drawn without repeats from the district's stock with the `Random` passed in, so the same seed gives the same contact; the date is `WorldState.Today`.
- Nothing is saved (no persistence exists yet, see below).

State, as planned before card 5: a guild's items (each with the Storehouse holding it), a guild's contacts, and `GuildState.Infamy` (existing). Holdings of kind Storehouse carry their items (as built: held by `WorldState.Inventory`, keyed by holding id). Perks are not stored: they are computed from the held districts (`WorldState.HolderOf`) each time they are asked for, so they stop when control is lost. Unit tests will cover: stacking (adds, multiplies, clamp 0 to 100), held only, each district row against the shipped map, type multipliers, Bribe Officials (needs control, floor 0), the stealthy modifier, and that rivals get the same perks.

## Persistence and Save Format

TBD
