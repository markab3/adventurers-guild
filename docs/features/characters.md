# Characters

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

- Each character gets a portrait, stats and skills.
- Stats are the typical fantasy/D&D stats.
- Skills are like Pickpocketing, Lock picking, etc. (2026-12-25; the owner's skill list of 2026-12-28 below has no Pickpocketing, see [open-questions.md](../notes/open-questions.md) item 1f.)
- Characters must be paid at the end of each month (see [monthly-cycle.md](monthly-cycle.md)).
- Screen (owner, 2026-12-26, see [main-ui.md](main-ui.md)): "a screen that just lists out all your characters". A character detail view was not requested (open question in main-ui.md).

- Portraits and names (owner, 2026-12-28), verbatim: "I've attached several sets of portraits. They should each have 9 512px by 512px portraits. Slice them up into individual portraits and add them to the game. Each character will get a random portrait and name when created."
- Provenance of the portraits (owner, 2026-12-28), verbatim: "These were generated on chatgpt and Gemini". The owner also said (verbatim): "All female portraits and all sets of 9 where someone is holding a dagger came from Gemini (this is 4 sets). The rest (all male - 2 sets) were from chatgpt". The concierge mapped this to set numbers (Gemini = sets 1, 2, 3, 5; ChatGPT = sets 4, 6; see `game/assets/portraits/SOURCE.md`); the owner did not name set numbers. See [open-questions.md](../notes/open-questions.md) item 1e.

- Level, mission counts and level-ups (owner, 2026-12-28), verbatim: "Characters have a level and a running count of missions attempted and missions successfully completed. Characters gain a level when they successfully complete missions, scaling per fibbonacci sequence. So to gain a level at level 1, successfully complete 1 mission. To gain the next level, you must successfully complete 2. Then 3, 5, 8, 13, 21, 34, 55. Repeat at 55, but realistically I don't think it will get to that point in a game."
- Level-up screen (owner, 2026-12-28), verbatim: "When a character earns a level, put a button with a green upward arrow on their profile row in the guild screen that lists characters. Clicking that button opens a screen that shows the information from the listing at the top and then lists all skills below. Skills have up to three levels. Show a circle for each level next to each skill and fill in with dark blue if the character already has that skill at that level. Click on a skill name to level it up. Have save and cancel buttons pinned to the bottom of the screen."
- Skill requirements (owner, 2026-12-28), verbatim: "Skills have a stat basis. To take the first level in a skill you must have 10 in the relevant stat. Second requires 13, third 16. You have to take level 1 before level 2 before level 3 of course."
- Skill list (owner, 2026-12-28): name and stat basis, see the skills table below.
- Stats after generation (owner, 2026-12-28), verbatim: "Status growth is a no - perhaps you could obtain an item or something to grant an extra point to be allocated but for now stats are static after the character is initially generated."
- Recruit starts (owner, 2026-12-28), verbatim: "Every recruit generally starts at level 1 with a random skill that their stats allow. Districts that provide extra recruits may provide recruits at level 2 with an additional skill or something, but we will get to that."
- Mission assignment (owner, 2026-12-28): skill levels are not cumulative across characters, and assigned characters are busy; verbatim in [missions.md](missions.md).

## Owner Statement: character wages (2026-12-30, verbatim)

> "New rule - HQ grants 80 gold/month. Characters cost 20 gold/month plus 5 / month per level past 1."

Facts (a summary of the quote): a character costs 20 gold a month, plus 5 gold a month for each level past level 1. Built in Core 2026-12-30; readings **chosen, owner may change** in [guild-finances.md](guild-finances.md) interpretation 14.

## Owner Statement: character location (2026-12-30, verbatim)

> "Characters have to be in a district. They start in your HQ district. They move to a district when sent on a mission there and stay until the next mission."

Readings (chosen, owner may change; full list in [intel-levels.md](intel-levels.md) interpretations 12 and 13): every character, the player's and the rivals', has a location (a district id); new characters, hires included, start in their guild's Headquarters district; a character moves to the mission's district when the mission STARTS (immediate, no travel time) and stays after it ends until its next mission; wounded and imprisoned characters keep their location; killed characters are removed. **Built as Core logic 2026-12-30** (`GuildMember.LocationDistrictId`, [intel-levels.md](intel-levels.md) "Built: Core logic") **and in the UI 2026-12-30** ([intel-levels.md](intel-levels.md) "Built: the UI"): the player's Guild screen shows "In <district>" per character (and "In <district> · <mission>" while on a mission), the mission dialog shows each character's district; a rival's characters are visible only at intel 5 in that district (the action pane's "Rivals here"). Headless tested, not tested on a device. Open: [open-questions.md](../notes/open-questions.md) item 1q.

