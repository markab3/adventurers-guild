# City Map

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25 and 2026-12-29); everything else is TBD. The 35 districts and their descriptions: [districts.md](districts.md).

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

## Owner Statement: random New Game, headquarters, four characters, intel (2026-12-29, verbatim)

> "I also want to make the New Game button actually create random conditions. When you click on New Game it should start you out with a single territory and a single holding and that should be called your headquarters. I think right now it's labeled Thieves' Warren so change it to headquarters."
>
> "You should start out with four characters, each of them level 1, with random stats and random skills. The number of enemy guilds is fine but I also want to implement a system where you have to have a level of intel on a territory to know if it is controlled by a rival guild. Right now it just shows on the map."
>
> "For every guild every other guild should start the same way: four characters, one territory each, and that's it"

(Note: the owner's last sentence reads "For every guild every other guild should start the same way"; recorded as written. Meaning taken, chosen, owner may change: every guild, the player's and every rival, starts the same way.) How this is built and every interpretation: [new-game.md](new-game.md).

## Owner Statement: intel as contacts, and the New Game settings screen (2026-12-29, later, verbatim)

> "The Intel recommendations that you laid out there sound good. I think Intel should effectively represent the contacts and network that you have grown in an area rather than just a level of information. It doesn't necessarily need to decay though. Enemy guilds can disrupt your level of intel and drop it down if they do those particular missions"
>
> "Actually I like the idea of having a seed for a particular mission. I think after you click "New Game" we should probably show a screen that lets you customize some of the settings, like the number of different enemy organizations. It would let you select a map because maps, I expect, will be static. It would let you set your starting gold and starting number of recruits. That's probably it for now. I guess it would allow you to put in a seed and view the seed that's going to be used if you start a game"

