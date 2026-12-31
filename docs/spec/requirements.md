# Requirements

Each requirement is numbered `REQ-xxx` and is followed by a testability criterion. Requirements that are design properties verifiable only by inspection are marked *Non-testable as stated*.

Requirements below come only from owner statements (2026-12-25; REQ-008 to REQ-014 from 2026-12-28; REQ-024 to REQ-026 from 2026-12-29; REQ-027 to REQ-039 from 2026-12-30). Values the owner did not give are TBD. Do not add requirements without owner input. Platform and engine choice: [ADR-001](../adr/001-godot-mobile-client.md).

## Format

```
REQ-001: <What the system must do.>
  *Testable when:* <observable pass/fail condition.>
```

## Functional Requirements

REQ-001: A character with Pickpocketing skill level 1 or more can be assigned to the Pickpocket mission in the market (the 2026-12-28 skill list has no Pickpocketing: see [open-questions.md](../notes/open-questions.md) item 1f), and that mission requires no minimum control level (owner: "with no infiltration or control"). Whether "infiltration" means intel is TBD, so no intel minimum is asserted either way. See [missions.md](../features/missions.md).
  *Testable when:* with control at its lowest value in the market, a character with Pickpocketing level 1 can be assigned to Pickpocket there.
  *Update 2026-12-28:* the skill rule is now a (skill, minimum level) requirement on the mission (MOCK: Thievery 1, the owner decides the real skill); see REQ-012 to REQ-014 and [missions.md](../features/missions.md).

REQ-002: A Shakedown mission requires a high level of control in the district. The numeric value of "high" is TBD.
  *Testable when:* a Shakedown cannot be started below the control value defined as "high" and can be started at or above it (value TBD).

REQ-003: Higher control and higher intel in a district give a better chance of mission success; higher intel also gives a better chance to detect competitors' missions. Formulas and numbers are TBD.
  *Testable when:* with all else equal, success chance at higher control (or intel) is not lower than at lower control (or intel). Exact values TBD.
  *Update 2026-12-30:* the owner's chance formula (REQ-027 to REQ-032) has no control or intel term; none is implemented, and how they relate to the chance is an open question ([open-questions.md](../notes/open-questions.md) item 1n).

REQ-004: The player wins by destroying all other guilds or by having control over all districts. The player loses when they have no characters or no holdings (buildings); either alone loses. Control over the city government is deferred and is not a win condition. See [victory-and-rivals.md](../features/victory-and-rivals.md).
  *Testable when:* a win state is reached when the last other guild is destroyed or when all districts are controlled by the player's guild; a lose state is reached when the player has zero characters or zero holdings.