## Owner Statement: names match portrait gender (2027-01-01, verbatim)

> "Make sure first names are separated out to male and female and that any generated characters match names to portrait gender."

**Built 2027-01-01 (Core logic, data files; nothing on the Hires and Guild screens changed).** Everything below that is not the quote is **chosen, owner may change**, or stated as a fact about the data.

- **Two first-name lists.** `game/data/mock_character_names.json` (MOCK) now has `maleFirstNames` and `femaleFirstNames` (40 each, no name in both lists or twice in one) instead of one `firstNames` list. Surnames and epithets stay one shared list (`surnames`). The loader stays strict: a missing or empty list is an error, and the old `firstNames` key is no longer read.
- **A gender for every portrait.** `game/data/portrait_gender.json` maps portrait id 1 to 54 to `M`, `F`, `?`, `M?` or `F?`, plus a `note`. **The owner will correct this file.** Only one part is owner-stated: ids 28-36 and 46-54 (the two ChatGPT sets) are male (owner, 2026-12-28, "all male - 2 sets", see [SOURCE.md](../../game/assets/portraits/SOURCE.md)). **Every other value is an image-model reading of the portraits, UNVERIFIED.** A trailing `?` (`M?`, `F?`) means the reading leaned that way but was unsure; the marks stay in the file so the owner can see which were unsure, and for now `M?` counts as male and `F?` as female. `?` means the reading could not tell: the portrait is **unspecified**.
- **How a character's name is chosen.** The generator ([`CharacterGenerator`](../../src/AdventurersGuild.Core/CharacterGenerator.cs)) picks the **portrait first** (the existing rule: random among the portraits no roster or hire-list character uses, repeating only once all 54 are in use), then the first name from the list that matches the portrait's gender (male portrait, male list; female portrait, female list), then the surname. The same seed and inputs give the same result. Starting characters of every guild, recruits, hire candidates (monthly and New Game) and the MOCK roster all go through it.
- **Unspecified portraits (chosen, owner may change).** For a `?` portrait the generator picks the male or the female list at random (seeded), so the character still gets a valid name. **The owner should fill in these 6 entries** (ids 6, 9, 15, 18, 23 and 42) with `M` or `F`; until then they get a name from either list.
- **Gender is not stored on the character (chosen).** A character keeps its name and portrait id and nothing else new. The gender is **derived from the portrait** (`PortraitGenderTable.Of(portraitId)`) and the generator's result carries the gender it used (`Male`, `Female` or `Unspecified`, `CharacterIdentity.Gender`). The portrait is the source of truth: a corrected data file re-genders **future** characters only; characters already generated keep their names.
- **Not decided (open, [open-questions.md](../notes/open-questions.md) item 1e):** owner confirmation of the 36 image-model readings, the 6 unspecified portraits, non-binary or non-human characters, and whether names should also depend on race.

### Portrait gender table

Counts in the file now: `M` 28, `M?` 3, `F` 12, `F?` 5, `?` 6. Used as: 31 male, 17 female, 6 unspecified. Gemini sets (ids 1-27 and 37-45, see [SOURCE.md](../../game/assets/portraits/SOURCE.md)) hold all 36 unverified readings; ids 1-27 are sets 1 to 3, ids 37-45 are set 5. The file is the data; this table is a copy of it (update both together).

