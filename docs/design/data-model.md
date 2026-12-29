# Data Model

TBD. Entities are defined once the game design exists.

## Entities

TBD, except the district geometry file below.

### District geometry file (chosen, owner may change)

District polygons are data, not code. Chosen format: one JSON file. The current file, `game/data/mock_city_districts.json`, is **MOCK**: 28 placeholder districts (since 2026-12-28; before that the 11 districts of the approved mockups) on a 1000 x 1100 map, generated reproducibly by `docs/mockups/gen_city.py` (seed 2812: Voronoi cells of spread seed points, shared borders bent identically on both sides, one polygon orientation). The 11 original district ids were kept. `docs/mockups/gen.py` still builds the old 11-district mockup picture `map.svg.html`. Names, types and shapes are placeholders, not a real city and not game content. The file also carries `"mock": true` and a note saying so.

```json
{
  "mock": true,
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

The existing MOCK statuses (Idle, Away, Injured in `MockData`) stand for available, busy and wounded until the mission logic card replaces them. Nothing here is built or saved yet.

## Persistence and Save Format

TBD
