# City files

A **city file** is one JSON file that holds a whole city: every district plus the sea, river, walls, gates, markers and cliffs. You can export the built-in city, edit it or write a new one, check it, look at it as a picture, and add it to the game.

Owner statement (2026-12-29, verbatim):

> "The information for the city should be able to be exported and imported. I want to have a file with all the districts in it so I can edit or create new ones and add them to the game easily."

Everything in this document that is not that quote is **chosen, owner may change**. The geometry of the built-in city is MOCK; names and flavor text of its districts are the owner's ([features/districts.md](features/districts.md)). Android file access has **not been tested on a device** (see "Where the files go").

The built-in city is **Tor-Caelis** (id `tor_caelis`, file `game/data/maps/tor_caelis.json`; owner statement 2026-12-29: "City name shall be Tor-Caelis").

Contents: [Quick start](#quick-start) · [Field reference](#field-reference) · [Limits and what is checked](#limits-and-what-is-checked) · [District types and missions](#district-types-and-missions) · [Rewards](#rewards) · [Create a new city](#create-a-new-city) · [Edit a district](#edit-a-district) · [Command line tool](#command-line-tool) · [Preview](#preview) · [Where the files go](#where-the-files-go) · [Export from the game](#export-from-the-game) · [Not done yet](#not-done-yet)

## Quick start

From the repository root (needs the .NET 8 SDK and Python 3):

```bash
# 1. Start from a copy of the template (or export a built-in city)
dotnet run --project tools/CityFile -- new my_city.json
dotnet run --project tools/CityFile -- export tor_caelis my_city.json

# 2. Edit my_city.json (change "id" and "name" first)

# 3. Check it: prints every problem, exit code 0 only when valid
dotnet run --project tools/CityFile -- validate my_city.json

# 4. Look at it in a browser
python3 docs/mockups/city_preview.py my_city.json      # writes my_city.svg
xdg-open my_city.svg

# 5. Put it in the game's custom maps folder (see "Where the files go") and open New Game
```

## The file

```json
{
  "formatVersion": 1,
  "id": "my_city",
  "name": "My City",
  "author": "Me",
  "notes": "Anything you want to remember. The game ignores this.",
  "width": 800,
  "height": 500,
  "sea": [ [[0, 400], [800, 400], [800, 500], [0, 500]] ],
  "river": { "width": 10, "points": [[400, 0], [400, 200], [400, 400]] },
  "walls": [ { "id": "north_wall", "points": [[10, 10], [790, 10]] } ],
  "gates": [ { "id": "north_gate", "name": "North Gate", "districtId": "market", "point": [500, 10] } ],
  "markers": [ { "kind": "bridge", "name": "Old Bridge", "districtId": "docks", "point": [400, 200] } ],
  "cliffs": [],
  "districts": [
    {
      "id": "slums", "name": "The Slums", "shortName": "Slums", "type": "Slums",
      "label": [100, 100], "flavor": "Crowded lanes.",
      "polygon": [[0, 0], [200, 0], [200, 200], [0, 200]]
    }
  ]
}
```

A complete small city is the template, [`game/data/maps/_template.json`](../game/data/maps/_template.json) (8 districts, with comments in its `notes` field). The machine-readable description of the format is [`city-file.schema.json`](city-file.schema.json) (JSON Schema, draft 2020-12). The schema describes the shape; the checks that need geometry (overlaps, labels, gaps) are done only by the validator.

Coordinates are in **map space**: x runs right from 0 to `width`, y runs **down** from 0 to `height`. The game fits the map into the screen. Any units work; the built-in city uses 1490 x 1180 (a 1400 x 1000 city inside its wall plus a 90 unit margin of open ground on the north, east and south).

### Top level

| Field | Type | Meaning | Required | Limits | Decoration only |
|---|---|---|---|---|---|
| `formatVersion` | whole number | Version of this file format | required | must be `1` | |
| `id` | text | The city's id; the game identifies the city by it | required | 1 to 40 characters of `a-z`, `0-9`, `_`; must differ from every other city's id | |
| `name` | text | Name in the New Game Map list | required | 1 to 60 characters | |
| `author` | text | Who made it | optional | free text | yes (not used) |
| `notes` | text | Notes to yourself or the next editor | optional | free text; a file is at most 4,000,000 characters | yes (not used) |
| `mock` | true or false | Marks placeholder data | optional | | yes (not used) |
| `width`, `height` | number | Size of the map space | required | above 0, at most 20,000 | |
| `districts` | list | The districts | required | at least **8** (see below), at most 200 | |
| `sea` | list of polygons | Open water; the coast is the sea's edge | optional | each polygon at least 3 points | yes |
| `river` | object | The river's centre line | optional | see below | yes |
| `walls` | list | City walls | optional | see below | yes |
| `gates` | list | City gates | optional | see below | yes |
| `markers` | list | Bridge, lighthouse and so on | optional | see below | yes |
| `cliffs` | list of lines | Hints for drawing cliffs | optional | each line at least 2 points | yes |

Other keys are ignored with a warning (they are usually typos). The exporter does not keep them.

"Decoration only" means the game draws it (the coastal map look) but **no rule uses it**: it changes nothing about how the game plays (owner: the river "doesn't really effect gameplay, but makes the map more immersive").

### District (each entry of `districts`)

| Field | Type | Meaning | Required | Limits | Decoration only |
|---|---|---|---|---|---|
| `id` | text | Unique stable id; game state keys on it | required | 1 to 40 characters of `a-z`, `0-9`, `_`; unique in the file | |
| `name` | text | Name shown in the action pane | required | 1 to 40 characters | |
| `shortName` | text | Label drawn on the map | required | 1 to **12** characters | |
| `type` | text | District type; decides which missions the district offers | required | one of `game/data/district_types.json` (case sensitive) | |
| `label` | `[x, y]` | Where the short name is drawn | required | inside the map and **inside the district's polygon** | |
| `polygon` | list of `[x, y]` | The district's border, in order around it | required | at least 3 points; inside the map; must not cross or touch itself; no two neighbouring points the same; area at least 100 square map units; must not overlap another district | |
| `flavor` | text | In-world description shown when the district is selected | optional | up to 2000 characters; empty or missing shows nothing (a warning) | |
| `elevation` | number | Relative height hint | optional | 0 to 100 | yes |

Districts are listed in the order of the file. Where a tap lands exactly on a border shared by two districts, the one listed **first** wins. The polygon may be convex or concave and may be given clockwise or counter-clockwise. Neighbouring districts should use **identical points** along their shared border so there are no gaps or overlaps.

### River, walls, gates, markers

| Object | Fields | Notes |
|---|---|---|
| `river` | `width` (number above 0), `points` (at least 2 `[x, y]`) | Drawn on top of districts; no district is cut |
| each of `walls` | `id` (text, unique among walls), `points` (at least 2) | A polyline. The built-in city has one wall from the northern coast round to the southern coast, 90 units inside the map edge, with districts ending at it; the format does not require this |
| each of `gates` | `id` (unique among gates), `name`, `districtId`, `point` | `districtId` must be the id of a district in the file |
| each of `markers` | `kind` (for example `bridge`, `lighthouse`), `name`, `districtId`, `point` | `districtId` must be the id of a district in the file |

All of these are decoration only.

## Limits and what is checked

`validate` (and the game, when it loads a custom file) reports **every** problem found, not just the first, each with its **JSON path** and, where it concerns one, the **district id**. Example line:

```
ERROR [UnknownType] $.districts[2].type (district 'market'): Unknown district type 'Bazaar'. Allowed: Academy, Civic, ...
```

**Errors** (the file is refused; in the game it is listed greyed with the first error):

| Code | Meaning |
|---|---|
| `InvalidJson`, `WrongType`, `FileTooLarge` | Not JSON, a field of the wrong kind, over 4,000,000 characters |
| `MissingField` | A required field is missing |
| `UnsupportedFormatVersion` | `formatVersion` is not 1 |
| `InvalidId`, `DuplicateId` | Bad id, or two districts (walls, gates) with the same id |
| `BadValue` | Empty name, a number out of range (for example `elevation` 150), size out of range |
| `UnknownType` | `type` is not in `district_types.json` |
| `ShortNameTooLong` | `shortName` over 12 characters |
| `TooFewDistricts`, `TooManyDistricts` | Fewer than **8** or more than 200 districts |
| `PolygonTooFewPoints` | Fewer than 3 points |
| `DuplicatePoint` | Two neighbouring points are the same |
| `PolygonSelfIntersects` | An edge crosses another edge of the same polygon, or a corner touches another edge |
| `TinyArea` | Polygon area under 100 square map units |
| `OutOfBounds` | A point (district, label, sea, river, wall, gate, marker, cliff) outside 0..width, 0..height |
| `LabelOutsideDistrict` | The label point is not inside its polygon |
| `DistrictsOverlap` | Two districts overlap (borders cross, a corner lies inside the other, or sample points of the map lie inside both) |
| `UnknownDistrict` | A gate or marker names a district id that does not exist |

**Warnings** (do not block; `validate` still exits 0):

| Code | Meaning |
|---|---|
| `NoFlavorText` | A district has no flavor text (the UI then shows nothing for it) |
| `NoRewardDistrict` | No district has the id `slums` or `docks`: the monthly district rewards then simply do not apply to this city |
| `GapsBetweenDistricts` | More than 0.2% of the map is covered by no district and no sea polygon (nobody can tap it). When the file has at least one wall, open ground **outside the wall** (uncovered land that connects to the map edge without crossing a district or the sea) is not counted as a gap: it is land outside the city, like the margin in `tor_caelis.json`; only holes inside the city are |
| `UnknownField` | A key the format does not know; it is ignored |

**The minimum of 8 districts** is chosen: a New Game gives the player and up to five rivals one district each, so 6 is the bare minimum; 8 leaves districts free.

**How overlaps and gaps are found.** Borders that cross, a corner of one district strictly inside another, and a grid of about 250 sample points across the map (a point inside two districts is an overlap; a point in no district and no sea counts toward the gap warning). A sliver thinner than the grid spacing that does not cross a border could be missed. The check is meant to catch editing mistakes, not to prove the geometry.

## District types and missions

The legal types are listed in [`game/data/district_types.json`](../game/data/district_types.json) (written from the types the built-in city uses, plus `Museum`, which the mission catalogue names, and `BlackMarket`, added 2026-12-30: the run-down seedy side of trade, the built-in Off Market, while `Market` is the standard bustling market): `Academy`, `BlackMarket`, `Civic`, `Coast`, `Craft`, `Docks`, `Gate`, `Inns`, `Market`, `Military`, `Museum`, `Noble`, `Park`, `Residential`, `Slums`, `Temple`, `Warehouses`. Names are case sensitive.

A district's type decides which missions it lists (owner 2026-12-30: "Don't show all missions for all districts - only the ones allowed for the district."). The mission catalogue (`src/AdventurersGuild.Core/Data/mock_missions.json`, MOCK) gives each mission a `districtTypes` list; an **empty list means any district**, otherwise the district's type must be in the list (`MissionAvailability`, `MissionDef.AllowsDistrictType`). A mission allowed in the district but not yet unlocked is listed greyed with the reason; a mission the type does not allow is not listed. The full table, with the owner-stated and chosen rows marked, is in [features/missions.md](features/missions.md). Summary (chosen, owner may change, except the owner-stated rows marked there):

| Mission | Listed in districts of type |
|---|---|
| Gather Intel, Patrol, Bribe Guards, Scry, Root Out Enemy Holding, Call in Hit, Tail Agent | any type |
| Pickpocket | `Market`, `BlackMarket`, `Slums`, `Inns`, `Park`, `Temple`, `Gate`, `Docks` |
| Burglary | `Noble`, `Residential` |
| Heist | `Museum`, `Noble`, `Civic`, `Temple`, `Academy` |
| Blackmail | `Noble`, `Civic`, `Market`, `Temple`, `Academy`, `Military` |
| Make Contact with Supplier, Smuggle Contraband | `Docks`, `Gate`, `Coast` |
| Purchase Contraband | `BlackMarket`, `Docks`, `Gate`, `Coast` |
| Fence Items | `BlackMarket`, `Slums` |
| Shakedown | `Market`, `Craft`, `Inns`, `Docks`, `Warehouses` |
| Assassinate Official | `Noble`, `Civic` |

So a custom district gets its missions from its type, exactly like a built-in one: put a `Noble` district in your city to have Burglary listed somewhere. To add a new type, add it to `district_types.json` (a type no mission names only lists the anywhere missions). A unit test checks that every type the mission catalogue names is in `district_types.json`.

## Rewards

The monthly district rewards (owner statements 2026-12-29: the Slums give 2 additional recruits per month, "If you hold the docks you get 30 gold a month.") are **not stored in the city file**. They live in `src/AdventurersGuild.Core/Data/district_rewards.json` and are keyed by **district id**: `slums`, `travellers_hearth` (added 2026-12-31) and `docks` (its 30 gold is in the income table by type since 2026-12-30, so the id no longer matters for it). A custom city gets the rewards by having districts with those ids (any type, any name); a city without them is valid but has no district rewards (the `NoRewardDistrict` warning). Storing rewards per city is not part of this format (`formatVersion` 1).

**Gold for holding a district (changed 2027-01-02, card "payout by district").** The monthly gold table and the default reward of 20 gold are removed (owner 2027-01-01: "Want to generally replace straight gold rewards for district control."; chosen reading, owner may change). **A district carries no gold reward unless one is listed**: the only amount in `Data/district_income.json` is the owner-stated Docks 30, by district type (`byType` `Docks`), so a custom city's district of type `Docks` pays 30 to its holder and every other district pays nothing; a city file needs no reward data and loads and plays as before. The Headquarters 80 is paid per holding, not per district. What a mission pays in a district is multiplied by its type in `game/data/payout_scale.json` (Noble x2, Slums x0.5, others x1; a type the file does not list pays x1), so a custom city's districts pay by their `type` like the shipped ones. See [district-rewards.md](features/district-rewards.md), [section-types-and-yields.md](features/section-types-and-yields.md).

**Attaching a reward to a district id (the reward file).** A reward is a row of `Data/district_rewards.json`: `{ "districtId": "travellers_hearth", "label": "Traveller's Hearth", "grantIntel": 1, "randomDistrict": true }` (the Slums: `{ "districtId": "slums", "label": "Slums", "extraRecruits": 2 }`). A row is keyed by the **district id only, never by type**: a custom city file gets the intel reward by having a district whose `id` is `travellers_hearth` (any type in the file, any name; the shipped city has it as type Inns), and the city's other Inns districts get nothing (no gold since 2027-01-02, no intel). `grantIntel` is the intel gained (1) and `randomDistrict` must be true: at each month end the holder gets that much intel in one random district where its intel is below 5 (owner 2026-12-31: "Traveler's Hearth grants Intel in a random district every month"; [section-types-and-yields.md](features/section-types-and-yields.md), [intel-levels.md](features/intel-levels.md)). A reward row whose district the city lacks is simply not paid; the `NoRewardDistrict` warning fires only when the city has none of the rewarded ids.

## Create a new city

1. **Copy the template:** `dotnet run --project tools/CityFile -- new my_city.json` (or copy `game/data/maps/_template.json` by hand). To start from the real city instead: `dotnet run --project tools/CityFile -- export tor_caelis my_city.json`.
2. **Give it its own `id` and `name`.** The id must differ from every other city's: the built-in city has `tor_caelis`, and the game refuses a custom file with the same id (it is listed greyed). `template_town` is only the template's example id. Set `author` if you like.
3. **Set `width` and `height`**, then lay out the districts. Draw each district as a polygon; neighbours share their border points exactly. Put each `label` inside its polygon. Keep at least 8 districts. Keep the ids `slums` and `docks` if you want the district rewards.
4. **Choose a `type`** for each district from the list above; it decides the missions.
5. **Optionally add** `sea`, `river`, `walls`, `gates`, `markers`, `cliffs` for the coastal look.
6. **Check it:** `dotnet run --project tools/CityFile -- validate my_city.json`. Fix every ERROR (they all come in one run); read the WARNINGs.
7. **Look at it:** `python3 docs/mockups/city_preview.py my_city.json`, open `my_city.svg` in a browser.
8. **Add it to the game** (next sections). To make it a built-in city instead, put it in `game/data/maps/` named `<id>.json` (the file name must be the id; a built-in city is listed by the game without being copied).

A file name that starts with an underscore (such as `_template.json`) is never listed as a city, in the built-in folder or the custom folder.

## Edit a district

1. Export or open the city file (`export tor_caelis my_city.json`, then change `id` and `name` at the top).
2. Find the district by its `id` (`"id": "market"`). Change what you want:
   * **Name or text:** `name`, `shortName` (at most 12 characters), `flavor`.
   * **Type:** `type` (one of the legal types; this changes which missions the district offers).
   * **Shape:** edit the `polygon` points. A neighbour that shares a border must get the same new points, or the validator reports an overlap or a gap warning. Keep `label` inside the new shape.
3. Run `validate`. Every problem is listed with the district id and the path, for example `$.districts[12].label (district 'smiths'): The label point [..] is not inside the district's polygon.`
4. Run `city_preview.py` and look at the result.
5. Copy the file to the custom maps folder and choose the city in New Game.

Exported files list one point per line, so a changed corner is one line in `git diff`.

## Command line tool

`tools/CityFile` is a small .NET console project that uses the same code as the game (Core). It is in the solution and CI builds it.

```
dotnet run --project tools/CityFile -- export <mapId> <out.json> [--maps <folder>]
dotnet run --project tools/CityFile -- validate <file.json>
dotnet run --project tools/CityFile -- new <out.json>
```

| Command | What it does | Exit code |
|---|---|---|
| `export <mapId> <out.json>` | Writes a built-in city (looked up in `game/data/maps`, or `--maps <folder>`) as a city file: pretty-printed, fixed key order, one point per line, so exports diff cleanly. The output is validated before it is written | 0 written; 1 the export did not validate; 2 unknown id or other error |
| `validate <file.json>` | Prints every error and warning, then `OK: n districts, w warning(s)` or `INVALID: ...` | 0 no errors (warnings allowed); 1 errors; 2 file not found |
| `new <out.json>` | Writes a copy of the template (it is built into the tool, so it works from any folder). Does not overwrite an existing file | 0 written; 2 file exists or error |

An export of an export is byte for byte the same text (unit tested). Unknown keys and comments in a hand-edited file are not kept by an export.

## Preview

`docs/mockups/city_preview.py` (standard library only) draws a city file as an SVG: districts coloured by type with their short names, sea (so the coast), cliffs, river, walls, gates, markers and a legend.

```bash
python3 docs/mockups/city_preview.py <city.json> [out.svg]     # default output: next to the input, .svg
python3 docs/mockups/city_preview.py <city.json> --no-labels
xdg-open out.svg                                               # or open the file in any browser
```

It does not validate; it draws what is in the file (so you can look at a broken file too). It exits 1 with a message when the file cannot be read.

## Where the files go

The game reads every `*.json` file directly in the custom maps folder, which is **`user://maps/`** (Godot's per-app user data folder). It reads it when the app starts and again **every time the New Game settings screen opens**, so you can copy a file in and reopen the screen. A file in a sub-folder is not read (the exports go in `maps/exports/` for that reason). A file whose name starts with `_` is not read.

On the New Game settings screen the Map list shows each custom city with `(Custom)` after its name. A file that fails validation is shown **greyed**, not selectable, with its file name and the **first problem** under it. A bad file never stops the game. A custom city whose `id` is already used (by the built-in city or an earlier file) is refused the same way. The screen also prints the real path of the folder ("Custom cities: put city files (.json) in ...").

### Linux desktop

Godot 4.3 documentation, "File paths in Godot projects" (https://docs.godotengine.org/en/4.3/tutorials/io/data_paths.html), lists for Linux: `~/.local/share/godot/app_userdata/[project_name]`. The project name is "Underhanded Empire", so the custom maps folder on Linux is

```
~/.local/share/godot/app_userdata/Underhanded Empire/maps/
```

(verified on the dev host: a headless run wrote `/home/mark/.local/share/godot/app_userdata/Underhanded Empire/cf_test_maps/...` for `user://cf_test_maps`.) The folder is created the first time the game reads it. Copy by hand: `cp my_city.json "$HOME/.local/share/godot/app_userdata/Underhanded Empire/maps/"`. If the game is run from the editor with a custom user dir setting the path differs; the settings screen always shows the real one.

### Android

**The exact Android path is UNVERIFIED.** What the Godot 4.3 documentation says (quoted):

* "File paths in Godot projects" (https://docs.godotengine.org/en/4.3/tutorials/io/data_paths.html): "On mobile platforms, this path is unique to the project and is not accessible by other applications for security reasons."
* `OS.get_user_data_dir()` (https://docs.godotengine.org/en/4.3/classes/class_os.html): "On Android and iOS, this is a sandboxed directory in either internal or external storage, depending on the user's configuration."

The documentation does not give the path. So: **open New Game; the settings screen prints the real full path** of the custom folder on the device ("Custom cities: put city files (.json) in ..."), and "Export maps" prints the full path it wrote. Use that path below. (Commonly the app's internal storage is `/data/data/com.markab3.adventurersguild/files/` and external storage `/storage/emulated/0/Android/data/com.markab3.adventurersguild/files/`; both are **UNVERIFIED** guesses for this app, not tested.) The package id is `com.markab3.adventurersguild` (`game/export_presets.cfg`).

Putting a file there from a computer, **untested on a device**:

* If the printed path is under `/storage/emulated/0/Android/data/<package>/files/` (external app storage): `adb push my_city.json "<printed path>/my_city.json"`. (On recent Android versions that folder may not be writable by file manager apps; adb push usually works.)
* If it is under `/data/data/<package>/` (internal storage), `adb push` cannot write there directly. For a **debuggable** build (the debug APK; not verified here) you can go through the app's own user: `adb push my_city.json /data/local/tmp/` then `adb shell run-as com.markab3.adventurersguild cp /data/local/tmp/my_city.json <printed path>/my_city.json`. A release build is not debuggable, so `run-as` does not work for it.
* By hand: copy the file to the phone, then use a file manager app that can reach the printed folder. Internal app storage cannot be reached that way.

Taking an export off the device is the reverse: `adb pull "<printed path>" .` (external storage) or `adb shell run-as com.markab3.adventurersguild cat <printed path> > file.json` (internal, debug build).

## Export from the game

The New Game settings screen has a small **Export maps** button under the Map list. It writes the built-in map(s) as city files to `user://maps/exports/<id>.json` (today `exports/tor_caelis.json`) and shows the **full path** in the message under the settings, so you can copy the file off the device. The exports folder is not read back as maps. To use an exported file as a new city: copy it up one folder (into `maps/`) **after changing its `id`** (the built-in city already has `tor_caelis`) and its `name`. The settings screen is the only place that exists for this; the button's place is chosen, owner may change.

## Test hook

For the headless tests the custom maps folder can be moved with the environment variable `AG_USER_MAPS` (a folder path). It is unset in normal use.

## Not done yet

Open questions, not part of this work (also in [notes/open-questions.md](notes/open-questions.md)):

* **A polygon-free authoring mode:** the author gives only a centre point per district and the game builds the cells (the generator `docs/mockups/gen_city_map.py` already does this in Python).
* **An in-game map editor.**
* **Sharing cities between players.**
* **Format migration** when `formatVersion` changes (today any value other than 1 is refused).
* Rewards per city in the file (see "Rewards"), and whether the custom folder should live somewhere easier to reach on Android than the app sandbox.
* Android file access (import and export) is **not tested on a device**.