(Note: the owner's "a seed for a particular mission" is read as "a seed for a particular game"; recorded as written.)

**Consequences for the map and intel.** The intel interpretations in "Behaviour" below are APPROVED by the owner (level 1 reveals the owner, +1 from a successful Gather Intel, your own territory is always known, starting intel 0). Intel represents the contacts and network the guild has grown in a district, not just a level of information; it does not need to decay. Enemy guilds can lower your intel in a district by performing "those particular missions": which missions, by how much and when the rivals act are NOT defined and not built (rivals still do not act); Core has `WorldState.LowerIntel(district, amount)` (floor 0, unit tested) for them, and nothing calls it yet. Maps are static (owner: "maps, I expect, will be static") and chosen on the New Game settings screen; each map is a data file in `game/data/maps/`, the only one now being `tor_caelis.json` ("Tor-Caelis"); see [new-game.md](new-game.md) "New Game settings".

## Owner Statement: intel levels 1 to 5 (2026-12-30, verbatim)

> "Intel level 1: Who has control of a district
> 2: get notifications when a rival operation happens there but not what or who
> 3: notifications when a rival operation happens and what it is but not who
> 4: notifications of rival missions what and who
> 5: all rival missions plus rival holdings and characters in the district"

Readings (chosen, owner may change; all in [intel-levels.md](intel-levels.md)): the scale is 0 to 5 (the earlier MOCK cap of 6 pips becomes 5) and the player starts at 0; level 1 shows the controlling guild (the rule in "Behaviour" below, unchanged); higher levels include the lower ones; levels 2 to 4 are notices of rival operations, raised at their completion (owner, later: "I would rather the notice come at completion. You always get a message if it fails too (who and what)"); level 5 shows rival holdings, characters and running missions in the district. Rival holdings and characters are visible ONLY at intel 5: this supersedes the earlier chosen rule that intel 1 reveals holdings ([missions.md](missions.md)). Docs only, not built.

## Owner Statement: no water to the south-east, the wall, a land margin (2026-12-30, verbatim)

> "There is not water to the southeast on the map. Slums, Stretch, and Commons have wall bordering them on that side and there is land on the other side. Also the wall should not extend to the edge of the map. Include some land between the edge and the wall"

Built (card "Fix the map: land to the south-east, full wall, land margin"; the choices below are **chosen, owner may change**; walls, sea and land outside the wall have no gameplay effect):

- **No water to the south-east.** The south-east is land. The sea is on the west and south-west coast only (one sea polygon; the bay, the harbour and the river are as before).
- **A full wall.** One continuous wall line (`city_wall`) runs from the coast in the north along the north edge of the city, down the east side, along the south-east border of The Stretch, Commons and the Slums ("wall bordering them on that side"), and along the south side to the coast in the south. The districts that border it stop **at** the wall: the wall is their outer border, so no district extends beyond it. The three gates (North Gate, Main Gate on the east side in a low pass, South Gate) lie on the wall in their own districts; the wall has towers.
- **Land margin.** The wall does not touch the map edge: between the wall and the edge on the north, east, south-east and south there is a band of open ground (fields and grass, drawn, no art) of **90 map units** (chosen; the rule is at least 80). The map is larger for it: 1490 x 1180 (it was 1400 x 1000); the districts keep their shape and are moved down by 90, and the south-east corner beyond the wall is land too. The sea on the west and south-west stays at the edge of the map.
- **The land outside the wall is not a district.** A tap there selects nothing and leaves the selection alone, like a tap on water.
- Tests: `CityWallTests` (Core) and CST-12 in `coastal_map.gd`; see [integration-tests/city-map.md](../integration-tests/city-map.md).

## Owner Statements: the map sketch, water and walls, gates, district descriptions (2026-12-29, verbatim)

Seven statements, recorded exactly as written (numbered here for reference):

> (1) With the hand-drawn map sketch: "Attached is a drawing I made of a possible screen - pull layout for the map and districts from there. Think there's a lot of overlap with the proposed list. For any that are ambiguous, ask for clarification"
>
> (2) "I like water and walls. There is also a river coming in from the north bordering bridge district, south shore, warehouse, and washer. River doesn't really effect gameplay, but makes the map more immersive."
>
> (3) "Gates as shown are their own district. Gates coming in to the city could have missions similar to docks - smuggling, etc."
>
> (4) "Market is the standard bustling marketplace district. Off-market is the run down area next to the legitimate market that offers black market stuff and is a bit more seedy."
>
> (5) "Commons is kind of a green space where people graze animals etc."
>
> (6) "Traveler's Hearth is an area with several inns and stables positioned next to the east gate where most land traffic comes in."
>
> (7) "Ignore the UI elements. Picture is just for map content. We have surpassed the UI mockups. Mission times are fine in days, though the current mock data is a bit quick. Most missions should be around 20 or 30 days."

The sketch is [city-map-sketch.jpg](../mockups/city-map-sketch.jpg) (the owner's drawing; map content only, its UI elements are ignored by owner instruction, statement 7).

**Facts these statements give for the map (a summary of the quotes, not extra rules):**

- **Water and walls are part of the map look.** The owner likes them.
- **The river** enters the city from the north and borders the Bridge, South Shore, Warehouse and Washer districts. It does not affect gameplay (owner-stated); it is for immersion only.
- **Gates are their own districts** ("as shown" in the sketch). Gates may have missions similar to the docks (smuggling, etc.). Which missions: TBD.
- **Traveller's Hearth** is next to the east gate (the Main Gate: later statement, "There is no East Gate just Main Gate on the eastern side"), where most land traffic comes in.
- District descriptions (Market, Off Market, Commons, Traveller's Hearth): [section-types-and-yields.md](section-types-and-yields.md).
- Mission times (statement 7): [missions.md](missions.md) and [open-questions.md](../notes/open-questions.md) items 1g and 1k.

**District list:** the provisional list read from the sketch is SUPERSEDED by the owner-confirmed list of 35 districts in [districts.md](districts.md) (see "Owner-stated layout" below); the old list and the questions it raised are kept as history in [map-districts-provisional.md](../notes/map-districts-provisional.md). Built as DATA (2026-12-29, card "New city map data"): `game/data/maps/tor_caelis.json` holds the 35 districts with flavor text, the sea, river, walls, gates, markers and cliffs (format in [data-model.md](../design/data-model.md), generator `docs/mockups/gen_city_map.py`). Drawing the river, sea, walls and cliffs and showing the flavor text on selection is built (card "Coastal city map rendering and district flavor text", 2026-12-29): see "How the map is drawn" below. The flat renderer still ignores the decoration fields.

**Tor-Caelis placement notes (card "New city map data", MOCK geometry; doubtful points for the owner):** the cells are the Voronoi cells of one hand-placed point per district, so sizes follow point spacing, not the sketch outlines: South Shore and The Heights come out large and Main Gate small. Mist View does not reach the coast (North Lighthouse and Watch Cliffs take it), although its text speaks of cliffs at its feet. The sketch frame was first read as land running off the map to the south (South Gate and the Slums touch the south edge) and the diagonal south-east edge as coast; **since the owner statement of 2026-12-30 (above) the south-east is land and the diagonal edge is the city wall**. Oerwall is an interior district as drawn, although its text says it lay outside the old wall. Potters' Rise is not on the sketch; it sits on the river mouth next to Warehouse and Docks. The river follows district borders (north-west bank: Washer District, Bridge; south-east bank: South Shore, Warehouse, Potters' Rise); its last stretch runs along the south edge of Bridge to the bay. Since 2026-12-30 the wall is one continuous line from the northern coast to the southern coast (north, east, south-east, south) with a 90 unit land margin outside it. The MOCK types and elevation hints are in [data-model.md](../design/data-model.md).

## Owner Statement: districts, descriptions and flavor text (2026-12-29, verbatim)

The owner gave descriptions of the districts in four batches (recorded verbatim in [districts.md](districts.md)), then wrote (the last two sentences of batch 4; the leading space is the owner's):

> " I think that's it. Each district should get this flavor text shown when you select it."

The owner confirmed the list of districts is complete (concierge reading of "I think that's it"; the final list is the 35 in [districts.md](districts.md)). Each district shows its flavor text when selected. **Chosen, owner may change:** a district's flavor text is the owner's in-world description with designer asides removed (one change, Ironhold; Oerwall flagged and left as written; full list in [districts.md](districts.md) "Flavor text: definition"). Districts the owner has not described have "No owner description yet". Where and how the flavor text is shown: [main-ui.md](main-ui.md).

## Owner Statement: the city's name (2026-12-29, verbatim)

> "City name shall be Tor-Caelis"

The city (the map) is named **Tor-Caelis**, hyphenated as written. Chosen, owner may change: map id `tor_caelis`, file `game/data/maps/tor_caelis.json`, display name "Tor-Caelis" (the New Game Map list and the map's `name`). It replaced the placeholder name "Old City" (`old_city.json`) in code, data, tests and docs; old owner quotes that mention the old placeholder are not changed. Only the display name and the id and file name changed: the repository, the namespaces and the game title "Underhanded Empire" did not.

## Owner Statement: export and import the city (2026-12-29, verbatim)

> "The information for the city should be able to be exported and imported. I want to have a file with all the districts in it so I can edit or create new ones and add them to the game easily."

Built as **city files** (card "City file: export, validate, preview and import custom cities"); the full description, field reference, steps and tools are in [../city-files.md](../city-files.md), the JSON Schema in [../city-file.schema.json](../city-file.schema.json). Summary (chosen, owner may change):

- One JSON file holds a whole city: `formatVersion`, `id`, `name`, optional `author` and `notes`, the size, every district (id, name, shortName, type, polygon, label point, flavor, optional elevation) and the decoration (sea, river, walls, gates, markers, cliffs). The built-in city uses the same format; its file is `game/data/maps/tor_caelis.json`.
- **Validation** (Core `CityFile`) reports all problems with district id and JSON path: bad `formatVersion`, duplicate ids, missing fields, unknown district types (`game/data/district_types.json`), polygons with fewer than 3 points or crossing themselves, overlapping districts, points outside the map, labels outside their district, a `shortName` over 12 characters, fewer than **8 districts** (the minimum, chosen), districts under 100 square map units. Warnings (do not block): no flavor text, no district with the id `slums` or `docks` (the monthly rewards then do not apply), gaps between districts.
- **Tools:** `tools/CityFile` (`export`, `validate`, `new`) and `docs/mockups/city_preview.py` (a picture of the city).
- **In the game:** every `*.json` in the user maps folder (`user://maps/`) is read at start and each time the New Game settings screen opens, and listed in the Map list as "Custom"; a file that fails validation is shown greyed with its first problem and cannot be chosen. A New Game on a custom city places every guild in that city's districts, and mission availability for its districts follows their type. The **Export maps** button on the New Game settings screen writes the built-in map to `user://maps/exports/<id>.json` and shows the full path.
- The monthly district rewards are **not** in the city file; they are keyed by district id (`slums`, `docks`) in `Data/district_rewards.json`.
- Not done (open questions): a polygon-free authoring mode (only a centre point per district), an in-game map editor, sharing cities between players, format migration when `formatVersion` changes. Android file access is not tested on a device.

## Owner-stated layout (2026-12-29)

Everything below is stated by the owner (verbatim in [districts.md](districts.md) and the statements above) unless marked as the worker's reading. The owner said to use the sketch for layout (statement 1); where the sketch and the owner's text conflict, the text wins. Nothing here is built.

**Water, walls and gates (owner likes water and walls):**

- Sea and bay on the west and south-west coast (no sea to the south-east: owner statement 2026-12-30, above). The coastline to the west and south rises and ends in cliffs around Mist View ("trapping the cool mists at their feet"); North Lighthouse has tall cliffs against the sea and a lighthouse on its tip.
- A harbour with docks; Pearl lies on the "protected harbor"; Watch Cliffs is a fortified area overlooking the bay, from where "the city can attack boats that try to invade the harbor"; Marina houses pleasure boats.
- The river enters from the north and borders the Bridge, South Shore, Warehouse and Washer districts. Washer District is as high upstream as possible. South Shore is on the south shore of the river. **The river has no gameplay effect** (owner: "River doesn't really effect gameplay, but makes the map more immersive."). Water and walls likewise have no stated gameplay effect.
- City walls with gates. The walls moved outward once: Oerwall used to lie just over the old city walls; The Brambles is now within the city walls; Northreach is land the expanded walls originally enclosed empty. The Bridge district was a gate to the city before it expanded (a dense neighbourhood built out of the old fortifications on the far side of the river).
- Three gates, each in a district: North Gate and South Gate are "just neighborhoods with city gates in them"; the Main Gate is on the eastern side, in a low pass. **There is no East Gate, only the Main Gate.** Gate missions: TBD.

**Adjacency and position constraints given by the owner (use as hard checks):**

- North: Bridge has the large bridge over the river; Mist View is west of Bridge; Washer District is furthest upstream; the river borders Bridge, South Shore, Warehouse and Washer District.
- Warehouse is near the waterfront and the artisan districts. Potters' Rise sits between Warehouse and Docks, near water (it needs clay deposits); Warehouse and Docks must still share a (short) border.
- The Main Gate is on the eastern side in a low pass; The Heights sits above it and is next to Big Hill, higher than Big Hill on its north-eastern side; Traveller's Hearth is next to the Main Gate; Market sits between the docks and industry and the Main Gate; Off Market is south of Market; The Stretch borders Off Market and Slums; Commons is a green space.
- Basin is low, downhill from Smiths, and drains to the bay.
- Temple is next to Moonstone; Marina serves Moonstone and Pearl (so it is by the water, near both); Pearl is on the protected harbour; Academy has a tall tower.
- The Brambles is on the south end of the city, low and flat; Smugglers' Shore is a rocky shoreline next to The Brambles; Moonstone is near The Brambles.
- Citadel is central, on a rocky outcrop above the surrounding area; Old Guard houses administrative elites and military leaders; Ironhold has the barracks and heavy military and state presence.

**The sketch (worker's reading, 2026-12-29; the sketch is the primary source for where districts sit, [city-map-sketch.jpg](../mockups/city-map-sketch.jpg)):** its wall, gate (N Gate, S Gate, Main Gate) and coast marks apply. Roughly: North Gate, Northreach, Washer and North Lighthouse along the north; Bridge below Northreach with Mist View west of it and Watch Cliffs on a peninsula to the south-west; South Shore east of the river; Warehouse, Big Hill and The Heights across the middle north; Docks on the west coast with Artisans District east of it, Market east of that, then Traveller's Hearth, Main Gate and Commons on the east edge, Off Market below them, The Stretch south-east; Basin and Smiths below Docks and Artisans District; Citadel and Old Guard in the centre with Temple below; Pearl, Academy and Marina along the west coast; Moonstone, The Brambles and Smugglers' Shore in the south-west; Ironhold, South Gate and Slums along the south, Oerwall between Old Guard and Slums. This is a reading of a hand drawing, not a layout rule.

**Doubtful placements (for the owner or the map card to confirm):**

- The sketch has no Potters' Rise; its place between Warehouse and Docks is from the owner's text.
- Off Market is drawn south-east of Market, below Traveller's Hearth; the text says south of Market (text wins).
- Oerwall is drawn as an interior district between Old Guard and Slums; the text says it lay just over the old walls. The sketch shows no inner (old) wall, so which edge of Oerwall was the old wall is not shown.
- The label over Mist View is overwritten by a scribble (an unreadable crossed-out word on the north-west peninsula); the Mist View label itself is readable.
- Smiths is drawn east of Basin at the same height, not above it; "downhill from Smiths" is a slope statement, not a compass direction, and needs no change.
- The sketch labels are "Artisan" (the district is Artisans District), "Wash" (Washer District), "Barracks" crossed out beside "Ironhold", and small writing "Main Gate" at the east edge.
- Pearl and Academy are drawn on the west coast beside each other, with Marina south of them; the owner's text puts Pearl on the protected harbour and Marina serves Moonstone and Pearl. Consistent, but the exact shoreline is not shown.

## Layout vs flavor text (checked 2026-12-31)

The owner's flavor texts of 2026-12-31 ([districts.md](districts.md)) state layout: Artisans District is "close to both the docks and the market"; Smiths are "near to the military and administrative institutions" (read as Ironhold, the barracks, and the Citadel, the administrative center; concierge reading). Checked against `game/data/maps/tor_caelis.json` (map 1490 x 1180 units). **"Near" = shares a border, or the polygons are at most 50 units apart (chosen, owner may change).** The tests are in `CityMapLayoutTests` (`ArtisansDistrict_IsNearBothDocksAndMarket`, `Smiths_AreNearTheCitadelOrIronhold`).

| Statement | Actual map | Result |
|---|---|---|
| Artisans District close to the Docks | borders Docks | holds |
| Artisans District close to the Market | borders Market | holds |
| Smiths near the Citadel | does not border it; closest points 33.5 units apart | holds (within 50) |
| Smiths near Ironhold | does not border it; closest points 125.4 units apart | not within 50, but the statement needs only one of the two institutions |

Other borders: Artisans District borders Warehouse, Docks, Smiths, Big Hill, Market and Basin. Smiths border Artisans District, Market, Off Market, Basin, Old Guard (home of "administrative elites and military leaders") and Oerwall. Nothing was moved. If the owner reads "near the military and administrative institutions" as both Ironhold and the Citadel, or "near" as less than 50 units, Smiths would fail against Ironhold; that is listed in [open-questions.md](../notes/open-questions.md) item 1l ("Layout vs flavor text").

## How the map is drawn (built 2026-12-29; chosen, owner may change)

Owner: "I like water and walls." and the river "makes the map more immersive" (both verbatim above). The coastal look is a second renderer, `CoastalMapRenderer`, behind `IMapRenderer` and the default; `FlatMapRenderer` is kept and switched on by the DEBUG panel toggle "Flat map renderer" (debug builds only). All art is procedural (polygons, lines, a seeded pseudo-random building texture): no external art, no copyrighted assets. Every colour and size is a look choice.

- **Open ground** (2026-12-30) outside the wall: a slightly greener, darker tone than the city parchment with grass tufts and ploughed field plots (lighter or darker rectangles with furrows and a hedge line), all procedural and seeded, kept away from districts, the sea, the river and the wall. It is in the cached sea layer, behind everything.
- **Sea** beyond the coast in a deep blue with a soft shoreline (three widening translucent bands and a foam line along the coast edges, not along the map frame) and scattered wave marks.
- **River** from the north to the sea: a wide wavy blue band (the file's width, with a small sideways wave) with a darker edge and a light centre glint. **Bridge** drawn across it at the Bridge marker. No gameplay effect.
- **Cliffs**: a dark coast line with short strokes pointing inland along the west and south coast (the file's cliff lines).
- **City walls**: one thick stone-coloured line (with a soft shadow on the open ground and a dark outline) round the whole city, small square towers about every 105 map units, at the wall ends and at each corner where the wall turns, and the three gates (North Gate, Main Gate on the east, South Gate) as gate icons on the wall (two flanking towers, a gatehouse, a dark passage with a gold portcullis).
- **Lighthouse** marker at North Lighthouse: a striped tower with a warm glow.
- **Districts** are drawn as land in a parchment or stone tone (stone for Military, Civic and Gate, green-tinged for Park, darker for Slums) with a procedural building texture (small roofs on a slightly rotated grid with lanes left out; round tree crowns in the Commons) and a light shade on high ground (Elevation above 50: The Heights, Big Hill, Citadel and others). On top, as before: owner colour (the player's saturation grows with control, a rival's colour is lighter), diagonal hatching for a rival's old information, a lighter dark overlay with hatching for Unknown, territory border, thin dark district borders and the gold selection ring.
- **Taps**: water, the river, the bridge, the walls and the gates **never intercept a tap**. The decoration lives in `Node2D` layers (they cannot take input) and `MapView` decides the selection from the district polygons alone: a tap goes to the district under the finger (the river and walls lie on or between districts, so the district below is selected), and a tap on open water selects nothing and leaves the current selection as it is. Tested by `tests/integration/coastal_map.gd` (CST-02 to CST-05).
- **Labels** are drawn in screen space at a fixed pixel size (light text on a dark outline, readable on parchment and on owner colours), use the district's `shortName`, and are hidden when they do not fit inside their district or would overlap a more important label (the existing `LabelPlacement` rule), so zooming in shows more of them. At the lowest zoom (the whole map in a phone width) most labels are hidden.
- **Zoom and pan**: unchanged rules (`MapCamera`), now on the 1490 x 1180 map (the camera takes the size from the file; the 0.279 lowest zoom quoted for the old 1400 x 1000 map no longer applies): the whole map fits at the lowest zoom, the highest zoom is 2.5, pan is clamped. A New Game opens at zoom 1 (MOCK) centred on the player's starting territory (the pan limits may stop the centring at an edge).
- **Performance**: the picture is cached in layers drawn once in map space and only moved and scaled on pan or zoom (Godot keeps the recorded draw commands): sea layer (open ground, sea and shore; behind the view), land layer (land and building texture), district layer (owner colours, hatching, borders, ring), decoration layer (river, bridge, cliffs, walls, towers, gates, lighthouse), label layer. The sea, land and decoration layers are redrawn only when the map changes; the district layer when the display data or the selection changes or the zoom moves to another 1.25x step (so thin lines keep their pixel width); only the labels are redrawn on every pan or zoom step. Measurement in the headless run, see [integration-tests/city-map.md](../integration-tests/city-map.md): this is CPU time of the draw code with the dummy renderer, **not** a device frame time; performance on a phone is not measured.

## Requirements Satisfied

REQ-002, REQ-003, REQ-020, REQ-021, REQ-022, REQ-023, REQ-050 (see [requirements.md](../spec/requirements.md))

## Behaviour

**Intel visibility rule** (built 2026-12-29; owner-stated that a level of intel is needed, the level and the rest chosen, owner may change; details in [new-game.md](new-game.md)):

- A district you HOLD (control at or above the threshold and the highest, `WorldState.HolderOf`) is always known: its control is shown, live. If a district stops being yours (a rival took it, or your control fell), you know: with no intel there it shows as UNKNOWN at once; with intel 1 or more it shows the current holder (or nobody) and control at once, not the old "yours" snapshot (chosen, owner may change; card "Rival debug view").
- For any other district the owner (a rival, or nobody), the control and the rival's name are shown only when your intel in that district is 1 or more (chosen level). With less intel the district is UNKNOWN: dark hatched with "no information" on the map, and "Unknown: need intel" for the control and owner in the action pane. Neutral districts are hidden the same way (you cannot tell neutral from rival without intel).
- The game keeps a **snapshot** per district: owner, control and the game date taken ("only show the last obtained information"). It is taken when intel first reaches 1 (a successful Gather Intel) and refreshed on every game day while intel in that district is 1 or more. A snapshot is not shown before it exists. A snapshot older than the current day is shown with "last known: <date>". The snapshot records the TRUE holder and control (`HolderOf`), so it diverges from reality when a rival changes the district after the snapshot was taken: in the running game the daily refresh makes a district with intel at most one day old, and a snapshot that nobody refreshes (tested) shows the old holder while a rival holds the district now. The map and action pane never show a rival's goal or missions.
- Intel rises by 1 (cap: the MOCK pip count, 6) when a Gather Intel mission succeeds in the district; no other mission changes intel yet. Starting intel is 0 everywhere. Intel does not decay (owner: "It doesn't necessarily need to decay though"). Intel can be LOWERED by enemy guilds' missions (owner, 2026-12-29, later; `WorldState.LowerIntel`, floor 0): the missions, the amount and the timing are TBD and not built, so nothing lowers intel yet. With intel below 1 a district you do not own is Unknown again; the snapshot is kept but not shown. **Cap superseded 2026-12-30 (docs only): the scale is 0 to 5, see [intel-levels.md](intel-levels.md); the +1 per success, no decay and no lowering missions stand.**
- Each guild starts in one random district, never shared; every other district starts at control 0 for every guild. The map shape (the district list) is fixed, only the starting positions are random.
- The headquarters is marked with the star on the map in the player's starting district.

**Holding a district and the control contest (built 2026-12-30, chosen, owner may change; `WorldState.ChangeControl` and `HolderOf`, see [rival-ai.md](rival-ai.md)):**

- Control is a zero-sum contest per district: when a guild gains control in a district through a successful mission, the gain is taken from the other guilds' control there, highest first, floor 0, so the total control in a district never exceeds 100 (`ControlMax`).
- A guild **holds** a district when its control there is at or above the territory threshold (existing, MOCK 50) and is the highest control in that district. Being at or above the threshold without being the highest does not hold it.
- Built readings: a tie for the highest control holds nobody; equal controls are taken from in guild list order; when the other guilds hold less than the gain, the rest comes from unclaimed control. `WorldState.OwnerOf` stays the start territory list (it only places guilds at New Game); the map, the snapshot and the district panel follow `HolderOf` since the card "Rival debug view" (2026-12-30).
- Held districts pay the district's monthly income to the holder at month end ([section-types-and-yields.md](section-types-and-yields.md)).
- The existing loss from Fight Broke Out reduces the mission guild's control. The intel and snapshot rules above did not change; rivals changing control makes the player's last known information diverge from reality ([rival-ai.md](rival-ai.md)).

Everything else: TBD.

## Data

The district list, names, types, flavor text and decoration (sea, river, walls, gates, markers, cliffs; no gameplay effect) come from `game/data/maps/tor_caelis.json`; ownership, control, intel and snapshots live in the Core `WorldState` (see [data-model.md](../design/data-model.md) "World state"). The old MOCK ownership table is gone.

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- How control level rises and falls (chosen 2026-12-30: successful control missions add a MOCK amount, zero-sum; see Behaviour)
- Whether control gained by one guild should really be taken from the others (chosen: yes) and what a tie at the top means ([open-questions.md](../notes/open-questions.md) item 1p)
- The threshold value
- Which missions enemy guilds perform to lower the player's intel and by how much (owner: "those particular missions"; undefined)
- How many maps there will be and the map selection data format (chosen: one file per map in `game/data/maps/`, id = file name; see [new-game.md](new-game.md))
- How intel rises (other than Gather Intel, +1) and decays, its scale, and whether intel is per district only (Update 2026-12-30: the scale is 0 to 5, owner levels in [intel-levels.md](intel-levels.md); the rest stays open.)
- Which intel level reveals a district's owner (chosen: 1), and whether neighbouring districts of a known district are visible (Update 2026-12-30: the owner defined level 1 as "Who has control of a district", so 1 is now the owner-stated level.)
- Whether the map shape is randomised or fixed (chosen: fixed, only the starting positions are random)
- Rival guilds' number, names and behaviour: see [victory-and-rivals.md](victory-and-rivals.md). City watch: TBD (the owner said only "local constabulary" and "authorities")
- Whether "district" and "section" are the same thing
- Map representation: vector polygons or painted art with regions
- City size and number of sections
- District list: owner-confirmed, 35 districts ([districts.md](districts.md)); the provisional list is superseded. Open: districts with no owner description, the district types for mission lists, how the 37-district proposal maps onto the new list ([open-questions.md](../notes/open-questions.md) item 1l). The 35 districts are in the map file (MOCK geometry from the sketch; doubtful placements listed in the PR for card "New city map data")
- Whether gates get missions (open-questions.md items 1k and 1l). How the river, water, walls and gates are drawn: built as chosen below ("How the map is drawn"); the owner may change the look
- The map's name: owner statement 2026-12-29, "City name shall be Tor-Caelis": map id `tor_caelis`, file `game/data/maps/tor_caelis.json`, display name "Tor-Caelis"
