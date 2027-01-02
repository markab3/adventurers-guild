# New Game

**Status:** Built and headless tested (2026-12-29), not tested on a device. Core (world, generator, intel rule) is unit tested; the map, action pane, Holdings, Guild and Hires screens show the generated game, and a DEBUG panel shows the seed. The generator is configurable by `NewGameSettings` (enemy guilds, map, starting gold, starting recruits, seed; Core, unit tested, 2026-12-29); **the settings screen is built and headless tested (2026-12-29, not tested on a device)**: New Game on the title opens it, Start generates the world from the values and the seed shown. All numbers are MOCK.

## Summary

New Game creates random starting conditions. Every guild, the player's and each rival's, starts the same way: level 1 characters (two by default since 2027-01-01), one territory and one holding (its headquarters). Who controls a district is hidden from the player until they have a level of intel there. Before the game starts the player is to be able to customise a short list of settings (see "New Game settings" below).

## Owner Statements

## Owner Statement: random New Game, headquarters, four characters, intel (2026-12-29, verbatim)

> "I also want to make the New Game button actually create random conditions. When you click on New Game it should start you out with a single territory and a single holding and that should be called your headquarters. I think right now it's labeled Thieves' Warren so change it to headquarters."
>
> "You should start out with four characters, each of them level 1, with random stats and random skills. The number of enemy guilds is fine but I also want to implement a system where you have to have a level of intel on a territory to know if it is controlled by a rival guild. Right now it just shows on the map."
>
> "For every guild every other guild should start the same way: four characters, one territory each, and that's it"

(Note: the owner's last sentence reads "For every guild every other guild should start the same way"; recorded as written. Meaning taken, chosen, owner may change: every guild, the player's and every rival, starts the same way.)

Earlier owner statements this builds on: a recruit starts at level 1 with "a random skill that their stats allow" ([characters.md](characters.md), 2026-12-28); "Each character will get a random portrait and name when created" (same file); the map should "only show the last obtained information - which will diverge from reality" ([city-map.md](city-map.md)); Gather Intel: "Case the district and increase your Intel level" ([missions.md](missions.md)).

## Owner Statement: intel as contacts, and the New Game settings screen (2026-12-29, later, verbatim)

> "The Intel recommendations that you laid out there sound good. I think Intel should effectively represent the contacts and network that you have grown in an area rather than just a level of information. It doesn't necessarily need to decay though. Enemy guilds can disrupt your level of intel and drop it down if they do those particular missions"
>
> "Actually I like the idea of having a seed for a particular mission. I think after you click "New Game" we should probably show a screen that lets you customize some of the settings, like the number of different enemy organizations. It would let you select a map because maps, I expect, will be static. It would let you set your starting gold and starting number of recruits. That's probably it for now. I guess it would allow you to put in a seed and view the seed that's going to be used if you start a game"