| Portrait id | File | Value in the file | Used as | Provenance |
|---|---|---|---|---|
| 1 | portrait_01.png | M? | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 2 | portrait_02.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 3 | portrait_03.png | F? | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 4 | portrait_04.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 5 | portrait_05.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 6 | portrait_06.png | ? | Unspecified | Image-model reading, UNVERIFIED (owner to confirm) |
| 7 | portrait_07.png | M? | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 8 | portrait_08.png | F? | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 9 | portrait_09.png | ? | Unspecified | Image-model reading, UNVERIFIED (owner to confirm) |
| 10 | portrait_10.png | F? | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 11 | portrait_11.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 12 | portrait_12.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 13 | portrait_13.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 14 | portrait_14.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 15 | portrait_15.png | ? | Unspecified | Image-model reading, UNVERIFIED (owner to confirm) |
| 16 | portrait_16.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 17 | portrait_17.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 18 | portrait_18.png | ? | Unspecified | Image-model reading, UNVERIFIED (owner to confirm) |
| 19 | portrait_19.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 20 | portrait_20.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 21 | portrait_21.png | M? | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 22 | portrait_22.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 23 | portrait_23.png | ? | Unspecified | Image-model reading, UNVERIFIED (owner to confirm) |
| 24 | portrait_24.png | F? | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 25 | portrait_25.png | F? | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 26 | portrait_26.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 27 | portrait_27.png | F | Female | Image-model reading, UNVERIFIED (owner to confirm) |
| 28 | portrait_28.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 29 | portrait_29.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 30 | portrait_30.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 31 | portrait_31.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 32 | portrait_32.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 33 | portrait_33.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 34 | portrait_34.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 35 | portrait_35.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 36 | portrait_36.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 37 | portrait_37.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 38 | portrait_38.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 39 | portrait_39.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 40 | portrait_40.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 41 | portrait_41.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 42 | portrait_42.png | ? | Unspecified | Image-model reading, UNVERIFIED (owner to confirm) |
| 43 | portrait_43.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 44 | portrait_44.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 45 | portrait_45.png | M | Male | Image-model reading, UNVERIFIED (owner to confirm) |
| 46 | portrait_46.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 47 | portrait_47.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 48 | portrait_48.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 49 | portrait_49.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 50 | portrait_50.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 51 | portrait_51.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 52 | portrait_52.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 53 | portrait_53.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |
| 54 | portrait_54.png | M | Male | Owner statement 2026-12-28 (ChatGPT sets, "all male - 2 sets") |

## Requirements Satisfied

REQ-008, REQ-009, REQ-010, REQ-011 (see [character-progression.md](character-progression.md)) REQ-051, REQ-052 (location, [intel-levels.md](intel-levels.md)), REQ-054 (wage by level)

## Behaviour

Implemented with MOCK data (2026-12-28); everything marked chosen may be changed by the owner.

- **Portraits.** The owner's six sheets of 3x3 portraits were sliced into 54 square PNGs, `game/assets/portraits/portrait_01.png` to `portrait_54.png` (mapping in `SOURCE.md` there). The owner expected 512 px portraits; the sheets were 1024 or 1254 px wide, so the portraits are 322 to 400 px. They are kept at native size, not upscaled, and the engine scales them when drawn (linear filtering with mipmaps).
- **Display (chosen).** Wherever a character is shown (Guild rows, hire cards, mission dialog rows) the portrait fills a square 56 px frame with a thin gold border. The frame is square because the art is square (the mockups used 6:7); nothing is cropped. The greyed-out look of ineligible rows in the mission dialog is unchanged.
- **Creation.** A new character gets a random name and a random portrait. The generator is plain logic in `src/AdventurersGuild.Core` (`CharacterGenerator`): given a seeded `Random` it returns a portrait id, a name matching that portrait's gender and the gender used; the same seed and inputs give the same result (2027-01-01: see "Owner Statement: names match portrait gender" above).
- **Names (MOCK).** A name is a first name plus a surname or epithet ("Pip" + "the Quiet"), drawn from three MOCK lists in `game/data/mock_character_names.json` (male first names, female first names, shared surnames and epithets). The owner has not supplied names; replace the file freely.
- **Portrait choice (chosen).** Random from the 54, with no repeats among the characters currently in the roster or the hire list while unused portraits remain. Once all 54 are in use, repeats are allowed. Names are also kept different where possible.
- **Where it is used.** The starting MOCK roster and the monthly hire candidates. Hiring keeps the candidate's name and portrait. The starting roster's names changed from the mockup names to random ones; roles, stats and skills are unchanged.
- **Identity is data (chosen).** A character carries `Name` and `PortraitId` (1 to 54), so a later save can store them. Nothing is saved yet.

