# UI Mockups

Static HTML/PNG mockups of the main UI screens of Underhanded Empire (title since 2026-12-28; formerly Adventurer's Guild), approved by the owner on 2026-12-26. They exist to show layout and look and feel for the spec in [main-ui.md](../features/main-ui.md) and [frontend.md](../design/frontend.md). They are not game code.

**All names, numbers, colours of districts, bonuses, missions, characters and items shown are placeholders.** They are not game rules or content. Anything not stated by the owner is listed as "chosen, owner may change" in `main-ui.md`.

**Roles (2027-01-01):** the Guild and Hires mockups show a role under each name (Pickpocket, Burglar, Strong-arm, Lookout, Fence). The owner removed character roles from the game on 2027-01-01 (verbatim in [`../features/characters.md`](../features/characters.md)), so the game shows none; the mockups are kept as approved and are not edited.

Owner remark on the approved mockups: the city map should look like a medieval fantasy city map. How that art is produced is an open question (see [open-questions.md](../notes/open-questions.md)).

## Opening the mockups

Open `index.html` in a browser. Pick a screen with a hash route:

| Route | Screen |
|---|---|
| `index.html#map` | City map, no district selected |
| `index.html#map-market` | City map, Market selected |
| `index.html#map-slums` | City map, Slums selected |
| `index.html#mission` | Mission dialog (character selection) |
| `index.html#roster` | Guild: list of characters |
| `index.html#hires` | Available hires |
| `index.html#holdings` | Holdings (buildings) |
| `index.html#storehouse` | Storehouse inventory (drill down from holdings) |

`index.html` loads two web fonts (Cinzel, Crimson Text) from Google Fonts; offline it falls back to default fonts.

## Files

| File | What it is |
|---|---|
| `index.html` | The mockup pages, all routes |
| `template.html` | HTML template for the mockup pages |
| `gen.py` | Script that generates `map.svg.html` (writes to the current directory) |
| `city_preview.py` | Draws any city file ([city-files.md](../city-files.md)) as an SVG for a browser: districts coloured by type with labels, sea, river, walls, gates, markers (`python3 docs/mockups/city_preview.py <city.json> [out.svg]`, standard library only). Not part of the mockup pages |
| `gen_city_map.py` | Generates the larger MOCK city map for the game, `game/data/maps/tor_caelis.json` (35 districts, sea, river, walls, gates, flavor text; run from the repo root, seeded and reproducible; replaced the 28-district `gen_city.py` on 2026-12-29; `--svg PATH` writes a preview picture, `--check` compares with the committed file; since 2026-12-30 the city is built inside one continuous wall with 90 units of open ground outside it and no sea in the south-east). Not part of the mockup pages |
| `map.svg.html` | Generated placeholder city map (illustrative layout only) |
| `map.png`, `map-market.png`, `map-slums.png`, `mission.png`, `roster.png`, `hires.png`, `holdings.png`, `storehouse.png` | One screenshot per route |
| `sheet1-map-and-mission.png`, `sheet2-lists.png` | Contact sheets: map and mission screens; list screens |
| `city-map-sketch.jpg` | The owner's hand drawing of the map (see below) |

## Owner's map sketch (2026-12-29)

`city-map-sketch.jpg` is the owner's hand drawing of a possible map screen (photographed sideways; this is the upright copy, unaltered pixels). **Map content only: the UI elements in the drawing are ignored by owner instruction** ("We have surpassed the UI mockups"). It shows district names, water and walls. The owner's statements are in [city-map.md](../features/city-map.md); the owner-confirmed list of 35 districts is in [districts.md](../features/districts.md) (the provisional list in [map-districts-provisional.md](../notes/map-districts-provisional.md) is superseded). It is not a mockup page and is not game content.

## Note (2026-12-29): headquarters rename and storehouses

The owner statement of 2026-12-29 ([new-game.md](../features/new-game.md)) renamed the headquarters to "Headquarters" and the old headquarters district to "The Warrens". The mockup HTML, and `gen.py` use the new names (the old `gen_city.py` is gone). The PNG screenshots were not regenerated and still show the old "Thieves' Warren" label. The mockup `#storehouse` route shows a screen the game no longer has: storehouses and their inventory are not built (the owner can ask for them later); the Holdings screen in the game lists only the Headquarters.