REQ-005: The guild has an infamy level that makes missions harder and directs authorities to the guild more often. The scale's top is 10 (REQ-040); effects are TBD. See [infamy.md](../features/infamy.md).
  *Testable when:* TBD (needs the owner's infamy scale and effect sizes).
  *Update 2026-12-30:* the owner stated how infamy rises on failed missions (REQ-039); its effects are still TBD.

REQ-006: Other guilds exist and are played by the computer. Their number and behaviour are TBD.
  *Testable when:* a new game contains at least one computer-controlled other guild (number TBD).

REQ-007: Characters who cannot be paid at the end of the month might leave. Defined by the owner statement of 2026-12-29 as REQ-018 (random characters are dropped until the rest can be paid); any warning is TBD. See [monthly-cycle.md](../features/monthly-cycle.md).
  *Testable when:* TBD (needs the owner's chance).

REQ-008: A character gains a level by successfully completing missions, following the sequence 1, 2, 3, 5, 8, 13, 21, 34, 55 successful missions for successive levels, and the requirement stays 55 after that (owner, 2026-12-28: "Repeat at 55"). The owner's numbers are read as successes needed per level counted since the previous level-up (chosen, owner may change; see [characters.md](../features/characters.md)). See [character-progression.md](../features/character-progression.md).
  *Testable when:* a character at level 1 with 0 successes reaches level 2 on the 1st success, level 3 after 2 more, then needs 3, 5, 8, 13, 21, 34 and 55 more for the next levels, and 55 more for each level after that (reading chosen).

REQ-009: A skill's first level requires 10 in its stat, the second level 13 and the third level 16 (owner, 2026-12-28). Skills and their stats are listed in [characters.md](../features/characters.md).
  *Testable when:* a character with the stat at 9 cannot take level 1 of a skill on that stat and with 10 can; with 12 cannot take level 2 and with 13 can; with 15 cannot take level 3 and with 16 can.

REQ-010: Skill levels are taken in order: level 1 before level 2 before level 3 (owner, 2026-12-28).
  *Testable when:* a character with a skill at level 0 cannot take level 2 or 3 of it, and at level 1 cannot take level 3, whatever the stat.

REQ-011: A skill has at most three levels (owner, 2026-12-28: "Skills have up to three levels").
  *Testable when:* a skill at level 3 cannot be raised further.

REQ-012: Skill levels are not cumulative across characters (owner, 2026-12-28: "two characters with lvl 1 lockpicking are not the same as 1 character with lvl 2"). A mission requirement (skill, minimum level) is covered by an assigned character only if that one character holds the skill at the minimum level or higher. See [missions.md](../features/missions.md).
  *Testable when:* for a requirement (Lockpicking, 2), two assigned characters with Lockpicking 1 do not cover it, and one assigned character with Lockpicking 2 does.

REQ-013: A character assigned to a mission is busy for the duration of the mission and cannot be used elsewhere (owner, 2026-12-28). The duration is TBD. See [missions.md](../features/missions.md).
  *Testable when:* after a mission is started with a character, that character cannot be assigned to another mission until the first mission has finished.

REQ-014: A mission can be started only when every one of its skill requirements is covered by the assigned characters (owner, 2026-12-28: missions require skills, and once the characters are chosen it can be started; the "only when" is a reading, see [missions.md](../features/missions.md)).
  *Testable when:* a mission with requirements (Lockpicking, 2) and (Intimidation, 1) cannot be started when one of them is uncovered and can be started when both are covered, by one character or by two.

REQ-015: The gold in the guild's coffers is an actual value, not a display constant (owner, 2026-12-29: "I want to have the gold that you have in your coffers be an actual value"). See [guild-finances.md](../features/guild-finances.md).
  *Testable when:* the guild has a gold value that can be read; mission rewards and payments change that value and the value shown equals it; it is never negative (the never-negative part is a reading, chosen).

REQ-016: When the player hires someone, the available gold decreases (owner, 2026-12-29: "when you hire someone it should decrease from the available gold"). The amount is the candidate's hire fee and a hire the gold cannot cover is refused (both readings, chosen, owner may change). See [guild-finances.md](../features/guild-finances.md).
  *Testable when:* with gold G and a candidate with fee F <= G, after hiring the gold is G - F, deducted once, and the character is on the roster; with F > G the hire is refused, gold stays G and the roster is unchanged.

REQ-017: At the end of the month the guild's gold is reduced by the amount its characters demand (owner, 2026-12-29: "At the end of the month it should deduct the amount that your characters demand"). The month end is the game calendar month boundary and the amount is the sum of every rostered character's monthly wage (both readings, chosen, owner may change). See [monthly-cycle.md](../features/monthly-cycle.md), [guild-finances.md](../features/guild-finances.md).
  *Testable when:* with enough gold, when the game date moves from the last day of a month to the first of the next, gold decreases by the sum of the roster's wages, once per month boundary.

REQ-018: If the guild cannot pay everyone at month end, a character is picked at random and dropped from the roster, repeated until the guild can afford to pay everyone left (owner, 2026-12-29: "pick a character at random and drop them from the list until you can afford to pay everyone you have"). See [guild-finances.md](../features/guild-finances.md).
  *Testable when:* with gold below the roster's wage sum, at month end randomly chosen characters are removed one at a time until the remaining wage sum is at most the gold, the remaining wage sum is then deducted, and gold is not negative; with a fixed random seed the same characters are dropped in the same order.

REQ-019: When the player has no characters left the guild is dissolved: a popover says "You no longer have any more characters and your guild is dissolved." with an OK button, and OK goes back to the main menu (the title screen) (owner, 2026-12-29: "Add the lose condition for the situation where you run out of characters. If you hit that point it should show a popover thing that says, "You no longer have any more characters and your guild is dissolved." Have an OK button and when you press it it goes back to the main menu"). This is the no-characters half of REQ-004; the no-holdings half is not built. See [victory-and-rivals.md](../features/victory-and-rivals.md).
  *Testable when:* after the last character leaves the roster the popover shows the exact sentence and one OK button; the game clock is paused and cannot be started; OK shows the title screen; New Game then starts with the initial gold, roster and date.

REQ-020: At the start of a game every guild, the player's and each rival's, has four characters and one territory (owner, 2026-12-29: "For every guild every other guild should start the same way: four characters, one territory each, and that's it"; "You should start out with four characters, each of them level 1, with random stats and random skills"). The meaning "every guild starts the same way" is a reading, chosen. See [new-game.md](../features/new-game.md).
  *Testable when:* after a New Game, each guild in the world has exactly four characters and exactly one territory, no district is the territory of two guilds, and every one of the player's characters is level 1.

REQ-021: The player starts with one holding, called the headquarters (owner, 2026-12-29: "it should start you out with a single territory and a single holding and that should be called your headquarters"). See [guild-assets.md](../features/guild-assets.md).
  *Testable when:* after a New Game the player has exactly one holding, named "Headquarters", and the Holdings screen lists only it; no text names it "Thieves' Warren".

REQ-022: To know whether a rival guild controls a district the player needs a level of intel in it (owner, 2026-12-29: "you have to have a level of intel on a territory to know if it is controlled by a rival guild. Right now it just shows on the map"). The level is not stated (chosen: 1; owner may change). See [city-map.md](../features/city-map.md).
  *Testable when:* with intel 0 in a district the player does not hold, the map and the district panel do not reveal whether a rival controls it; once the player has the required intel level in it they do.

REQ-023: After the player clicks New Game a screen lets them customise exactly these settings before the game starts: the number of enemy guilds, the map, the starting gold, the starting number of recruits, and a seed; the seed that will be used is visible before the game starts (owner, 2026-12-29: "we should probably show a screen that lets you customize some of the settings, like the number of different enemy organizations. It would let you select a map because maps, I expect, will be static. It would let you set your starting gold and starting number of recruits. That's probably it for now. I guess it would allow you to put in a seed and view the seed that's going to be used if you start a game"). Defaults, ranges, the hashing of typed text and the reading "a particular game" for "a particular mission" are chosen, owner may change. See [new-game.md](../features/new-game.md).
  *Testable when:* the settings are exactly those five; a game started with enemy guild count N, starting recruits R and starting gold G has N rival guilds, R characters in every guild and G gold for the player; two games with the same settings and the same seed are identical; the same seed text always gives the same seed number and digits give that number. (Core built and unit tested 2026-12-29; the screen is built and tested headless by `tests/integration/new_game_settings.gd` NGS-01..NGS-14, 2026-12-29, not on a device.) Intel being lowered by enemy guilds' missions (owner, same date) is NOT a requirement yet: the missions are undefined.

REQ-024: While the player's guild controls the slums district, it provides 2 additional recruits per month (owner, 2026-12-29: "a slums district that, if you control it, provides 2 additional recruits per month"). Chosen, owner may change (built 2026-12-29): control means the player's control in the district is at or above the territory control threshold; "additional recruits" are 2 extra hire candidates on top of the three base candidates in the next hire list, tagged SLUMS (docs/features/monthly-cycle.md). See [section-types-and-yields.md](../features/section-types-and-yields.md).
  *Testable when:* with the slums controlled, the month's recruits are 2 more than the same month without it; without control there is no such bonus. Unit tested 2026-12-29 (`DistrictRewardTests`) and headless (`tests/integration/district_rewards.gd`); not on a device.

REQ-025: While the player's guild holds the docks district, it gives 30 gold a month (owner, 2026-12-29: "If you hold the docks you get 30 gold a month"). Chosen, owner may change (built 2026-12-29): holding means control at or above the territory control threshold; the 30 gold is credited at month end before wages are paid. This conflicts with the 2026-12-25 statement "contraband items for the docks"; see open-questions.md item 1j. See [section-types-and-yields.md](../features/section-types-and-yields.md).
  *Testable when:* at month end with the docks held the guild's gold rises by 30 (apart from wages and other income); without holding it, it does not. Unit tested 2026-12-29 (`DistrictRewardTests`) and headless (`tests/integration/district_rewards.gd`); not on a device.

REQ-026: A Smuggle mission at the docks can be run only after the player has made a supplier contact with the Contact Supplier mission, and on completion gives an item from a contact the player has (owner, 2026-12-29: "You have to make the contact first and then run the smuggle mission"; "When it completes you get an item from a contact that you have"). The mission names, team size, how a contact is stored and which items it covers are not decided; see open-questions.md item 1j. See [missions.md](../features/missions.md).
  *Testable when:* with no supplier contact the Smuggle mission cannot be started and the reason is shown; after the Contact Supplier mission has succeeded it can be started; its success gives one item from a contact the player has.

REQ-027: A mission's chance of success is 50% in general (owner, 2026-12-30: "Missions should have a 50% chance of success generally"). Readings chosen, owner may change: the chance is built by adding percentage points to the base, and the Establish missions use the general 50. See [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* a mission other than Gather Intel, with no required skill above its minimum, no optional skill covered and no extra characters, has a success chance of 50.

REQ-028: Gather Intel's chance of success is 80% (owner, 2026-12-30: "Gather Intel should be 80%"). See [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* a Gather Intel mission with no bonus from skills or extras has a success chance of 80.

REQ-029: For each required skill of a mission, each level above the specified minimum improves the chance by 20% (owner, 2026-12-30: "Levels of required skills above what is specified improve chances by 20% per level"). Readings chosen, owner may change: the level counted is the best single assigned character's level in that skill (levels are not added across characters, REQ-012), and levels run 0 to 3. See [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* for a requirement (Lockpicking, 2), an assigned character with Lockpicking 3 adds 20 to the chance, one with Lockpicking 2 adds 0, and a team with one Lockpicking 3 and one Lockpicking 1 adds 20, not 40.

REQ-030: A mission can have optional skills, and covering them improves the chance by 20% (owner, 2026-12-30: "Missions can have optional skills specified too. Covering those skills improves by 20%"). Readings chosen, owner may change: "covering" means any assigned character holds the skill at level 1 or more, and the +20 is flat per optional skill, not per level. See [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* for a mission with one optional skill, assigning a character with it at level 1 adds 20 to the chance, at level 3 still adds 20, and with nobody holding it adds 0; a mission with two optional skills both covered adds 40.

REQ-031: Up to 3 arbitrary extra characters can be added to a mission regardless of their skills (owner, 2026-12-30). Readings chosen, owner may change: an extra is each assigned character beyond the mission's required team size (`teamMin`); the largest team is `teamMin` + 3. See [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* a mission with `teamMin` 2 accepts a team of 5 and refuses a team of 6; the extras may have any skills.

REQ-032: The first extra character improves the chance by 10% and the second and third by 5% each (owner, 2026-12-30: "The first additional character on the mission improves chances by 10%. Second and third impoves by 5%"). See [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* with otherwise equal teams, 1 extra adds 10, 2 extras add 15 and 3 extras add 20 to the chance, whatever the extras' skills. The result is clamped to 0 to 100 (the clamp is chosen, the owner stated no cap): a Heist at base 50 with +20, +20 and +15 has a chance of 100, not 105.

REQ-033: When a mission succeeds its success effects are applied; when it fails one outcome is picked at random from Clean Getaway, Close Call, Fight Broke Out, Character Captured, Character Wounded and Character Killed (owner, 2026-12-30). The effect of each outcome is chosen, owner may change (Clean Getaway and Close Call have no lasting effect; Fight Broke Out loses district control; Captured imprisons, Wounded wounds and Killed removes ONE random participant; see [mission-resolution.md](../features/mission-resolution.md)).
  *Testable when:* a failed mission produces exactly one of the six outcomes and no other; a successful one produces none of them.

REQ-034: Each mission has its own chances for the failure outcomes, given as percentage bands with the most severe outcome closest to 0%, and not every mission has every outcome (owner, 2026-12-30). Readings chosen, owner may change: the bands are an ordered table from 0 to 100 with no gap; the order of severity is Killed, Captured, Wounded, Fight Broke Out, Close Call, Clean Getaway; the outcome is the band that contains a score rolled from 0 to 100. The band numbers are MOCK. See [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* for a mission's band table the first band starts at 0 and holds the most severe outcome that mission has, the severity never decreases as the score rises, the last band ends at 100, and a fixed score gives the same outcome every time; at least one mission has no Character Killed band and at least one has all six outcomes.

REQ-035: A Safehouse in the district of the mission adds 20% to the score used to determine negative effects (owner, 2026-12-30). Readings chosen, owner may change: the 20 is added in percentage points to the rolled score and the score is capped at 100. See [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* for a failed mission with a given rolled score S, the outcome is the band containing min(100, S + 20) when the player has a Safehouse in that district and the band containing S when not; a Safehouse in another district changes nothing.

REQ-036: Scry is offered only in the Academy and Temple districts (owner, 2026-12-30: "Scry is only academy and temple district."). This supersedes the earlier chosen rule that Scry is offered everywhere. See [section-types-and-yields.md](../features/section-types-and-yields.md).
  *Testable when:* Scry is listed in the districts with ids `academy` and `temple` and in none of the other 33 districts.

REQ-037: The mission Establish Storehouse is offered in the Warehouse, Docks, Marina, Smugglers' Shore and Off Market districts, costs 50 gold, and on success puts a Storehouse holding on the district (owner, 2026-12-30). Readings chosen, owner may change: the cost is charged when the mission is started and not refunded; one Storehouse per district at most. See [mission-resolution.md](../features/mission-resolution.md), [guild-assets.md](../features/guild-assets.md).
  *Testable when:* Establish Storehouse is listed in the districts `warehouse`, `docks`, `marina`, `smugglers_shore` and `off_market` and in no other; the mission cannot be started with under 50 gold; a started mission reduces gold by 50; after it succeeds the guild has a Storehouse holding whose district is that district.

REQ-038: The mission Establish Safehouse is offered in every district except Citadel, Ironhold and Old Guard, costs 50 gold, and on success puts a Safehouse holding in the district (owner, 2026-12-30). Readings chosen, owner may change: as REQ-037 for the cost timing and the limit of one per district. See [mission-resolution.md](../features/mission-resolution.md), [guild-assets.md](../features/guild-assets.md).
  *Testable when:* Establish Safehouse is listed in 32 districts and not in `citadel`, `ironhold` or `old_guard`; it cannot be started with under 50 gold; a started mission reduces gold by 50; after it succeeds the guild has a Safehouse holding whose district is that district.

REQ-039: Every failed mission whose outcome is not Clean Getaway adds 1 to the guild's infamy (owner, 2026-12-30: "All failures other than clean Getaway add 1 to infamy."). Readings chosen, owner may change: exactly 1 per failed mission, once per mission and not per affected character; a success adds 0; infamy is capped at 10 (REQ-040). No other effect of infamy is defined and none is built. See [infamy.md](../features/infamy.md), [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* with infamy 0, a failure with outcome Close Call, Fight Broke Out, Captured, Wounded or Killed leaves infamy at 1, and a failure with Clean Getaway leaves it at 0; a success leaves it unchanged; a failure with Wounded on a team of three adds 1, not 3; at infamy 10 a failure leaves it at 10; ten failures from 0 reach 10 and the eleventh adds nothing.

REQ-040: The guild's infamy has a maximum of 10 (owner, 2026-12-30, verbatim: "Infamy cap at 10."). Infamy never goes above 10; a failure at 10 adds nothing. The status bar draws ten pips. What infamy does at any value is not stated and not built. See [infamy.md](../features/infamy.md), [mission-resolution.md](../features/mission-resolution.md).
  *Testable when:* `GuildState.InfamyMax` is 10; from infamy 0, ten failures other than Clean Getaway give infamy 10 and an eleventh leaves it at 10 (result change 0); the status bar shows ten pips and none is clipped or overlaps the date, gold or wages at 360 and 390 px wide.

REQ-041 (the random assignment is superseded as the default by REQ-048, 2026-12-30, docs only): Each rival guild is assigned one of the four goals Territory, Domination, Income and Influence at random (owner, 2026-12-30: "Rivals should have a randomly assigned goal"). Readings chosen, owner may change: drawn at New Game from the seeded stream, uniform, repeats allowed, saved with the world. See [rival-ai.md](../features/rival-ai.md).
  *Testable when:* every rival guild of a new world has exactly one of the four goals; the same seed gives the same goals; across many seeds all four goals occur.

REQ-042: A rival's goal is not revealed to the player (owner, 2026-12-30: "Goal is not revealed to the player"). Reading chosen, owner may change: it is not shown on the map, the action pane, any card or message or the New Game settings; it shows only in the DEBUG panel (debug builds) and in test output. See [rival-ai.md](../features/rival-ai.md).
  *Testable when:* no text built for the map, action pane, result cards or New Game settings contains a rival's goal; in a release build no control shows it.

REQ-043: Rivals seek to make sure all their characters are busy at all times, prioritizing missions that further their goal (owner, 2026-12-30). Readings chosen, owner may change: each game day a rival tries to start a mission for every Available character; missions that raise control in its income target come first; any other legal mission is the fallback; the missions obey the same rules as the player's. See [rival-ai.md](../features/rival-ai.md).
  *Testable when:* in a seeded world, after a game day no Available rival character remains while a legal mission could have been started for it; no rival mission breaks a rule the player's missions obey (skills, team size, district availability, locks).

REQ-044: With the Income goal the computer player tries to control territories for the maximum income (owner, 2026-12-30: "computer player attempts to control territories for the maximum income"; only Income is implemented for now). Readings chosen, owner may change: it targets the district with the best monthly income divided by the control still needed, and the other goals use this strategy as a placeholder. District incomes are MOCK ([section-types-and-yields.md](../features/section-types-and-yields.md)). See [rival-ai.md](../features/rival-ai.md).
  *Testable when:* in a seeded world a rival with the Income goal sends control missions to the highest scoring reachable district; the same seed and player actions give the same result.

REQ-045: Rival guilds get wages and infamy (owner, 2026-12-30: "Rivals get wages and infamy and should not know the whole map."). Readings chosen, owner may change: a rival pays its characters' wages at month end exactly as the player does (same wage values, same random-drop rule, rewards before wages); a rival's infamy starts at 0, adds 1 for every failed mission outcome except Clean Getaway (cap 10) and has no other effect yet. Core logic built 2026-12-30 (UI not built); was docs only, not built. See [guild-finances.md](../features/guild-finances.md), [infamy.md](../features/infamy.md), [rival-ai.md](../features/rival-ai.md).
  *Testable when:* at a month end a rival whose gold is below its wages drops random characters until the rest can be paid and its gold falls by the wages of the remainder, exactly as the player's; a rival's infamy is 0 at New Game, a rival failure with Close Call, Fight Broke Out, Captured, Wounded or Killed adds 1, Clean Getaway and success add 0, and it never exceeds 10.

REQ-046: Rivals do not know the whole map (owner, 2026-12-30: "Rivals get wages and infamy and should not know the whole map."). Readings chosen, owner may change: a rival has per-district intel like the player (0 everywhere at the start; its own territory and holdings always known; +1 on its successful Gather Intel) and a last-known snapshot per district; its planner uses only that knowledge. This supersedes the earlier chosen "rivals know the whole map". Core logic built 2026-12-30 (UI not built); was docs only, not built. See [rival-ai.md](../features/rival-ai.md).
  *Testable when:* in a new world a rival's planner can name no district other than its own as a target of any kind; a rival's planner never targets an enemy holding in a district where its intel is 0, whatever the true world holds, and does so once its intel there is 1 or more.

REQ-047: The game is won when exactly one guild is standing (owner, 2026-12-30: "Add the win condition for only 1 guild standing."). Readings chosen, owner may change: standing means at least one character and at least one holding; the win is checked the instant a guild stops standing; when the player is the survivor a victory popover shows "Every rival guild has fallen. Tor-Caelis is yours." with an OK button back to the title screen and the game over state of the dissolved popover; if the last two guilds fall in the same instant the player loses. Control of all districts is not part of this requirement. Docs only, not built. See [victory-and-rivals.md](../features/victory-and-rivals.md).
  *Testable when:* with the player and two rivals, eliminating both rivals shows the victory popover once, pauses the clock and returns to the title on OK; eliminating the player first shows the loss popover and never the victory one; two guilds falling in the same instant give the player's loss; one guild standing while others exist cannot happen.

REQ-048: Rival guilds default to the Domination goal; they should aggressively try to knock everyone else out (owner, 2026-12-30: "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out"). This supersedes the random goal assignment of REQ-041 as the default. Readings chosen, owner may change: New Game assigns Domination to every rival; the setting `rivalGoalAssignment` (`AllDomination` default, `Random`) keeps the random draw available; the goal stays hidden from the player (REQ-042); the Domination strategy of [rival-ai.md](../features/rival-ai.md) interpretation 34. Built in Core 2026-12-30 (card 3 of 4).
  *Testable when:* every rival of a new world has the goal Domination under the default setting, whatever the seed; with the setting `Random` the earlier draw applies; a Domination rival whose characters are available starts Root Out Enemy Holding, Call in Hit or Gather Intel before any control mission whenever one is legal for it.

REQ-049: A guild with no characters or no holdings is out (owner, earlier: "Lose when you have no characters OR no holdings (buildings)", stated for the player; REQ-004, REQ-019). Reading chosen, owner may change: the same rule applies to every guild; it is eliminated at once, its characters disbanded, its holdings removed, its control zeroed, and it never returns; the constabulary is not a guild and does not count. Docs only, not built (the no-characters half for the player is built, REQ-019). See [victory-and-rivals.md](../features/victory-and-rivals.md), [guild-assets.md](../features/guild-assets.md).
  *Testable when:* a guild whose last holding is destroyed, or whose last character is lost, is eliminated at once; its control in every district is 0 afterwards; it starts no mission and pays no wages; a guild with one character and one holding is still standing.

REQ-050: A guild has an intel level per district with five levels (owner, 2026-12-30, verbatim): "Intel level 1: Who has control of a district / 2: get notifications when a rival operation happens there but not what or who / 3: notifications when a rival operation happens and what it is but not who / 4: notifications of rival missions what and who / 5: all rival missions plus rival holdings and characters in the district". Readings chosen, owner may change (all in [intel-levels.md](../features/intel-levels.md)): the scale is 0 to 5 and starts at 0; a level includes the lower ones; a "rival operation" is a mission of another guild; the notice is raised when it COMPLETES (owner, later: "I would rather the notice come at completion. You always get a message if it fails too (who and what)"); a failed rival mission notifies every other guild with who, what and where whatever its intel; holdings and characters are visible only at 5. Built in Core 2026-12-30 (card 3 of 4).
  *Testable when:* at intel 1 the district shows its controlling guild and no notice is raised; at 2 a completed rival mission in it adds one entry naming the district only; at 3 also the mission; at 4 also the guild; at 5 also the district's rival holdings, rival characters and running missions are shown; at 0 or 1 a completed rival mission adds no entry, but a failed one adds one naming guild, mission and district; no entry is raised for the guild's own missions or when a mission starts.

REQ-051: Characters have to be in a district and start in the guild's HQ district (owner, 2026-12-30, verbatim: "Characters have to be in a district. They start in your HQ district."). Readings chosen, owner may change: it holds for every character of every guild, hires included. Docs only, not built. See [intel-levels.md](../features/intel-levels.md), [characters.md](../features/characters.md).
  *Testable when:* every character of a new game (the player's and the rivals') has a location, and it is the Headquarters district of its guild; a character hired later has that location too.

REQ-052: Characters move to a district when sent on a mission there and stay until the next mission (owner, 2026-12-30, verbatim: "They move to a district when sent on a mission there and stay until the next mission."). Readings chosen, owner may change: the move is immediate when the mission starts (no travel time); the location is kept when the mission ends and while Wounded or Imprisoned. Docs only, not built. See [intel-levels.md](../features/intel-levels.md).
  *Testable when:* after a mission is started in district D every assigned character's location is D; after it ends it is still D; it changes only when the character starts another mission, in that mission's district.

REQ-053: The Headquarters grants 80 gold a month (owner, 2026-12-30, verbatim: "New rule - HQ grants 80 gold/month. Characters cost 20 gold/month plus 5 / month per level past 1."). Readings chosen, owner may change: every guild that owns a Headquarters earns it, the rivals too; it is credited at month end with the district income, before the wages, and listed on the month-end card as `Headquarters: +80 gold`; it stacks with a held district's income without double counting; a destroyed Headquarters stops it; the amount is data (`Data/holding_income.json`), not code. Built in Core 2026-12-30. See [guild-finances.md](../features/guild-finances.md) interpretation 13, [monthly-cycle.md](../features/monthly-cycle.md), [guild-assets.md](../features/guild-assets.md).
  *Testable when:* the player and every rival with a Headquarters gain 80 gold at a month end (before the wages are taken); after the Headquarters is destroyed the next month end gives nothing for it; a guild whose Headquarters is in a district it holds with income 30 gains 110 (not 80, not 140); the player's month-end result carries a `Headquarters` line of 80 and the card reads `Headquarters: +80 gold`; changing the number in `holding_income.json` changes the income with no code change.

REQ-054: A character's monthly wage is 20 gold plus 5 per level past level 1 (owner, 2026-12-30, verbatim: "New rule - HQ grants 80 gold/month. Characters cost 20 gold/month plus 5 / month per level past 1."). Readings chosen, owner may change: wage = 20 + 5 x (level - 1), no cap; computed from the character's current level, never stored, so a level-up raises it from the next month end; it replaces the MOCK wage values (mock characters, recruits, hire candidates), applies to the status bar total, the Guild header, the month-end payment, the random-drop rule and the rivals' characters; hire fees stay MOCK; the numbers are data (`Data/wages.json`). Built in Core 2026-12-30. See [guild-finances.md](../features/guild-finances.md) interpretation 14, [characters.md](../features/characters.md).
  *Testable when:* the wage is 20, 25, 40 and 75 at levels 1, 2, 5 and 12; a level-up changes the next month-end payment by 5; four level 1 characters cost 80 in total; every hire candidate shows 20 and a hired candidate costs 20; the drop rule still removes random characters only while the gold is below the total.

## Non-Functional Requirements

TBD

## Platform Requirements

TBD
