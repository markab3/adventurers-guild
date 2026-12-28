# Data Model

TBD. Entities are defined once the game design exists.

## Entities

TBD, except the district geometry file below.

### District geometry file (chosen, owner may change)

District polygons are data, not code. Chosen format: one JSON file. The current file, `game/data/mock_city_districts.json`, is **MOCK**: the 11 placeholder districts of the approved mockups (`docs/mockups/gen.py`, seed 11), laid out as in `docs/mockups/map.svg.html`. Names, types and shapes are placeholders, not a real city and not game content. The file also carries `"mock": true` and a note saying so.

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

## Persistence and Save Format

TBD
