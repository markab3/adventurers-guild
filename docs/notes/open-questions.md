# Open Questions

Decisions the owner has not made. Notes are never authoritative. Record resolved decisions as ADRs.

Known so far: the game's title is Underhanded Empire (owner, 2026-12-28; formerly Adventurer's Guild, repository name unchanged), is a Godot mobile app for Android and iOS, and has the owner premise recorded in [overview.md](../spec/overview.md).

## 1. Game design beyond the owner premise

The owner premise (thieves guild management sim) is in `overview.md`. Not decided:

- How control level rises and falls
- The control threshold value
- City watch (see item 1b for rival guilds)
- Mission resolution and risk (see item 1a)
- Stat values (the skill level range 0 to 3 and the stat thresholds for skills are decided, see item 1f)
- The full list of section types and their yields beyond market, docks and slums
- Pay amounts
- How a month passes (real time or turn based)
- Number of characters
- Whether the map is vector polygons or painted art with regions
- Session length

## 1a. Missions, intel, control and infamy

Raised by the owner statements in [missions.md](../features/missions.md), [city-map.md](../features/city-map.md) and [infamy.md](../features/infamy.md). Not decided:

- What "high" and "very high" (control or intel) mean numerically
- How intel rises and decays; whether intel is per district only
- Whether "district" and "section" are the same thing
- Whether the owner's "infiltration" (pickpocket sentence) means intel
- A mission's success chance and failure consequences (jail, injury, death, infamy): the 2026-12-30 owner statement answers part of this; what remains open is in item 1n
- Whether Assassinate Official raises control (the owner's own question mark: "Increase control?")
- What contraband items exist and what Make Contact with Supplier unlocks
- Whether missions take time, and how many missions per month
- Per mission: single agent or team, team size, whether extra characters are allowed and their effect on success rate or yield
- What Scry needs (a magic skill?)
- How Tail Agent notifications work
- **Partly answered 2027-01-02:** infamy is lowered by bribing officials in administrative districts with control (REQ-063), and infamy makes stealthy missions harder while intel makes them easier (REQ-064, built; open points in item 1s; the rest in item 1r). Still open: what infamy does beyond stealthy missions, what the authorities do, and the rest below. Infamy: how it rises and falls (nothing changes it yet; Core has `GuildState.ChangeInfamy` for it), what it does at high values (the owner stated the start, 0: "Infamy starts at 0 for a new game.", and the cap, 10: "Infamy cap at 10."; nothing says what happens at 10 or at any value in between), how much harder missions get, what the authorities do

## 1b. Rival guilds, win and lose

Owner has stated (see [victory-and-rivals.md](../features/victory-and-rivals.md)): other guilds exist, the computer plays them, win by destroying all other guilds or controlling all districts, lose with no characters or no holdings. Not decided:

- Number and names of rival guilds
- How the computer plays them (AI behaviour); update 2026-12-30: only the Income strategy is specified, see item 1p
- What "destroy" a guild means; what counts as a holding (chosen 2026-12-30: eliminated when it has no characters or no holdings; the Headquarters, Storehouses and Safehouses count; see item 1p, "Update 2026-12-30, later")
- Grace period or warning before losing
- The no-holdings lose condition: holdings (buildings) are not modelled, so only the no-characters half is built (2026-12-29, REQ-019)
- Whether a loss shows a score or summary screen (built: only the popover, then the title)
- Whether save data is kept or wiped on a loss (there is no save yet; Continue Game is a no-op)
- Whether the dissolved popover should wait for the month-end card (chosen: yes), appear over it, or pause the game earlier; Android back button does nothing while it shows (chosen); an empty roster that exists at the start is not a loss (chosen)
- Month-end departure of unpaid characters: the chance, which characters, any warning ([monthly-cycle.md](../features/monthly-cycle.md))

## 1c. Main UI

Raised by the owner statements of 2026-12-26 in [main-ui.md](../features/main-ui.md). Not decided:

- Character detail view (the owner asked only for a list of characters)
- What happens after a mission is sent
- Control saturation scale (how control level maps to colour saturation)
- How stale information about rival-controlled zones is aged
- Fantasy city map art direction (owner remark: medieval fantasy city map look; see [../mockups/README.md](../mockups/README.md))
- Per-mission team size, which missions accept extras, and which skills each mission uses (the mission dialog shows MOCK values; only Pickpocketing for Pickpocket is owner-stated)
- Whether the mission dialog should preselect a character, and whether a team mission may be sent below its required size (chosen: Send is disabled until the required number is ticked)
- Zoom limits (minimum and maximum zoom, whether panning is clamped to the map edge). Chosen and built 2026-12-28: minimum = whole city fits, maximum = 2.5 pixels per map unit, pan clamped to the map, tap = press moving 10 pixels or less; owner may change. Gestures untested on a device
- How big the final city is (the owner said at least 20 zones for now; the MOCK map has 28)
- What the time speeds (play, pause, 2x) mean: answered and built 2026-12-28 (a game day is 1 second at 1x, 2x chosen as double; see item 1g)
- Save and continue behaviour: what Continue Game loads, what New Game does to an existing save, and what Continue does with no save (see also item 9)
- Title screen art and music
- Whether a tap on empty space (outside every district) should clear the selection (currently it keeps it)

Resolved by the owner statements: portrait orientation (map on top, action pane at the bottom), recorded in [mobile.md](../design/mobile.md) as chosen, owner may change.

Resolved by the owner (2026-12-28, [main-ui.md](../features/main-ui.md)): map navigation is pinch to zoom and tap and drag to pan (the former open question on pan and zoom is closed); the city map is much larger with at least 20 zones; time controls (play, pause, 2x) and a title screen with New Game and Continue Game are wanted.

## 1d. Title and store identity

The owner renamed the game to "Underhanded Empire" on 2026-12-28. Only the display title was changed in the docs. Not decided (store identity is hard to change later, so the owner should decide before a store release):

- Whether the Android package id (and iOS bundle id) changes
- The app name shown on the device and in the stores
- Whether the repository, solution, namespaces and folders are renamed

## 1e. Portrait art provenance and rights

The owner supplied 54 portraits in six 3x3 sheets on 2026-12-28 (see [characters.md](../features/characters.md)) and said, verbatim: "These were generated on chatgpt and Gemini". They are shipped in `game/assets/portraits/` (mapping in `SOURCE.md` there). The owner added: "All female portraits and all sets of 9 where someone is holding a dagger came from Gemini (this is 4 sets). The rest (all male - 2 sets) were from chatgpt". The concierge mapped that to set numbers (Gemini = sets 1, 2, 3, 5; ChatGPT = sets 4, 6) from the owner's counts and the file properties; the owner did not name set numbers (see `SOURCE.md`). This repository is **public**, so the art is public too. Not decided, and no licence or copyright status is asserted anywhere in the repo:

- Owner-supplied note, 2026-12-29 (verbatim in `SOURCE.md`, section "Owner-supplied note on Gemini images"): this is what the Gemini assistant said about its own images when the owner asked it. It is NOT the Gemini or Google terms of service, not legal advice, and not checked against either. Its answer says: no standard stock licence applies; raw AI output may not be copyrightable, so anyone could use the images and the owner may have no exclusive ownership; commercial use is technically possible; store platforms have their own AI-art policies to check. Nobody here has confirmed or disputed any of it, and no licence or copyright status is asserted in the repo.
- Owner-supplied note on ChatGPT images, 2026-12-29 (verbatim in `SOURCE.md`, section "Owner-supplied note on ChatGPT images"; sets 4 and 6, portrait ids 28-36 and 46-54): this is what ChatGPT said about its own images when the owner asked it. It is NOT the OpenAI Terms of Use text, not legal advice, and not checked against them. Its answer says: commercial use is permitted; under OpenAI's Terms of Use the owner owns the output to the extent permitted by applicable law; no separate licence purchase, royalties or OpenAI attribution is required; images may be modified; purely AI-generated images generally are not eligible for US copyright protection; other people can independently generate similar images, so exclusivity is not assured. Nobody here has confirmed or disputed any of it, and no licence or copyright status is asserted in the repo.
- **Sourced text now exists (2026-12-29)** in [terms-and-store-rules.md](terms-and-store-rules.md): the OpenAI Terms of Use, Usage policies, Sharing & publication policy and Services Agreement; the Google Terms of Service, Prohibited Use Policy, Gemini Apps privacy hub, SynthID help page and Gemini API terms; Google Play AI-Generated Content, deceptive behaviour, metadata, UGC, content rating, Data safety, target API level, personal-account testing, fee and App Bundle pages; Apple App Review Guidelines, fee and build requirements. It is a summary with verbatim quotes, not legal advice. Every item below stays open for the owner; the note ends with a list of questions for the owner or a lawyer. Not found in the text read: a commercial-use sentence in the OpenAI Terms of Use or the Google Terms of Service, any Apple sentence about AI-generated art assets, any Play disclosure field for shipped AI art. Not fetched: the announced 2027-01-05 Google policy update, the Play top-level policy page and "Android developer verification", the OpenAI Content Policy.
- **Owner decisions, still open, answered by nobody here:**
  - The actual Google/Gemini terms of service for the images (the note above is not them). Text now quoted in terms-and-store-rules.md; whether it covers the owner's use is open
  - The actual OpenAI Terms of Use for the ChatGPT sets 4 and 6 (portrait ids 28-36 and 46-54); the ChatGPT note above is not them. Text now quoted in terms-and-store-rules.md; whether it covers the owner's use is open
  - The Gemini and ChatGPT answers have still not been compared with the quoted terms by the owner or a lawyer (the sourced text exists, the comparison is open)
  - Store disclosure rules for AI-generated content (Google Play and Apple App Store) and what the listing must say. Sourced text is in terms-and-store-rules.md sections 2a and 2b; whether it applies to a game that only ships fixed AI art is open
  - Whether the repository stays public with these images, or the art should move out of it
- Confirm the concierge's mapping of set numbers to tools (the owner described the sets, not their numbers)
- Final portrait set: whether 54 is the intended number, and replacing the MOCK name lists (`game/data/mock_character_names.json`)
- **Portrait genders (owner statements 2027-01-01, verbatim in [characters.md](../features/characters.md) and [SOURCE.md](../../game/assets/portraits/SOURCE.md)).** Every set of 9 is entirely male or female; all ChatGPT sets are male; all Gemini sets without a dagger are female; of the two Gemini dagger sets one is male and one female. Built: ids 1-27 female, 28-54 male. **The owner is asked to confirm the match the concierge made from the images: set 3 (ids 19-27) female and set 5 (ids 37-45) male** (the image reading agreed on all nine of each); if wrong, swap them in `game/data/portrait_gender.json`. Also open: non-binary or non-human characters (the file allows only male and female), and whether names should also depend on race.
- Frame shape (chosen square because the art is square, mockups used 6:7) and portrait reuse rules (chosen: no repeats while unused portraits remain)
- The sheets were 1024 or 1254 px wide, so each portrait is 322 to 400 px, not the 512 px the owner expected; they are used at native size. Whether the owner has larger originals is not stated.

## 1f. Character levels and skills

Raised by the owner statement of 2026-12-28 ([character-progression.md](../features/character-progression.md), [characters.md](../features/characters.md)). Chosen readings are in those files, owner may change. Not decided:

- How many skill levels each character level gives (chosen: one, spent by one click on one skill)
- Resolved by the owner (2026-12-28): stats do not grow, they are static after the character is generated (so a stat can never drop below a skill requirement). Recorded in characters.md
- Starting level and skills: owner (2026-12-28): every recruit starts at level 1 with one random skill their stats allow; district recruits may later come at level 2 with an extra skill (future work, not built)
- Level cap (chosen: none; the owner said the top of the sequence is unlikely to be reached)
- Whether the sequence 1, 2, 3, 5, 8, 13, 21, 34, 55 means successes per level since the last level-up (chosen) or cumulative totals
- What counts as a mission attempt (sent, started, finished, failed, cancelled?)
- How a mission succeeds or fails (mission resolution, see item 1a). Until decided the counts have no source; a DEBUG-only control is specified for testing and is to be removed
- **Conflict: Pickpocketing versus Thievery.** The 2026-12-25 statement (and REQ-001) uses a Pickpocketing skill; the 2026-12-28 skill list has none. Chosen: Pickpocket missions use Thievery level 1 or more, and the six MOCK skills (Pickpocketing, Lock Picking, Appraisal, Haggling, Observation, Brawling) are replaced by the 24 listed ones. Owner to confirm
- Whether a staged skill click on the level-up screen can be undone before Save
- Whether the level-up screen is full screen or a modal (chosen and built: it replaces the Guild list, tab bar stays; owner may change)
- Whether a character with several pending level-ups should see the arrow with a count, and whether Save should be disabled with no changes (chosen: no count, Save always enabled)

- **Whether characters should have a class or archetype later.** The owner removed the character roles on 2027-01-01 ('They don't seem to line up with skills or stats', verbatim in [characters.md](../features/characters.md)); nothing replaces them and the skill chips say what a character can do. Whether a class or archetype that does line up with skills and stats should come back later, and what it would be, is open.
- **Experience points (2027-01-01; BUILT the same day; the readings below are chosen, owner may change).** Owner statements verbatim in [character-progression.md](../features/character-progression.md) and [mission-resolution.md](../features/mission-resolution.md). Experience is a decimal; the thresholds 1, 2, 3, 5, 8 ... count experience since the last level-up (excess carries over, several levels from one success allowed, the success and attempt counts stay whole missions).
  - **Rounding of shares: DECIDED by the owner** ("Round up instead of down so that if I send 3 characters on patrol 3 times, they all level up"). Chosen precision: hundredths (0.01), so 3 characters on a 1-point Patrol get 0.34 and the shares can exceed the value by up to 0.01 per participant. Open: whether a different precision (thousandths, whole fractions) is wanted.
  - **Do extras above the required team dilute the split: DECIDED by the owner** ("The idea was to dilute the split - otherwise it was way too easy to level people up by throwing them on missions as extra characters"): extras share the points and add none. Closed.
  - **Whether failed missions give partial experience.** Open. Chosen: none (as before, the attempt still counts).
  - **Whether rivals should level up.** Open. Chosen: yes, the same rule; a rival spends each pending level-up at month end on a random legal skill level for 20 gold from its own gold and retries when it cannot pay (the seed comes from the world seed, the rival and the month). Not tuned: rivals now also earn higher wages as they level, so the rival economy measured in [rival-ai.md](../features/rival-ai.md) may shift.
  - **The warm-body formula.** Chosen: `max(0, team size - distinct required skills)`. The owner said "each warm body extra character required adds a point" without saying how it is counted when a skill needs a specific character.
  - **Level-up fee reading.** The owner said "Add a gold charge for leveling up - 20 gold". Chosen: 20 gold per skill level taken, paid on Save. Alternatives: 20 per level earned (paid automatically), or 20 per character level-up screen use.
  - **Experience on missions that end early** (a participant leaves mid-mission): the share is computed from the characters still on the team when the mission resolves. Chosen, not owner-stated.
## 1g. Mission assignment, the game clock and outcomes

Raised by the owner statement of 2026-12-28 ([missions.md](../features/missions.md), [game-clock.md](../features/game-clock.md)). Recorded as owner-stated: requirements are (skill, minimum level) pairs, not cumulative across characters; busy characters; a timer on the game clock; a random success roll; rewards on success; random negative consequences on failure. Not stated by the owner, kept TBD or MOCK:

- How long each mission takes (in game days): the owner said on 2026-12-29 that most should be around 20 or 30 days and the mock data is a bit quick (item 1k)
- The success chance formula: answered by the owner on 2026-12-30 for skills and extra characters (item 1n); control, intel and infamy are not in it
- Reward amounts and kinds
- The list and likelihood of failure consequences; how long imprisonment or wounds last; how imprisoned characters are freed; how much control is lost
- Per-mission skill requirements (the lockpicking and intimidation heist is the owner's example only)
- Game clock speed: now owner-stated verbatim (1 second per game day at 1x, [game-clock.md](../features/game-clock.md)). Built 2026-12-28 with chosen values for the rest: 2x = two days per second, start 1 January 1312, 365-day years with the usual month lengths and no leap years, one tick clamped to 1 real second, the clock runs on every tab, auto-pauses only for the player's own result, month-end and loss cards (2027-01-01, below). Owner to confirm or change
- Game clock, still open: what happens while the app is in the background or closed (nothing catches up today); whether the clock auto-pauses on other events (dialog, level-up). Auto pause (owner 2027-01-01, "It should auto pause when your missions finish until you clear the pop up notification"): built for the player's own result, month-end and loss cards, with chosen readings to confirm: should the month-end and loss cards pause too (chosen: yes); should rival notices pause (owner: "Don't pause for rivals"; chosen: no, but a tap on a rival toast or Events entry pauses and selects its district, owner 2027-01-01 "Don't pause for rivals but when you tap a notification about a rival operation it should pause and select the district"; open: should that tap also open something else, such as the rival or the mission; should loss notices do the same when tapped (chosen: yes); should the tap's pause be restored later (chosen: no, the player resumes)); should the speed return to what it was after the last card is dismissed (chosen: yes, Play or 2x; Paused stays Paused); if the player presses a speed with a card up, the choice wins (chosen); several cards pause once and resume after the last (chosen); one game day still owed when the pause hits runs first after the resume (chosen)
- How long a month is in game days (built calendar: the usual 31/28/31/30/31/30/31/31/30/31/30/31, chosen), whether months roll over automatically and when pay, income and the hires refresh happen (month end now pays wages at calendar month boundaries, item 1h; income and the hires refresh still do not happen)
- Whether extra characters raise yield (the chance bonus is owner-stated 2026-12-30, item 1n)
- Whether control and intel gate mission availability numerically
- Level 2 district recruits with an extra skill (owner: "we will get to that"); whether an item can grant an extra stat point (owner: "perhaps")
- The owner's "One the characters" is read as "Once the characters" (typo, quoted with [sic])

## 1h. Guild gold, hiring cost and month-end pay

Raised by the owner statement of 2026-12-29 ([guild-finances.md](../features/guild-finances.md), [monthly-cycle.md](../features/monthly-cycle.md)). Recorded as owner-stated: the gold is a real value, hiring decreases it, wages are deducted at month end, random characters are dropped until everyone left can be paid. Built with chosen interpretations (owner may change). Not decided:

- **Default district reward (owner 2026-12-30: "Give districts with no control reward a default 40 gold/ month reward."; changed 2026-12-31: "Make default control reward 20 gold.").** Chosen reading: the default fills only districts that have no reward (no table amount above 0, no other reward such as the Slums' recruits or the Traveller's Hearth's intel), so only Commons earns 20 now and the MOCK table stays. **Alternative reading:** the default replaces the whole MOCK table, so every district without an owner-stated reward (everything except the Docks 30, the gates 30, Pearl 40 and the non-gold rewards) earns 20; a one-line data change. Also open: whether a Museum-type district (none in the shipped map) and custom city files should get the default (chosen: yes).
- **Traveller's Hearth grants intel (owner 2026-12-31: "Traveler's Hearth grants Intel in a random district every month.", [section-types-and-yields.md](../features/section-types-and-yields.md), REQ-058).** Chosen, owner may change: (a) **the amount** is +1 intel a month (the owner said "Intel" without a number; `grantIntel` in `Data/district_rewards.json`); (b) **the choice rule** is uniform among the districts where the holder's intel is below 5, seeded, any district including the Hearth's own and ones the holder already knows, nothing when all are 5 (alternatives: only districts the holder has no intel in; only neighbours; a fixed set); (c) **the gold stays**: the Hearth keeps its Inns 15 gold in addition (the owner may want the intel to replace it: set the Inns 15 to 0 for it); (d) **announcement**: a rival that holds the Hearth gets the intel silently and the player is never told, and nobody is told about the player's either (the owner may want rivals to notice the player's intel, or the player to learn that a rival holds the Hearth); (e) rivals' intel gain is not shown to the player and the intel does not decay; (f) the player's month-end card names the district (`Traveller's Hearth: +1 intel in <district>`).
- Starting gold (160, owner 2027-01-01) and the real wage and hire fee values (MOCK)
- Dropped-character rules: which characters (chosen: uniformly random over the whole roster), whether the player may avoid or influence it, whether dropped characters can be rehired (chosen: gone for good), what a dropped character on an active mission does (chosen: leaves the mission; it continues, or ends with no outcome and no reward when nobody remains)
- Whether the player gets a warning before month end
- What happens at zero characters: the owner stated it (REQ-019) and it is built as a popover and a return to the title; summary or score screen and save data are open (item 1b)
- Whether pay applies to imprisoned and wounded characters (chosen: yes, everyone on the roster is paid)
- Month length in game days (chosen: calendar months of the built calendar; the owner never said)
- Whether hire cost is the fee shown on the Hires screen (chosen: yes) and whether the Hire button is disabled or just refuses when gold is short (built: disabled with "Not enough gold (need N)", N = the fee; also chosen: the month-end card pauses the game until dismissed (changed 2027-01-01, auto pause; it did not before), the empty status-bar bracket shows (-0), the card queues behind mission result cards)
- Whether failed missions or other events cost gold (chosen: no)
- **Economy rules (owner 2026-12-30, verbatim in [guild-finances.md](../features/guild-finances.md): "New rule - HQ grants 80 gold/month. Characters cost 20 gold/month plus 5 / month per level past 1."):** built, and these readings are chosen, owner may change: (a) whether other holdings (Storehouse, Safehouse) produce income or cost upkeep (chosen: neither; the data file has no entry for them); (b) whether the wage formula applies to rival characters (chosen: yes, rivals pay "the same wage values" as the player); (c) whether the Headquarters income applies to the rivals (chosen: yes, they have Headquarters too); (d) rounding (none needed with whole numbers: wage and income are whole gold; open if a fractional value is ever wanted); (e) whether the Headquarters income changes if the Headquarters is relocated (nothing relocates it today; chosen: the income follows the holding, not the district); (f) whether a guild that keeps another holding but loses its Headquarters should lose anything else; (g) the real hire fee values and starting gold (MOCK).

## 1i. New Game, starting world and intel visibility

Owner statement of 2026-12-29 (verbatim in [new-game.md](../features/new-game.md)). Built with these choices, none decided by the owner:

- ~~Which intel level reveals who controls a district (chosen: 1 or more; the owner said only "a level of intel")~~ **Answered 2026-12-30: the owner's level 1 is "Who has control of a district" ([intel-levels.md](../features/intel-levels.md)).**
- How intel rises elsewhere (Tail Agent, Scry, Patrol, other missions?) and by how much (built: only a successful Gather Intel, +1, capped at the 6 pips) **Cap: Superseded 2026-12-30 (docs only): the scale is 0 to 5, see item 1q.**
- Whether intel decays (chosen: no), and so whether snapshots go stale
- Whether the neighbours of a known district are visible
- How the computer plays the rivals (today rivals do not act and never change)
- How many starting skills a character has (chosen: one random legal level 1 skill; "random skills" read as one each)
- The player's starting gold (owner-stated 160 since 2027-01-01; was a chosen MOCK 1,240); whether rivals have gold
- Whether rivals have holdings other than a headquarters (chosen: no)
- Whether the map shape is randomised or fixed (chosen: fixed city, random start districts)
- The meaning of the owner's last sentence "For every guild every other guild should start the same way" (taken: every guild starts the same way, the player's and every rival's)
- The starting control value (MOCK 60, above the MOCK threshold 50) and whether losing control below the threshold ends a hold on a district
- Whether the hire candidates at New Game should include the MOCK extra from a controlled area

### New Game settings and intel as contacts (owner statement 2026-12-29, later, verbatim in [new-game.md](../features/new-game.md))

Approved by the owner: the intel interpretations (level 1 reveals the owner, +1 from a successful Gather Intel, own territory always known, starting intel 0); intel does not need to decay. Still open:

- Which missions enemy guilds perform to lower the player's intel ("those particular missions"), by how much, and when the computer-played rivals act (built: only `WorldState.LowerIntel`, nothing calls it)
- Enemy behaviour in general: how the rivals play, whether they get gold, holdings or recruits beyond the start
- How many maps there will be, who authors them, and whether a map carries more than geometry and district names and types (chosen: a static list, one data file each in `game/data/maps/`)
- The map selection data format (chosen: file name without `.json` = map id, optional top-level `"name"` = display name; the first id in alphabetical order is the default)
- The ranges (chosen MOCK: enemy guilds 1 to 5, starting gold 0 to 10,000, starting recruits 1 to 8, all guilds the same), defaults (3, the only map, 160, 2 (owner 2027-01-01; were 1,240 and 4), random seed), and whether rivals get the starting gold too
- The reading of "a seed for a particular mission" as "a seed for a particular game", and the seed text rule (chosen: digits are the number, other text is hashed with FNV-1a to a non-negative number)
- The settings screen's layout and controls, and whether the settings are remembered ([main-ui.md](../features/main-ui.md))

## 1j. Slums and docks districts, and the district proposal

Owner statement of 2026-12-29 (verbatim in [section-types-and-yields.md](../features/section-types-and-yields.md), REQ-024 to REQ-026). The concierge's list of districts, the slums name and the suggested rewards and missions are in [district-proposals.md](district-proposals.md): a PROPOSAL, not decided, not built. Open:

- **Contraband versus gold.** The 2026-12-25 statement says the docks grant "contraband items" at month end; the 2026-12-29 statement says holding the docks gives "30 gold a month". Which is the docks yield (or both)? REQ-025 records only the 30 gold.
- **Smuggle team size.** The mock Smuggle Contraband mission needs a team of 2 to 3; the owner says the district is manned by "an agent or two" (1 to 2).
- **Mission names.** The owner wrote "Contact Supplier" and "Smuggle"; the existing missions are "Make Contact with Supplier" and "Smuggle Contraband" ([missions.md](../features/missions.md)). Are they the same missions, and which names stand? Is "Purchase Contraband" still a mission?
- **Supplier contact.** How a supplier contact is stored (per district, per supplier, per guild, per item type) and which item types it covers ("certain types of items") are not stated.
- Slums: what "additional recruits" are (extra hire candidates or characters added), whether they come at month end, and the control threshold. "You don't have to do a different reward" is recorded as said; its meaning is unclear.
- Docks: the control threshold for "hold", and whether Smuggle's item is chosen or random.
- Whether any district, name, reward or mission in [district-proposals.md](district-proposals.md) is accepted (the proposal also contains a suggested name for the slums).

## 1k. The map sketch: districts, river, water, walls, gates, mission length

Owner statements of 2026-12-29 (verbatim in [city-map.md](../features/city-map.md) and [section-types-and-yields.md](../features/section-types-and-yields.md)); sketch: [city-map-sketch.jpg](../mockups/city-map-sketch.jpg); the district list is now the owner-confirmed 35 in [districts.md](../features/districts.md) (the provisional list, [map-districts-provisional.md](map-districts-provisional.md), is SUPERSEDED; see item 1l). Nothing is built. Open:

- **Mission duration.** The owner said (verbatim): "Mission times are fine in days, though the current mock data is a bit quick. Most missions should be around 20 or 30 days." Recorded as stated. Update (2026-12-29, later card): the MOCK durations in `mock_missions.json` were lengthened to 10 to 30 game days (most 20 or 30; table in [missions.md](../features/missions.md)), and the MOCK wounded and imprisoned times to 30 and 50 game days. **Durations are MOCK; monthly pay now arrives after roughly one mission per character** (months are 28 to 31 game days). The real values, the month length and the relation between missions and pay are not decided. Whether "around 20 or 30 days" means every mission, which missions are longer or shorter, and how it fits the clock (1 game day per real second at 1x, so 20 to 30 days is 20 to 30 real seconds) is not decided. See item 1g.
- **River and water in the map renderer.** The owner likes water and a river coming in from the north bordering the Bridge, South Shore, Warehouse and Washer districts, with no gameplay effect. How the river and the sea are drawn (polygon shapes in the map file, a separate layer, art), and whether water is part of `game/data/maps/` format, is not decided.
- **Walls and gates in the renderer.** The owner likes walls. How walls are drawn, and how the gate districts are drawn on them, is not decided.
- **Gate missions.** Gates are their own districts and "could have missions similar to docks - smuggling, etc." Which missions, rewards and yields, and which gates (the sketch shows N Gate, S Gate, and a Main Gate whose identity with the east gate is unconfirmed): not decided.
- **The pending district questions** in [map-districts-provisional.md](map-districts-provisional.md) (now SUPERSEDED) were answered by the owner's statements of 2026-12-29 (Barracks is Ironhold; Docks and Artisans District are two; Oerwall; Warehouse and Big Hill are two; Moonstone and Bridge are two; the Main Gate is the only east gate; Slums). The two that remain, the 37-district proposal and gate missions, are in item 1l.

## 1l. The 35 districts: descriptions, mission lists, rewards, map rendering

Owner statements of 2026-12-29, batches 1 to 4 (verbatim in [districts.md](../features/districts.md)); the owner confirmed the list is complete ("I think that's it"). Layout and adjacency: [city-map.md](../features/city-map.md) "Owner-stated layout". Nothing is built; `game/data/maps/old_city.json` still has the 28 MOCK districts. Open:

- **Districts with no owner description (4 of 35 left, 2026-12-31):** North Gate, Main Gate, South Gate (only the gate statement: "North Gate and South Gate are both just neighborhoods with city gates in them", "There is no East Gate just Main Gate on the eastern side"), and Potters' Rise (only the placement remark). Each shows "No owner description yet" in [districts.md](../features/districts.md); no flavor text was written for them. Docks, Artisans District and Smiths were removed from this list on 2026-12-31: the owner described them, as flavor text (verbatim in districts.md).
- **Layout vs flavor text (2026-12-31):** the new Artisans District and Smiths texts state layout (close to both the docks and the market; near the military and administrative institutions). Checked against the current map, both hold; the distances, and the one weak spot (Smiths does not border Ironhold, 125 units away; it is 34 units from the Citadel), are in [city-map.md](../features/city-map.md) "Layout vs flavor text". Open for the owner: is that "near" enough, or should Smiths move closer to Ironhold? No district was moved.
- **Flavor text.** Owner: "Each district should get this flavor text shown when you select it." The flavor text is defined (chosen, owner may change) as the owner's in-world description with designer asides removed: one change, Ironhold ("I felt barracks district was too bland so it was renamed." removed). Oerwall's first sentence ("is intended as a name for a part of the city ...") reads as a designer remark, but removing the words leaves an unnatural sentence, so it is kept as written and flagged: does the owner want it changed? Built as chosen (owner may change): the action pane shows it under the name and type tag, italic, nothing extra for a district without text, and also for an Unknown district (it is lore, not hidden information); the owner has not said ([main-ui.md](../features/main-ui.md)). Typos noticed and not fixed are listed in districts.md (Moonstone "to place", The Heights "it's", Traveler's versus Traveller's Hearth, Potter's versus Potters' Rise, and others).
- **District types for mission lists.** Which of the 17 missions run in which district, now that 35 districts replace the mock 28 (the mock map's types and mission lists belong to the 28 MOCK districts, [missions.md](../features/missions.md)). The owner gave no types for the 35. Only these are owner-stated: Pickpocket and Shakedown "in the market" (2026-12-25; Market or Off Market or both is not stated), the docks missions Contact Supplier and Smuggle, "no special missions" in the Slums, and that gates may have missions "similar to docks".
- **How the 37-district proposal maps onto the new list** ([district-proposals.md](district-proposals.md)): which proposed districts stay, are renamed, merged or dropped. Only Docks, Slums (the proposal's The Rookery; the owner kept Slums), Market (Market Square), Temple (Temple District), Smiths (Smithy Close), Potters' Rise, Barracks (now Ironhold) and Old Wall Gate (gates) have an obvious counterpart; most proposed districts (Fish Market, Moneylenders' Court, The Pits, Tavern Row, Theatre Quarter, Graveyard, Undercity and others) have none in the 35. The 35 are the owner's list; the proposal stays a note and nothing in it is adopted.
- **Owner-stated rewards so far** (unchanged, see [section-types-and-yields.md](../features/section-types-and-yields.md), REQ-024 to REQ-026): Slums, controlling it, 2 additional recruits per month; Docks, holding it, 30 gold per month; Docks missions Contact Supplier (a supplier contact), then Smuggle (an item from a contact). The owner stated no reward for any other of the 35 districts. Conflicts are in item 1j.
- **River, water and walls.** Owner: the river "doesn't really effect gameplay, but makes the map more immersive"; likes water and walls. Recorded: the river (borders Bridge, South Shore, Warehouse, Washer District), the sea and bay and the walls have no gameplay effect. Drawn (2026-12-29, chosen, owner may change; [city-map.md](../features/city-map.md) "How the map is drawn"): procedural sea, shoreline, wavy river with bridge, cliffs, walls with towers and gates, lighthouse, in the map file's decoration data; none of it takes a tap. Whether to use painted art later stays open.
- **Gate missions** (smuggling etc.): chosen 2026-12-30: gates list the same Make Contact with Supplier, Purchase Contraband and Smuggle Contraband as the docks, plus Pickpocket (owner: "missions similar to docks"). Rewards and yields: TBD.
- **Mission lists per district (2026-12-30).** Owner: "Don't show all missions for all districts - only the ones allowed for the district." Built: the table in [missions.md](../features/missions.md); the owner-stated rows are marked there, every other row is chosen. Open: whether a mission allowed in a district but not yet unlocked is listed greyed (chosen) or hidden; which types the chosen rows should really use; the new type `BlackMarket` (Off Market).
- **NEXT CARD: the Docks mission chain.** The owner's Docks chain (Make Contact with Supplier first, then Smuggle Contraband, the item coming from a contact, 1 to 2 agents; REQ-026) is not built; Smuggle Contraband is listed in Docks and gates but always locked ("Needs a supplier contact").
- **The map's south-east wall and land margin.** Owner statement 2026-12-30, recorded verbatim: "There is not water to the southeast on the map. Slums, Stretch, and Commons have wall bordering them on that side and there is land on the other side. Also the wall should not extend to the edge of the map. Include some land between the edge and the wall". **Built 2026-12-30** (card "Fix the map: land to the south-east, full wall, land margin"; see [city-map.md](../features/city-map.md)): no sea in the south-east, one continuous wall along the south-east border of The Stretch, Commons and the Slums, a 90 unit land margin (chosen, at least 80; owner may change), land outside the wall is open ground and not selectable.
- **Sketch placements to confirm** (doubtful, listed in [city-map.md](../features/city-map.md)): Off Market is drawn south-east of Market (text: south); Oerwall is drawn as an interior district (text: just over the old walls); Potters' Rise is not on the sketch; the scribble over Mist View.
- **Name spellings:** Traveller's or Traveler's Hearth; Potters' or Potter's Rise; Artisans District (the sketch says "Artisan"); Smiths (the owner wrote "a Smith district" and "smithy district").
- **The map's name.** RESOLVED 2026-12-29: "City name shall be Tor-Caelis" (map id `tor_caelis`).

## 1m. City files: export, import and custom cities

Owner statement 2026-12-29 (verbatim in [city-map.md](../features/city-map.md)): "The information for the city should be able to be exported and imported. I want to have a file with all the districts in it so I can edit or create new ones and add them to the game easily." Built (see [city-files.md](../city-files.md)); still open:

- **Polygon-free authoring.** Whether the author may give only a centre point per district and the game builds the cells (the generator `docs/mockups/gen_city_map.py` already does this in Python). Not built.
- **An in-game map editor.** Not built; editing is by hand in a text editor, with `validate` and `city_preview.py`.
- **Sharing cities between players.** Not built.
- **Format migration** when `formatVersion` changes. Today only 1 is accepted; no migration exists.
- **Where the export button lives.** It is on the New Game settings screen because that is the only place that exists (chosen, owner may change).
- **The custom folder on Android.** The Godot 4.3 documentation does not give the Android path of `user://` (it says only that it is a sandboxed directory in internal or external storage), so the exact path and how to get files in and out are UNVERIFIED and untested on a device. Whether a more reachable folder (shared storage, a file picker) is wanted is the owner's call.
- **Rewards per city.** The Slums and Docks rewards are keyed by district id in `Data/district_rewards.json`, not stored in the city file; whether a city file should carry its own reward entries is open.
- **Minimum district count (chosen 8), minimum area (100 square map units) and the district type list** are chosen limits, owner may change.

## 1n. Mission resolution, failure outcomes, infamy on failure, Establish missions and holdings

**Control to establish (owner 2026-12-30: "You must have control over a district to be able to establish Storehouse or Safehouse").** Chosen: "control" = the guild holds the district (threshold and highest); the mission is locked "Need control of this district"; this replaces the earlier chosen "allowed whoever controls it". **Open:** whether losing control of a district should remove or disable an existing Storehouse or Safehouse there (chosen: it stays, and still counts as a holding); whether a mission already running should be cancelled when control is lost before it finishes (chosen: it finishes and adds the holding); alternative readings of "control": any control above 0, or the threshold without needing to be the highest.

Owner statements of 2026-12-30 (verbatim in [missions.md](../features/missions.md) and [mission-resolution.md](../features/mission-resolution.md)): the 50% and 80% bases, +20% per required-skill level above the minimum, +20% per optional skill, up to 3 extras at +10%, +5%, +5%, six failure outcomes by per-mission bands, a Safehouse adding 20% to the failure score, infamy +1 on every failure other than Clean Getaway, Scry only in the Academy and Temple, Establish Storehouse and Establish Safehouse (50 gold). All is spec ahead of code. Every interpretation is marked "chosen, owner may change" in those files. Still open:

- **The cap on the chance.** The owner gave none; the result is clamped to 0 to 100 (chosen). The old MOCK cap 0.95 is replaced.
- **Control, intel and infamy and the chance.** The earlier owner statements (2026-12-25: higher control and intel improve the chance, infamy makes missions harder) are NOT in the 2026-12-30 formula; none is implemented in it and no term was added. Does the formula stay as it is, or do those terms still apply, and how much?
- **What infamy does.** The owner now says failures other than Clean Getaway add 1 (reading chosen: once per failed mission, successes add 0, capped at 10, owner: "Infamy cap at 10."). Not stated: what infamy does at high values or at the cap of 10, what lowers it, how much harder missions get, what the authorities do ([infamy.md](../features/infamy.md)).
- **What Close Call and Fight Broke Out do exactly.** Chosen: Close Call has no lasting effect (a result message only); Fight Broke Out makes the district lose control (the existing MOCK amount).
- **Who is hit among several participants** for Captured, Wounded and Killed. Chosen: one random participant.
- **The real band numbers per mission.** The table in [mission-resolution.md](../features/mission-resolution.md) is MOCK; the owner gave none. Also the score roll (a whole number 0 to 100) and "first band whose upper bound is at or above the score" are chosen.
- **Whether extras raise yield.** The owner (2026-12-25) said extra characters improve success rate "or yield"; 2026-12-30 gives only the chance. Chosen: they raise the chance only.
- **Whether the Establish cost is charged at Start or on success.** Chosen: at Start, not refunded on failure.
- **Whether rival-controlled districts allow Establish.** Chosen: allowed in any district whoever controls it.
- **Whether one Safehouse per district is the limit** (and one Storehouse). Chosen: one of each per district. Also: what happens when an Establish mission of the same kind is already running in a district (not decided).
- **Whether a Safehouse has effects besides the failure bonus.** Chosen: none.
- **What a Storehouse holds.** ANSWERED in design 2027-01-02 (card 5 of 7): items, capacity 40 units (MOCK); see item 1r. The drill-down no longer says "No inventory system yet".
- **Killed-character handling.** Chosen: the character is removed from the roster permanently. Open: a memorial, a replacement, any effect on the other participants, and what is lost.
- **The earlier "Make Contact then Smuggle" docks chain** (item 1l, 2026-12-29) is still not built; Smuggle Contraband stays locked ("Needs a supplier contact").
- **Scry and custom cities.** Scry and the Establish missions are listed by district id of the built-in Tor-Caelis; a custom city file with other ids would not list Scry. Whether the lists should be by id, by type or in the city file is open.
- **MOCK optional skills** per mission and the MOCK Establish requirements (Persuasion 1, Streetwise 1, 20 days) are chosen by workers; the owner gave none.

## 1o. The constabulary

Owner statement (2026-12-30, verbatim in [constabulary.md](../features/constabulary.md)): "Constabulary works like a rival guild but without territory. It will take actions like stepping up patrols in districts or rooting out your holdings." Docs only, nothing built. Not decided:

- How many constabulary members or agents there are
- Whether it has characters, gold, a headquarters or holdings (it has no territory)
- How infamy drives its actions (thresholds, frequency); the link is implied by "directs authorities to you more often", owner to confirm
- What "stepping up patrols" does numerically: control, success chances, intel
- How a holding is rooted out (Safehouse, Storehouse) and whether the player is warned
- Whether the constabulary can capture characters
- How it appears on the map (marker, detection by intel)
- Whether it counts in the win condition "destroy all other guilds" (the owner said destroy all other guilds: is the constabulary one of them?) and whether it can be destroyed
- Whether it plays by the same mission resolution rules ([mission-resolution.md](../features/mission-resolution.md))
- Whether it is one body for the whole city or one per district
- How Bribe Guards ("getting local constabulary on your side") and Patrol relate to it

## 1p. Rival goals and the computer player

Owner statement (2026-12-30, verbatim in [rival-ai.md](../features/rival-ai.md)): rivals get a random goal (Territory, Domination, Income, Influence), not revealed to the player; they keep all characters busy, prioritizing missions that further their goal; only Income is implemented for now. Docs only, nothing built. All interpretations in [rival-ai.md](../features/rival-ai.md) are chosen. Not decided:

- The Territory, Domination and Influence strategies (until then they use the Income strategy as a placeholder)
- How Domination eliminates guilds (chosen 2026-12-30, later: Root Out Enemy Holding and Call in Hit, a guild is eliminated with no characters or no holdings; see below)
- Influence needs the deferred city government mechanic ("Put government control off for now")
- Rival wages and hiring (superseded 2026-12-30, docs only: wages are owner-stated, hiring is chosen; see below)
- Rival infamy (superseded 2026-12-30, docs only: owner said rivals get infamy)
- Rival intel (superseded 2026-12-30, docs only: owner said rivals should not know the whole map)
- ~~Notifications to the player about rival actions (chosen: none; Tail Agent and Patrol detection not built)~~ **Superseded 2026-12-30 (docs only): the owner defined notices by intel level 2 to 5 and a message on every rival failure, see item 1q and [intel-levels.md](../features/intel-levels.md).**
- How many missions a rival can run at once (chosen: as many as it has available characters)
- Whether rivals can run Establish missions (chosen: not in this version)
- Rival elimination effects (chosen: zero characters means it stops acting, its control stays)
- The win condition (destroy all other guilds, control all districts) is not built
- Whether the player should earn the MOCK district incomes (chosen: yes), and the real income amounts (all MOCK except Docks 30)
- Whether the zero-sum control contest and the amounts of the four control missions are right (MOCK)
- Readings chosen while building the control contest (2026-12-30): a tie for the highest control holds nobody; equal controls are taken from in guild order; control the others lack comes from unclaimed control; an eliminated rival still collects income; Museum (no district in the shipped map) has income 0; `OwnerOf` and the map owner display still follow the start territory, not `HolderOf`

Update 2026-12-30, later (card "Record Domination default, rival wages, infamy, knowledge and the win condition"; DOCS ONLY, nothing built). Owner statements (verbatim in [rival-ai.md](../features/rival-ai.md) and [victory-and-rivals.md](../features/victory-and-rivals.md)): "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out". Everything below is chosen, owner may change:

- **Victory text.** The owner gave no text; chosen "Every rival guild has fallen. Tor-Caelis is yours." with one OK button back to the title. Also the no-holdings loss text (chosen "You no longer have any holdings and your guild is dissolved.") and whether both losses share one popover.
- **Ties.** Chosen: if the last two guilds fall in the same instant the player loses (the player's elimination is processed first).
- **Constabulary.** Chosen: it is not a guild and does not count for standing or the win (still open, item 1o).
- **An eliminated guild's territory.** Chosen: its control is zeroed and its districts become neutral; its characters are disbanded and its holdings removed. (Replaces the earlier chosen "zero characters: it stops acting, its control stays".)
- **The other strategies.** Territory and Influence still use the Income strategy as a placeholder; the Domination strategy is chosen (rival-ai.md interpretation 34); whether `rivalGoalAssignment` `Random` should return later.
- **Rival hiring.** Chosen (owner did not mention it): rivals hire at month end from a candidate list like the player's, behind the data flag `rivalsHire`; the owner may change or switch it off.
- ~~**Call in Hit and Root Out Enemy Holding targeting.** Chosen: Call in Hit targets one other guild with a presence in the district (control or a holding) and kills one random character; Root Out Enemy Holding targets one holding in the district; both need the acting guild's intel 1 or more there; what the player picks and how is not designed.~~ **Superseded 2026-12-30 (docs only): both need intel 5; Call in Hit targets one enemy character located in the district, see item 1q.**
- ~~**Whether holdings are visible to enemies.** Chosen: a guild knows the holdings in a district only while its own intel there is 1 or more.~~ **Superseded 2026-12-30 (docs only): holdings (and characters) are visible only at intel 5, see item 1q.**
- **How the player is told that a rival fell.** Not decided; chosen for now: not told (no notification, in line with rival actions never being reported).
- **Balance.** Aggressive Domination rivals against four-character guilds, MOCK success chances and wages may eliminate the player or each other very quickly or never; every number is MOCK and the owner's to tune.

Built 2026-12-30 (card "Computer player"), chosen, owner may change (details in [rival-ai.md](../features/rival-ai.md)):

- Rivals avoid districts where another rival already runs a control mission (they see each other's missions). Without it all rivals chase Pearl and, control being zero-sum, none reaches the threshold.
- Rival growth is slow with the MOCK control gains (about one extra district per rival per year); the gains and the district incomes are MOCK and the owner's to set.
- Rivals never start Establish missions, use no locked mission, and fill spare characters by gold reward; a spare character who can start nothing joins a mission as an extra.
- (Done by card "Rival debug view": the map and snapshot now follow `HolderOf`.)
- Running rival missions live in the runners, not in the world: a save file will have to store them.

Built 2026-12-30 (card "Rival debug view, month-end income card and simulation check"), chosen, owner may change (details in [rival-ai.md](../features/rival-ai.md)):

- A district the player loses shows Unknown at once without intel there, or the current holder (or nobody) with intel; the old "yours" snapshot is not shown.
- (Superseded 2027-01-02: the MOCK district income table is removed; only the Docks 30 is paid by `Data/district_income.json`, and the card shows Headquarters +80 and Docks +30.)
- Rival goals are visible only in the DEBUG panel (debug builds, to be removed). Rivals ON/OFF there means no new missions; fast-forward runs the clock at its top speed.
- Rival planning is spread over frames within 2 ms per frame (headless measurements, not device numbers); the owner has no stated performance target.
- MOCK control growth is slow (about one extra district per rival per year); see the 5 seed table in rival-ai.md.

## 1q. Intel levels, notices and character location

Owner statements (2026-12-30, verbatim in [intel-levels.md](../features/intel-levels.md)): the five intel levels, "Characters have to be in a district. They start in your HQ district. They move to a district when sent on a mission there and stay until the next mission.", and "I would rather the notice come at completion. You always get a message if it fails too (who and what)". Docs only, nothing built. Readings chosen, owner may change (each is in [intel-levels.md](../features/intel-levels.md)): scale 0 to 5 starting at 0; levels include the lower ones; a rival operation is another guild's mission; notices at completion for guilds with intel 2 or more, a failure message for every other guild whatever its intel without the outcome; holdings and characters visible only at 5; Root Out Enemy Holding and Call in Hit need 5; Call in Hit targets one character located in the district; characters start in the HQ district, move when a mission starts and keep their location after it and while wounded or imprisoned. Superseded earlier chosen rules (marked in place): intel 1 reveals holdings, Call in Hit kills a random character of a present guild, no notifications to the player, the MOCK cap of 6, the earlier reading that notices come when a mission starts. Not decided:

- **Notification timing.** The owner chose completion over start. Should a notice ALSO come at the start for a higher level? Chosen: no.
- **Toast and log behaviour.** Built as chosen (2026-12-30): a 3 second stone toast at the top, queued one after another, not tappable; an Events tab (fifth tab) lists the log newest first with date and text, a tap on an entry selects and centres its district; an unread badge on the tab. The owner may change any of these.
- **Travel time.** Chosen: none, the character is in the mission district the moment it starts. The owner may want travel between districts (a mission far away taking longer; characters in transit).
- **Wounded or imprisoned characters.** Chosen: they keep their location (a captured character stays in the district). The owner may want them moved (a prison district, back to the HQ).
- **What rival notices mean for the planner.** Chosen: they only mark a guild as active in a district. Should rivals react (defend, retaliate, avoid)?
- **The cap of 5 and the MOCK pips.** The cap was 6 (MOCK pip count); chosen 5. The pip drawing and the saved values change with it.
- **The constabulary's operations.** Whether a constabulary operation counts as a rival operation and notifies (chosen: it would, same levels; not built, [constabulary.md](../features/constabulary.md)).
- **How intel lowering works.** The owner said enemy guilds can lower intel with certain missions; which, by how much, and whether the player is told (chosen: not defined, not built).
- **How the level 5 pane is shown.** Built as chosen (2026-12-30): a "Rivals here" section with holdings (owner colour, kind, owner), characters (portrait, name, guild) and running missions (mission, guild, finish date); a hint under the intel pips says what the next level reveals; whether characters in transit or hidden ones exist is open.
- **Notification spam.** With several rivals and many districts at intel 2 or more, completions can be frequent. Chosen: one entry per completion, nothing merged; whether to merge, mute, or only toast the first is not decided.
- **Own mission completion.** Chosen: the player's own results are not in the Events log (result cards stay).
- **The failure message at intel 0.** The owner said "You always get a message if it fails too (who and what)". Chosen: it applies to every other guild, anywhere, and hides the outcome and characters.
- **Whether a rival that cannot reach a district is told.** Not decided.

## 1r. District rewards, perks, items and contacts (owner statements 2027-01-01 and 2027-01-02, verbatim in [district-rewards.md](../features/district-rewards.md); cards 1 to 5 of 7 built, the rest docs only)

Items, inventory and contacts (card 5 of 7, 2027-01-02) added these open points; all numbers are MOCK and the readings chosen (owner: "Go ahead with all, Including items and contacts"):

- **Item catalogue.** 14 MOCK items in four kinds (Contraband, Loot, Curio, Tool) with base values 20 to 150. Which items exist, their names, kinds and values are not owner statements. Should Tools and Curios exist at all, and which item is a Heist's "significant item"?
- **Capacity.** A Storehouse holds 40 item units, one unit per item (MOCK). Should big items count more? Should a Headquarters or Safehouse hold a few? Should capacity grow (an upgrade)?
- **Where an item goes.** The Storehouse in the mission's district, else the first with room, else the mission cannot start ("No storehouse space"). Alternatives: let it start and lose the items, or let the guild choose where they go. Items are not moved between Storehouses (not built).
- **Selling.** Fence Items and the Auction pay the item's base value (and the Off Market and Heights payout perks) in the plan; the owner gave no prices and no rule for which item is sold. Does the price vary by district or time?
- **What rivals do with items.** The same Core objects exist for every guild, but the rival planner runs no item or contact mission in this work. Should rivals hold items, sell them, run Smuggle? Do rivals' Storehouses hold items the player can learn of by intel?
- **Item use.** Nothing uses an item yet (the owner said "perhaps" an item could grant an extra stat point, item 1f). Tools (Custom Lockpicks, Forged Seals) are the obvious candidates for a chance bonus.
- **Theft and loss.** A destroyed Storehouse loses its items (chosen). Can items be stolen from a rival's Storehouse (Root Out Enemy Holding, a Heist), or seized by the watch on a failure?
- **Contacts.** One per district per guild, 1 or 2 item kinds from the district's MOCK stock list, drawn once at creation; a second success in the district adds nothing ("Already known"). Should a repeat success add a kind, should a contact ever be lost, and which districts have a supplier (8 of 35 in the MOCK list: Docks, Smugglers' Shore, Marina, North Lighthouse, the three gates and Off Market)?

Perk engine A (card 2 of 7, 2027-01-02) added these open points; all numbers are MOCK and the readings chosen:

- **Moonstone double counts.** The card lists Moonstone as a Blackmail payout x2 perk, but the Noble multiplier already doubles Blackmail run in Moonstone (reading 5 first said the x2 WAS the Noble multiplier). As built the holder gets x2 (Noble) x2 (perk) = x4 for Blackmail run in Moonstone, and x2 elsewhere. Keep both, or drop the perk?
- **Big Hill XP.** "Characters located at Big Hill" is read as characters whose location is Big Hill. A character is moved to the mission's district when a mission starts, so the perk in practice applies to missions run in Big Hill. Other readings: all characters of the guild, or characters resting there.
- **Perk timing.** A perk is read when a mission finishes, not when it starts (so a perk lost while a mission runs is lost for it, and one gained meanwhile counts). The mission dialog shows the chance with the perks held when it is open.
- **Bridge.** +50% is a percent of the control gained, rounded down (Patrol 5 becomes 7).
- **Safehouse bonus.** A Safehouse perk replaces the 20 (The Brambles 30) for Safehouses in its own district; the largest applies if several.
- **Where "anywhere" applies.** The Heights, Moonstone, Off Market, Smiths, Artisans, Docks, South Gate, Citadel: the perk applies wherever the holder runs the named missions (chosen, reading 6).
- **Still without a perk:** Academy (bonus XP on the unique missions card), Washer District (its mission only), and the districts whose perks are costs, recovery, recruits, notices or duration (next card). **Updated by card 3 (below): Academy, Warehouse, Potters' Rise, Temple, Commons, Old Guard, South Shore, Northreach, The Stretch, Basin, Main Gate and North Lighthouse now have their perks; North Gate and Smugglers' Shore (duration, item drop) and the Washer District do not.**

Perk engine B (card 3 of 7, 2027-01-02) added these open points; all numbers are MOCK and the readings chosen:

- **Washer District has no perk and Launder the Evidence was NOT built** on card 3 (built on card 4 of 7, see below). The owner defined the infamy reduction as bribing officials ("Lowering infamy is done by bribing officials in administrative districts. Need control to do that."), and the card builds only Bribe Officials (Citadel and Old Guard). The earlier spec lines about Launder the Evidence (reading 8 of [district-rewards.md](../features/district-rewards.md)) stay as specified but unbuilt. Does the owner want the Washer District to have a perk or a mission of its own?
- **Rival item and contact missions.** Rivals get the perks and the payout multipliers through the same code, but the rival planner does not run item or contact missions in this work; they become available to rivals later. When?
- **Recovery is scaled when the status is set.** A character already wounded keeps the date; the perk of the guild at that moment counts. Should a perk gained or lost later change the remaining days? Days round up (chosen, the existing rule), at least 1; two halves give a quarter, 30 days become 8.
- **Cost rounding and reach.** Costs and wages round down (the owner said wages -10% is rounded down per character; the same is chosen for the Establish and level-up costs). A cost perk applies to the holder wherever it acts, not only in the perk's own district (Warehouse halves Establish Storehouse in every district the guild may establish in). The level-up fee is read when Save is pressed.
- **Perk candidates.** Main Gate's "one extra hire candidate" is a plain level 1 candidate with one skill (like Slums'), tagged `PERK: MAIN GATE`; the others are as the card says. The stats of a perk candidate are drawn again (up to 200 times) until they allow what the district promises (a Combat skill; two skills for The Stretch's level 2 recruit). The recruit's fee is the usual random fee; only the wage follows the level (25). Should a level 2 recruit cost more to hire than a level 1 one?
- **Free notices.** North Lighthouse gives the level 2 notice ("A rival operation took place in ...") and never less than the guild's own intel gives; it gives nothing for districts of other types and does not change failure notices.
- **Wages on the UI.** The Guild rows, the status bar and the Hires price line show the discounted wage; a character's own wage (from the level) is not shown anywhere without the discount.

The owner accepted the district reward proposal v2 ("These suggestions are accepted."), said infamy is lowered by bribing officials in administrative districts with control, said "Go ahead with all, Including items and contacts", said "Infamy makes stealthy missions harder. Intel makes them easier." and "Washer reward lowering infamy is good too". The readings are listed at the top of district-rewards.md. Open:

- **Washer District.** Owner 2027-01-02: "Washer reward lowering infamy is good too"; Launder the Evidence (20 gold, must hold the district, infamy -1, Streetwise 1, team 1, 20 days, not stealthy) is BUILT (card 4 of 7, 2027-01-02). Open: whether it needs control as chosen, its skill, team and days (MOCK), and whether the Washer District should also have a held perk.
- **Infamy too cheap to lower? (card 4 of 7).** Two ways down: Bribe Officials (40 gold, Citadel and Old Guard) and Launder the Evidence (20 gold, Washer District), each -1 per success with no limit; a cap such as one reduction per month per guild is NOT built (chosen). Is 20 to 40 gold per point too cheap, should a reduction be capped, should the price rise with infamy, and should a failed attempt cost infamy as it does (+1 unless Clean Getaway)?
- **Bribe Officials and Launder the Evidence are held-only (chosen).** The owner said "Need control to do that" of bribing; applying it to Launder the Evidence is by analogy. The hold is checked at Start only. Rivals run them at infamy 3 and the gold (MOCK `lowerInfamyAt`), one at a time; is 3 right, and should they keep a gold reserve for wages?
- **Administrative districts.** Chosen: Citadel (Civic) and Old Guard (administrative elites).  The Washer District has its own mission. Are there others (Ironhold, Temple, Academy)? Bribe Officials numbers (40 gold, Persuasion 1, team 1, 20 days, infamy -1) are MOCK.
- **Item and contact detail.** The catalogue, item values, Storehouse capacity, what happens with no Storehouse, item uses, which district holds which contact, what a contact covers, whether a lost Storehouse loses its items.
- **Rival items.** Rivals get perks through the same code and, since card 4 of 7, play the district missions and the two infamy missions (filler, and the infamy hook at infamy 3). The rival planner still does not run item or contact missions in this work. When should they?
- **Docks 30 still desired?** Chosen: the Docks 30 gold a month stays (owner-stated 2026-12-29).
- **HQ 80 still desired?** Chosen: the Headquarters 80 gold a month stays (owner-stated 2026-12-30).
- **Gates 30, Pearl 40, the Hearth's Inns gold.** The owner said on 2026-12-31 "Pearl stays 40. Docks and all gates are 30." These went with the removed MOCK table (chosen, because the owner asked to replace straight gold). Should they come back?
- **Balance of every perk.** Every amount (+10, +20 chance, half cost, half recovery, +25% XP, 0.9 wages ...) is MOCK from the proposal.
- **Payout multiplier table.** Noble x2, Slums x0.5, everything else x1 (chosen), applied also when the district is not held; Pearl's and Moonstone's "x2" are read as this multiplier, not an extra perk. Is that right?
- **Perk stacking.** Same kind adds, scales multiply, held only, chance clamped 0 to 100 (chosen). Rounding (gold down, days up) is chosen. South Shore's wage cut applied per character.
- **Perk scope.** Perks that name missions apply wherever the holder runs them (chosen). "Next door" and "neighbouring" mean map-adjacent districts.
- **Should perks show in the pane?** Whether the district pane, the Holdings screen or the month-end card lists the perks a held district gives, and how.
- **Market.** "Payout rises with control": BUILT with a chosen formula, Shakedown pays rewardGold x (0.5 + control / 100) (x0.5 at 0 control, x1.5 at 100), MOCK, in `payout_scale.json`. Right? Should other Market missions scale too?
- **Mission rewards after the income table (built 2027-01-02).** The MOCK mission rewards (Pickpocket 40, Burglary 150, Shakedown 90, ...) were not changed: wages were paid in every simulated game. Do they need re-tuning once perks, items and the district missions exist?
- **Rival planner targets without the table.** Chosen: every known district is a target worth max(1, income) per control needed, so the Docks come first and the rest by how near they are to being held (the Slums were skipped before). Should rivals prefer districts for their perks later?
- **Washer District without its mission.** Solved on card 4 of 7: Launder the Evidence is built. The Washer District still has no held perk.
- **Unknown effects.** Hide Loot in the Kilns (Potters' Rise) and Steal the Armoury Keys (Ironhold) have no stated effect; built as gold missions (80 and 200, MOCK) as the card said. Amounts, skills, teams and days of all 14 district missions are MOCK. The item parts of Raid a Shipment, Rob a Merchant Prince, Steal a Rare Tome and the auction's sale wait for the items card.
- **District mission choices (card 4 of 7, chosen).** `intelNeighbours` draws at random among the neighbours below intel 5; `intelChosen` is picked at Start (a drop-down of all 35 districts), a rival picks at random; `freePrisoner` frees the prisoner with the most days left; which missions are stealthy (11 of the 14); the payout of Rob a Merchant Prince is the largest (300, x2 in Pearl). The dialog shows `On success: ...` only for the district missions. Does the owner want gold missions in every district, should Jailbreak need a prisoner held in the Old Guard, and should Explore the Tunnels choose the two neighbours?
- **Kinds added to the card's vocabulary** (chosen): mission duration scale, monthly item drop, payout that rises with control, percent control gain as a scale.
- **Stealthy missions.** Built 2027-01-02; the open points are in item 1s.
- **Recruits at level 2.** The owner: "Districts that provide extra recruits may provide recruits at level 2 with an additional skill." Chosen: The Stretch only (as proposed), Basin gets a Combat-skill candidate.

## Deferred

Owner: "Put government control off for now." The third win condition (enough control over the city government) is deferred, with its questions (what "enough" means, how it is gained). Not designed; see [victory-and-rivals.md](../features/victory-and-rivals.md).

## 2. Monetisation

Paid, free, ads, in-app purchases, or none. Store fees as quoted (Google Play US$25 one time, Apple Developer Program 99 USD per year) are in [terms-and-store-rules.md](terms-and-store-rules.md).

## 3. Online vs offline

Whether the game needs a network connection, and whether it has any multiplayer or shared state.

## 4. Backend and persistence

Whether a backend exists, which technology, and how player data is stored and synced. Depends on item 3.

## 5. Art style

Visual direction, 2D or 3D, asset sources.

## 6. Target Android and iOS versions

Minimum supported OS versions and device classes. Sourced store requirements (Google Play target API level 36 for new apps, Xcode 26 or later for App Store Connect uploads, as quoted on 2026-12-29) are in [terms-and-store-rules.md](terms-and-store-rules.md); the pinned Godot and Android SDK platform in [tooling-gaps.md](tooling-gaps.md) are not compared with them yet.

## 7. iOS build path

iOS export and signing require macOS tooling that is not available on the Linux development host. How iOS builds are produced (for example a Mac or a hosted macOS CI service) is undecided.

## 8. Godot and .NET version pinning

The exact Godot 4.x and .NET versions are not chosen. Support for C# in mobile exports should be verified against the chosen version (separate tooling card).

## 9. Save model

How game progress is saved (local only, cloud, account). Depends on items 3 and 4.

## 1s. Infamy makes stealthy missions harder, intel makes them easier (owner 2027-01-02, verbatim in [infamy.md](../features/infamy.md); built 2027-01-02; the readings are chosen, MOCK)

- **The amounts.** -2 chance per point of infamy (0 to -20) and +4 per level of intel in the district (0 to +20) are chosen MOCK values in `mock_missions.json` `settings`. Should they be larger, smaller, or not linear?
- **Which missions are stealthy.** The owner did not say. Chosen: Pickpocket, Burglary, Heist, Blackmail, Make Contact with Supplier, Smuggle Contraband, Purchase Contraband, Tail Agent, Call in Hit, Assassinate Official, Gather Intel. Not stealthy: Root Out Enemy Holding, Patrol, Shakedown, Bribe Guards, Fence Items, Establish Storehouse, Establish Safehouse, Scry. Are Call in Hit and Assassinate Official stealthy (open violence)? Is Gather Intel?
- **Control.** The owner said earlier that higher control and intel give better chances of success. Only intel is built, for stealthy missions. Does control enter the chance, for which missions, and by how much? (Not added: the owner did not say.)
- **Non-stealthy missions.** Does infamy (or intel) affect them? Built: no, neither does anything.
- **Intel on non-stealthy missions.** The owner's earlier "Higher control and intel gives better chances of success" might apply to every mission; built for stealthy missions only.
- **The authorities.** The owner's first statement said infamy "directs authorities to you more often". Still undefined: what they are and what they do (the constabulary, [constabulary.md](../features/constabulary.md), may be it).
- **Rivals.** Built: rivals get both terms from their own infamy and intel. Rivals sit at infamy 10 nearly always, because nothing lowers their infamy yet (they do not run Bribe Officials): should they?
- **Gather Intel is stealthy.** So a guild with high infamy finds it harder to raise the intel that would offset the infamy. Intended?
- **Display.** A term is listed in the dialog only while it is not 0. Should both always show?