(Note: the owner's "a seed for a particular mission" is read as "a seed for a particular game"; recorded as written. Reading chosen, owner may change.)

**Consequences.**

- The intel interpretations laid out earlier are APPROVED by the owner: intel level 1 reveals the owner of a district, +1 from a successful Gather Intel, your own territory is always known, starting intel is 0.
- Intel is described by the owner as the contacts and network the guild has grown in an area, not just a level of information. It does not need to decay (it does not).
- Enemy guilds can lower the player's intel in a district by performing "those particular missions". Which missions, by how much and when the computer-played rivals act are NOT defined and NOT built; rivals still do not act. Core has `WorldState.LowerIntel(district, amount)` (floor 0) with unit tests so those future missions can use it; nothing calls it yet. Not a REQ: there is nothing testable until the missions are defined.
- The New Game settings are the owner-stated list and nothing else ("That's probably it for now"): the number of enemy guilds, the map, starting gold, starting number of recruits, and a seed that can be typed and whose value is visible before starting.

## Owner Statement: the city's name (2026-12-29, verbatim)

> "City name shall be Tor-Caelis"

The map is named **Tor-Caelis** (hyphenated as written): map id `tor_caelis`, file `game/data/maps/tor_caelis.json`, display name "Tor-Caelis" (chosen, owner may change). It is the New Game settings screen's default and, so far, only built-in map; it replaced the placeholder "Old City". See [city-map.md](city-map.md).

## Owner Statement: export and import the city (2026-12-29, verbatim)

> "The information for the city should be able to be exported and imported. I want to have a file with all the districts in it so I can edit or create new ones and add them to the game easily."

The Map list of the settings screen is where imported cities appear and where the Export maps button is (chosen, owner may change; the settings screen is the only place that exists). See "Maps" below and [../city-files.md](../city-files.md).

## Owner Statements (2026-12-30, verbatim)

> "Infamy starts at 0 for a new game."

> "At least one of the initial characters you start with should have Gather Information."

**Consequences (built 2026-12-30; details chosen, owner may change).**

- **Infamy starts at 0** in the New Game: `GuildState.Infamy` is 0 and the status bar lights no pip. See [infamy.md](infamy.md).
- **Gather Information on every guild.** After a guild's starting characters are generated, if none of them has Gather Information (with the 2 starting characters of the 2027-01-01 default, as with any other count, at least one of them ends up with it), the character with the highest Cha gets it at level 1 as their one starting skill (it replaces their random skill; the first such character on a tie). Level 1 needs Cha 10 ([characters.md](characters.md)); if even the highest Cha is below 10, that one character's six stats are re-rolled from the same seeded stream until Cha is 10 or more. Stats never change after this ("stats are static after generation", owner 2026-12-28), characters stay level 1 with every count 0 and one skill. The owner wrote "you" (the player); applying the same rule to every guild keeps all guilds starting the same way (chosen). It also holds for any starting recruits setting from 1 to 8. The same settings and seed give the same characters. Code: `NewGameGenerator.EnsureGatherInformation`; tests `StartingGatherInformationTests`.
- **Mission lists per district** follow the district type (owner 2026-12-30, [missions.md](missions.md)); a New Game works on every legal district type, including the new `BlackMarket` (Off Market).

## Owner Statement: 2 starting characters and 160 starting gold (2027-01-01, verbatim)

> "Default to 2 starting characters - one still has gather info and 160 starting gold."

Reading (chosen, owner may change):
- The New Game defaults are 2 starting recruits (`NewGameSettings.DefaultStartingRecruits`) and 160 starting gold (`DefaultStartingGold`). The ranges stay: recruits 1 to 8, gold 0 to 10,000.
- The recruits setting applies to every guild, so the player and every rival start with 2 characters and 160 gold (all guilds start the same way, as before).
- "One still has gather info" is the existing Gather Information rule (above): at least one of the player's starting characters has Gather Information, for any recruit count including 1, 2 and 3. It is tested over many seeds.
- Observation, not a rule: two level 1 characters cost 40 a month in wages (20 each, [characters.md](characters.md)) and the headquarters pays 80 a month ([guild-finances.md](guild-finances.md)), so the guild starts in surplus; 160 gold buys about three Establish missions.
- The rival simulation tool keeps its own `StartingRecruits` option (4) that the rival tuning tables were made with; it is not the New Game default.
- Characters have no role (see [characters.md](characters.md), "remove the character roles", 2027-01-01).

Other owner statements of 2027-01-01 (verbatim), recorded here because the same cards made them; they do not change how a game starts, except that a mission now rewards experience and a level-up costs gold once the game is running ([character-progression.md](character-progression.md), [characters.md](characters.md), [mission-resolution.md](mission-resolution.md)):

> "They have roles assigned to them like Fence or Strong-Arm looks like. Remove those. They don't seem to line up with skills or stats."

> "Split experience for successful missions across all characters that took part. If a mission requires 2 skills, it now rewards 2 successes. If it requires skills above level 1, each level rewards an additional point. Each "warm body" extra character required adds a point as well. This is all for just the required items not the optional ones. If a mission requires thievery level 3 and intimidation level 1, it would be 4 points. If a single character covered both skills, they could possibly earn 4 points worth on their own. If you put 4 characters on a patrol, they would each only get 0.25 though."

> "Round up instead of down so that if I send 3 characters on patrol 3 times, they all level up."

> "The idea was to dilute the split - otherwise it was way too easy to level people up by throwing them on missions as extra characters."

> "Add a gold charge for leveling up - 20 gold"

Consequence worth knowing at the start: with 160 gold a new guild can pay for 8 skill levels at 20 gold each, but nothing else (observation, not a rule).

## Requirements Satisfied

REQ-020, REQ-021, REQ-022, REQ-023 (see [requirements.md](../spec/requirements.md)). REQ-020's "four characters" was the default of the recruits setting until 2027-01-01 (now 2); with another setting every guild gets that many (REQ-023). REQ-020 itself is unchanged.

## Behaviour

Interpretations (all chosen, owner may change; the PR lists the same):

1. **Guilds.** The player plus the three existing MOCK rival guilds (the owner: "The number of enemy guilds is fine"). Names and colours stay the existing MOCK ones (Crimson Hand, Silver Serpents, Iron Syndicate).
2. **Every guild starts with:** the starting recruits (2 by default since 2027-01-01, 1 to 8) characters at level 1 with random stats and ONE random level 1 skill their stats allow ("random skills" is read as each character having a random skill, not several); one territory, a district chosen at random, a different one for each guild, so no two guilds share a district; one holding, its headquarters, located in that territory (implied by "single holding" and "same way"). Nothing else: no storehouses, no extra territory, no extra characters.
3. **Portraits and names** come from the existing generators. No portrait is repeated across all 16 starting characters (and the hire candidates avoid them too) while unused portraits remain.
4. **Starting control** in a guild's own district is a MOCK value (60) above the territory threshold (MOCK 50), so it counts as territory. In every other district every guild has control 0.
5. **Starting gold** is 160 (owner statement 2027-01-01; it was a MOCK 1,240). Rival gold is not modelled.
6. **Headquarters.** The player's holding is called "Headquarters". The district formerly named "Thieves' Warren" became an ordinary district "The Warrens" and then went away with the 28-district MOCK map (2026-12-29: the 35-district Tor-Caelis map has no such district; the player starts in a random district), because the headquarters is a holding placed in a random district. The Holdings screen shows only the Headquarters; the MOCK storehouses and their inventories are removed (the owner can ask for storehouses later; not built).
7. **Seed.** A world is generated from an integer seed; the same seed gives the identical world. The settings screen shows a random seed that the player can replace or reroll (see "Settings screen"); the world keeps the seed in use (`WorldState.Seed`) and the DEBUG panel shows it so a start can be reproduced. Tests use fixed seeds.
8. **Hires.** The candidates on offer are generated fresh at New Game from the same random stream, avoiding every starting character's portrait and name: the three base candidates (the MOCK extra candidate "from a controlled area" is not offered at a New Game, chosen, because the one random starting district is not the old MOCK Slums).
9. **Intel rule.** Intel level 1 or more in a district reveals who controls it (chosen threshold; the owner stated only that "a level of intel" is needed). Your own territories are always known. Starting intel is 0 in every district. Without it a district you do not own is UNKNOWN: drawn dark hatched with "no information" on the map, and the action pane shows "Unknown: need intel" for the owner and control lines. The rival's name is hidden too.
10. **Intel rises** when a Gather Intel mission succeeds in that district: +1, capped at the MOCK pip count (6). No other mission changes intel in this version. Intel does not decay (no owner statement). **Cap Superseded 2026-12-30 (docs only): the cap is 5 (the owner's five levels), not the MOCK pip count 6, see [intel-levels.md](intel-levels.md).**
11. **Last known information.** Per district the world keeps a snapshot of the owner, the control and the game date it was taken. The snapshot is taken the moment intel first reaches the revealing level and refreshed on every game day while intel in that district is 1 or more. With intel 0 no snapshot is shown (the district is unknown). A snapshot older than the current day is shown as "last known: <date>". Because intel never decays in this version, a known district is always fresh; the information only diverges from reality once rivals act and intel can fall, both future features.
12. **Rivals do not act yet** (the owner said the computer plays them but has not defined how). Rival territories do not change in this version.
13. **Mission availability.** The missions a district lists are derived from the mission catalogue for any district: every mission whose district types allow the district's type, locked by MOCK minimums of the player's control and intel there where the old MOCK lists stated one (Bribe Guards Control 10+, Make Contact with Supplier Control 20+, Tail Agent Intel 2+, Root Out Enemy Holding Intel 3+); Shakedown, Blackmail, Smuggle Contraband and Fence Items are listed but always locked with their old MOCK reason (their real requirement is undecided). Gather Intel has no minimum, so every district, however unknown, can be investigated.
14. **The running game is the generated world.** The Guild screen shows the world's player characters (two by default) (all idle at the start: the MOCK "Sela on a mission" and "Jory wounded" situations belong to the old MOCK roster and are not applied), Hires the generated candidates, the status bar the MOCK 1,240 gold. A main scene started without New Game (the integration tests and a scene run from the editor) still gets the legacy MOCK start (six MOCK characters on world seed 1, `MockData.PendingSeed` unset); this is a test fixture, not a game mode, and goes away when those tests are moved to generated games.

## New Game settings (owner statement 2026-12-29, later; Core and screen built)

All interpretations below are chosen, owner may change; every number is MOCK.

| Setting | Default | Range / rule | Notes |
|---|---|---|---|
| Enemy guilds (`EnemyGuildCount`) | 3 | 1 to 5, and at most (districts of the map - 1) | MOCK rivals in order: Crimson Hand, Silver Serpents, Iron Syndicate, Ashen Lanterns, Gilded Knives (the last two added for this; names and colours MOCK). N enemies use the first N |
| Map (`MapId`) | the only map, `tor_caelis` ("Tor-Caelis") | an id in the map catalogue | Maps are static and listed by id and display name. Selecting a map changes only the geometry and districts. See "Maps" below |
| Starting gold (`StartingGold`) | 160 (owner, 2027-01-01) | 0 to 10,000 | The player's gold. Rival gold is not modelled |
| Starting recruits (`StartingRecruits`) | 2 (owner, 2027-01-01) | 1 to 8 | Applies to EVERY guild (the player's and each rival's), so all guilds still start the same way (the owner's earlier "every guild ... same way") |
| Seed (`Seed`) | random | any non-negative number | See "Seed" below |

**Validation.** `NewGameSettings.Problems(content)` lists the reasons a set of values is refused (unknown map, a value out of range, more enemies than the map has districts for or than rival guilds exist); `NewGameGenerator` refuses invalid settings with those reasons (`ArgumentException`); `NewGameSettings.Clamped(content)` moves every value to the nearest legal one (an unknown map becomes the default map) for the settings screen to use. Portrait check: every starting character needs its own portrait, and so do the hire candidates, so (enemy guilds + 1) x recruits + candidates (3 base + extras) must not exceed the 54 portraits. The ranges keep this true (6 x 8 + 3 = 51); the check is still made in case a range or the portrait set changes, and `Clamped` lowers the recruits until it holds.

**Maps.** A map is one data file in `game/data/maps/` in the existing city file format ([data-model.md](../design/data-model.md)) with an optional top-level `"name"`. The file name without `.json` is the map id; the display name is `"name"` (the id when absent). Adding a map means dropping a file in that folder: the catalogue (`MapCatalogue`) is built from whatever is there, listed in id order, the first being the default. Every built-in map file must be valid (a unit test checks all of them: valid polygons, no overlaps, at least 20 districts, unique ids; a file whose name starts with `_`, the city file template, is not a map). **Custom maps** (card "City file ..."): every `*.json` in the user maps folder `user://maps/` is added to the list, read at start and each time this screen opens, labelled "(Custom)"; the format and checks are in [../city-files.md](../city-files.md) (a custom city needs at least 8 districts, chosen); a file that fails validation is listed greyed with its first problem and cannot be chosen; a New Game on a custom city starts every guild in that city's districts. The **Export maps** button writes the built-in map to `user://maps/exports/<id>.json` and shows the full path. The built-in map is `tor_caelis.json` ("Tor-Caelis", the former `mock_city_districts.json`, MOCK). How the owner wants maps authored, how many there will be and whether a map carries more than geometry and districts is not decided (open questions).

**Seed.** The seed is a number; the same settings plus the same seed give the identical world (unit tested). The screen works like this (chosen, built): a randomly drawn seed is shown from the start with a Reroll button; a text box lets the player type one; blank means "use the seed shown"; typed digits are that number; any other typed text is hashed to a number deterministically so that words work as seeds (`SeedText.ToSeed`: FNV-1a over the UTF-8 text, kept non-negative; digits too large for a number are hashed too); the resulting number is always shown, so the seed that WILL be used is visible before starting.

**Flow.** Title screen, New Game, the settings screen, then Start (the world is generated from the screen's settings and the seed shown, and the map opens with that world: `MockData.PendingSettings` is read by `MissionPlay.Begin`, which calls `MockData.StartGenerated(settings)`) or Back (the title screen). Continue Game stays a no-op. The title no longer starts a game by itself.

## Settings screen (built 2026-12-29; look and controls chosen, owner may change)

Exactly the owner-listed settings, nothing else (no Reset to defaults, no other options), in this order, each in a stone panel:

| Setting | Control | Behaviour |
|---|---|---|
| Enemy guilds | stepper: minus, the value, plus (44 px high) | default 3; 1 to the most the map allows (5 on Tor-Caelis). Pressing plus at the limit keeps the value and says why |
| Map | a list of buttons, one per map of the catalogue, one selected; under it the path of the custom maps folder and a small **Export maps** button | default the first map; the built-in map is shown as "Tor-Caelis"; a custom city as "<name> (Custom)"; a custom file that failed validation as a greyed button "<file name> (Custom)" with a wrapped hint under it holding the file name and the first problem (not selectable). Selecting a map with fewer districts lowers the enemy count if needed. Export maps writes `exports/<id>.json` in the custom maps folder and shows the full path in the message line |
| Starting gold | number entry (number keyboard) | default 160; 0 to 10,000; commas are accepted; the status bar shows it with a thousands separator ("GOLD 5,000") |
| Starting recruits | stepper | default 2; 1 to 8; the hint says it applies to every guild |
| Seed | text box (placeholder "Type a seed, or leave blank"), the line "Seed that will be used: <number>", a Reroll button | a random seed is drawn and shown when the screen opens; typing updates the number at once (digits are that number, other text is hashed, `SeedText.ToSeed`); blank uses the random seed shown; Reroll draws a new random seed, clears the typed text and shows the new number |

**Validation.** An out-of-range value is clamped to the nearest legal one and a message in the stone warning style (`StatusWarnLabel`, under the Seed panel) says why, for example "Starting gold: at most 10,000.", "Enemy guilds: at most 5 fit this map.", "Starting recruits: at least 1.". Gold text that is not a number is refused with "Starting gold: numbers only, from 0 to 10,000." and the box returns to the value in use; a negative number becomes 0. The gold box is rewritten to the value in use when it loses focus, on submit and on Start; while typing it is only rewritten when the typed number is over the limit. The portrait check lowers the recruits with a message when guilds x recruits would exceed the portraits (unreachable with the MOCK ranges: 6 x 8 + 3 = 51 of 54). The message clears when the next change is in range.

**Layout.** Portrait; tested at 360 and 390 px wide. The content (heading plaque, the five panels, the message) scrolls vertically; Back and Start sit in a bar pinned below the scroll area (each 56 px high, Back left, Start right), above the safe area. Every button and field is at least 44 px high. When the on-screen keyboard is up (Android and iOS) the whole screen shrinks above it (bottom margin = keyboard height, from `DisplayServer.VirtualKeyboardGetHeight`), so Start stays visible, and focusing the gold or seed field scrolls it into view. The keyboard handling is not tested on a device (headless has no keyboard).

**The seed on screen.** The seed that will be used is shown on the settings screen only; the map has no seed line. The DEBUG panel on the map still shows the seed of the running game.

## UI

Built 2026-12-29 (looks are chosen, owner may change):

- **Map.** Starts at zoom 1 centred on the player's starting territory, so the player sees where they are; the rest of the city is mostly unknown. Per district: your territory in your colour (saturation by control, border, star on the headquarters district); an Unknown district dark and hatched with "no information"; a district with a known rival owner in that guild's colour, hatched with "last known: <date>" (date format "20 January 1312") only when the snapshot is older than today; a known neutral district plain. A rival's colour is never drawn for a district without intel (the render model has `Unknown` there; `MapView.DisplayOwnerOf`).
- **Action pane.** An Unknown district shows the name and type, "Unknown: need intel" for the control line, the note "Unknown: you need intel here to see who controls it", no control bar, no owner and no rival name; the intel pips still show and Gather Intel stays open. Known districts as before. The headquarters district shows "★ Headquarters".
- **Holdings.** One row: "Headquarters" with its district. No storehouses, no drill-down.
- **Guild and Hires.** The two starting characters (by default); three fresh candidates.
- **DEBUG panel** (debug builds only, marked `DEBUG-ONLY` in `MapScreen.cs`, to be removed): a collapsed "DEBUG" toggle under the action pane; opened it shows the seed of the running game, a field and a "New game" button (typed seed), a "Seed 1" button (fixed seed) and "Set intel to 1 in the selected district".

## Data

Core (no Godot, xUnit tested): `WorldState` (districts from the city data, guilds with characters, territories and holdings, control per guild per district, the player's intel per district, snapshots), `NewGameSettings` and `NewGameContent`, `new NewGameGenerator(settings, content).Generate()`, `MapCatalogue`, `SeedText`, `WorldState.LowerIntel`, `WorldState.VisibleDistrictInfo(world, district)` returning `Known(owner, control, ageDays)` or `Unknown`, `MissionAvailability`, and the Gather Intel hook in `MissionRunner`. See [data-model.md](../design/data-model.md) "World state".

## Edge Cases

- Fewer districts than guilds is refused by the generator (with the settings: more enemies than the map has districts for).
- Invalid settings (unknown map, value out of range, too many characters for the portraits) are refused with a reason; `Clamped` repairs them instead.
- `LowerIntel` never goes below 0; lowering intel below the revealing level makes a district you do not own Unknown again (the snapshot is kept but not shown); your own territory stays known.
- A starting character with no legal skill (every stat below 10) is redrawn, so each starting character has exactly one skill.
- A guild with no Gather Information among its starting characters gets it on the highest-Cha character, re-rolling that character's stats until Cha is 10 or more when needed (owner 2026-12-30, see "Owner Statements (2026-12-30)"). A pool whose stat range cannot reach 10 leaves the random skills alone.
- Control cannot go below 0 (a failed mission's control loss) or above the control scale; intel is capped at the pip count.
- A district's territory owner is whoever holds it as territory; a guild losing control below the threshold does not yet change territory (no rule exists for gaining or losing territory).

## Open Questions

Not decided by the owner; do not invent answers (also listed in [open-questions.md](../notes/open-questions.md)):

- Which intel level is needed to know a district's owner (chosen: 1)
- How intel rises other than Gather Intel (Tail Agent, Scry, Patrol, Make Contact?) and by how much
- Whether intel decays, and whether snapshots then go stale
- Whether neighbouring districts of a known district are visible
- How the computer plays the rival guilds
- How many starting skills a character has (chosen: one)
- Whether the Gather Information rule applies to rival guilds too (chosen: yes, all guilds start the same way; the owner wrote "you")
- The player's starting gold (the default 160 is owner-stated since 2027-01-01) and whether rivals have gold
- Whether rivals have holdings other than a headquarters
- The settings screen's look and controls (chosen: steppers for guilds and recruits, a number box for gold, a button list for the map, see "Settings screen"), and whether settings are remembered between games (chosen: not remembered)
- Whether the map shape (districts) is randomised or stays fixed (chosen: fixed city, random start positions)
- Whether control below the threshold ends a guild's hold on a district
- Which missions enemy guilds perform to lower the player's intel, by how much, and when the computer-played rivals act (the owner: "if they do those particular missions"; not defined, not built)
- Enemy behaviour in general (how the rivals play)
- How many maps there will be, who authors them and whether a map carries more than geometry and district names and types (chosen: a static list, one file each in `game/data/maps/`, id = file name)
- The map selection data format (chosen: the file name is the id, an optional top-level `"name"` is the display name)
- The ranges of the settings (chosen MOCK: enemies 1 to 5, gold 0 to 10,000, recruits 1 to 8), whether rivals get the same starting gold, and the reading of "a seed for a particular mission" as a seed for a particular game
- The seed text rule (chosen: digits are the number, other text is hashed)

## Tests

Unit, settings and maps (2026-12-29): `NewGameSettingsTests.cs` (defaults, ranges, reasons, clamping, the portrait check, seed text to number), `MapCatalogueTests.cs` (loading by id, every shipped map valid), `LowerIntelTests.cs`, and in `WorldTests.cs` the enemy count, recruits, gold, map and same-settings-same-world cases. Unit: `tests/AdventurersGuild.Core.Tests/WorldTests.cs` (same seed identical, different seeds differ, four guilds each with four level 1 characters, one territory and one headquarters, no two guilds on one district over 300 seeds, every starting character legal over 200 seeds, no portrait repeats, visibility rule, snapshot date semantics, Gather Intel raises intel, mission availability for every district). Integration: [integration-tests/new-game.md](../integration-tests/new-game.md) (`new_game.gd` on the legacy start, `new_game_ui.gd` on the real New Game flow through the settings screen with default settings, `new_game_settings.gd` NGS-01..NGS-14 for the screen: defaults, Back, same typed seed and settings give the same start, enemy count, recruits, gold in the status bar, "alpha" hashing, Reroll, clamping messages, layout at 360 and 390 px).