### Wage (2026-12-30; REQ-054; BUILT in Core)

A character's monthly wage is **20 + 5 x (level - 1)**: 20 at level 1, 25 at level 2, 35 at level 4, 40 at level 5, 75 at level 12, no cap (level has no maximum, [character-progression.md](character-progression.md)). It is computed from the character's current level whenever it is read and is never stored, so a level-up raises it from the next month end. The numbers are data (`Data/wages.json`: `baseWage` 20, `perLevel` 5; Core `WagePolicy`). It replaces the MOCK wages of the mock characters, generated recruits (all level 1, so 20) and hire candidates (they show 20; a district recruit that later starts at level 2 will cost 25). It applies to every guild's characters, the rivals' too (chosen). Hire fees stay MOCK. Month-end payment and the drop rule: [guild-finances.md](guild-finances.md).

### Levels and mission counts

Stated by the owner (see above): a character has a level and running counts of missions attempted and missions successfully completed; a level is gained by successfully completing missions, in the Fibonacci-style sequence 1, 2, 3, 5, 8, 13, 21, 34, 55, repeating at 55.

Chosen, owner may change (interpretations, not owner statements):

- The sequence numbers are the successful missions needed for **each next level, counted since the previous level-up**, not cumulative totals. After 55 the requirement stays 55 ("repeat at 55").
- Characters start at level 1 (implied by the owner's example "at level 1, successfully complete 1 mission").
- No maximum level (the owner did not state one).
- The two counts have no source yet: mission resolution is undecided by the owner, so nothing records an attempt or a success. A DEBUG control exists for testing only (see [character-progression.md](character-progression.md)).

| Level change | Successful missions needed (since the previous level-up) | Running total of successes at that level-up |
|---|---|---|
| 1 to 2 | 1 | 1 |
| 2 to 3 | 2 | 3 |
| 3 to 4 | 3 | 6 |
| 4 to 5 | 5 | 11 |
| 5 to 6 | 8 | 19 |
| 6 to 7 | 13 | 32 |
| 7 to 8 | 21 | 53 |
| 8 to 9 | 34 | 87 |
| 9 to 10 | 55 | 142 |
| each level after 10 | 55 | +55 each |

The running total column is arithmetic from the chosen reading above. Flow and screen: [character-progression.md](character-progression.md).

### Skills

Owner statements above. Each skill has up to three levels and a stat basis. To take level 1 the character needs 10 in the stat, level 2 needs 13, level 3 needs 16, and levels are taken in order (1, then 2, then 3).

| Skill | Stat basis | Level 1 needs | Level 2 needs | Level 3 needs |
|---|---|---|---|---|
| Alchemy | Int | Int 10 | Int 13 | Int 16 |
| Acrobatics | Dex | Dex 10 | Dex 13 | Dex 16 |
| Arcane Spellcasting | Int | Int 10 | Int 13 | Int 16 |
| Combat: Ranged Weapons | Dex | Dex 10 | Dex 13 | Dex 16 |
| Combat: Melee Weapons | Str | Str 10 | Str 13 | Str 16 |
| Deception | Cha | Cha 10 | Cha 13 | Cha 16 |
| Disguise | Cha | Cha 10 | Cha 13 | Cha 16 |
| Divine Spellcasting | Wis | Wis 10 | Wis 13 | Wis 16 |
| Gather Information | Cha | Cha 10 | Cha 13 | Cha 16 |
| History | Int | Int 10 | Int 13 | Int 16 |
| Intimidation | Str | Str 10 | Str 13 | Str 16 |
| Lockpicking | Dex | Dex 10 | Dex 13 | Dex 16 |
| Magic Items | Int | Int 10 | Int 13 | Int 16 |
| Medicine | Wis | Wis 10 | Wis 13 | Wis 16 |
| Nature | Wis | Wis 10 | Wis 13 | Wis 16 |
| Persuasion | Cha | Cha 10 | Cha 13 | Cha 16 |
| Poisons | Int | Int 10 | Int 13 | Int 16 |
| Politics | Cha | Cha 10 | Cha 13 | Cha 16 |
| Religion | Wis | Wis 10 | Wis 13 | Wis 16 |
| Stealth | Dex | Dex 10 | Dex 13 | Dex 16 |
| Streetwise | Cha | Cha 10 | Cha 13 | Cha 16 |
| Thievery | Dex | Dex 10 | Dex 13 | Dex 16 |
| Tracking | Wis | Wis 10 | Wis 13 | Wis 16 |
| Traps | Dex | Dex 10 | Dex 13 | Dex 16 |

**Starting guild (owner 2026-12-30, verbatim in [new-game.md](new-game.md)):** "At least one of the initial characters you start with should have Gather Information." So a new game's starting characters always include one with Gather Information 1, which needs Cha 10; the generator gives it to the highest-Cha character (replacing their one random skill) and re-rolls that character's stats until Cha is 10 or more when no one has it. Stats stay static afterwards. Chosen: the same rule for every guild.

Owner update (2026-12-28), recorded (full text in Owner Statements above): stats are static after the character is initially generated (no stat growth; an item that grants an extra point to allocate is only a possibility, see [character-progression.md](character-progression.md)). Every recruit generally starts at level 1 with a random skill that their stats allow. Recruits at level 2 with an additional skill from districts that provide extra recruits: TBD, "we will get to that" (owner) Built: generated recruits have level 1, counts 0 and exactly one random level 1 skill their stats allow; no stat growth exists. Level 2 district recruits are future work.

The MOCK starting roster keeps a few levelled skills and mission counts (placeholders) but every skill obeys the stat rule. Pim's MOCK Dex was raised from 9 to 10 so Pim can hold Thievery 1 and stay eligible for Pickpocket as before.

Chosen, owner may change: these 24 skills replace the earlier MOCK skills (Pickpocketing, Lock Picking, Appraisal, Haggling, Observation, Brawling). Stat abbreviations: Str = Strength, Dex = Dexterity, Int = Intelligence, Wis = Wisdom, Cha = Charisma. Starting skills and stat growth are answered by the owner update above.

## Data

Name and portrait id are character fields, see [data-model.md](../design/data-model.md). Level, mission counts, pending level-ups and skill levels (chosen) are listed there too.

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Exact stat list and value ranges
- Resolved by the owner (2026-12-28): the skill list (24 skills) and the skill level range (0 to 3). Resolved by the owner (2026-12-28): stats do not change after generation; recruits start at level 1 with one random allowed skill. Still open: level 2 district recruits with an extra skill, how many skill levels a character level gives (see [open-questions.md](../notes/open-questions.md) item 1f)
- Final art, licence and store disclosure for the AI-generated portraits (open-questions.md item 1e)
- Final name lists (the current ones are MOCK)
- Portrait genders: the owner confirming the 36 image-model readings and filling in the 6 unspecified portraits; non-binary or non-human characters; whether names need race too (open-questions.md item 1e)
