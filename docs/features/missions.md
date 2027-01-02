# Missions

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25 and 2026-12-28); everything else is TBD or MOCK. The 2026-12-28 owner statement on assignment, requirements, the timer and outcomes is recorded verbatim below ("Owner Statement: assigning characters, timer and outcomes") and summarised in "Mission requirements, assignment, timer and outcomes". The 2026-12-30 owner statement on the success chance, failure outcomes, Scry and the two Establish missions is recorded verbatim below ("Owner Statement: success chance, failure outcomes, Scry and the Establish missions") and in [mission-resolution.md](mission-resolution.md); it supersedes the MOCK chance formula and the chosen "Scry anywhere" rule (docs ahead of code: not built yet). Mission durations count in game days of the [game clock](game-clock.md). The mission logic and the playable UI are built on MOCK numbers (see "Built in the UI").

## Owner Statements

- Characters can be put to work on missions in different sections, depending on the section and the character's skill set.
- Example: a character with Pickpocketing skill level 1 or more can be assigned to the market to pick pockets.

## Skill conflict (open)

The owner's 2026-12-25 statement above uses a Pickpocketing skill. The owner's skill list of 2026-12-28 ([characters.md](characters.md)) has 24 skills and **no Pickpocketing**; it has Thievery (Dex). Chosen, owner may change: until the owner says otherwise, Pickpocket mission eligibility uses Thievery level 1 or more, and the earlier MOCK skills (Pickpocketing, Lock Picking, Appraisal, Haggling, Observation, Brawling) are replaced by the 24 listed skills. The wording above and in REQ-001 is kept as the owner stated it. Built (2026-12-28): the code uses Thievery. See [open-questions.md](../notes/open-questions.md) item 1f.

**Superseded (2026-12-28):** the rule "a character with Pickpocketing level 1 or more can be assigned to Pickpocket" is now expressed as a skill requirement on the mission, a (skill, minimum level) pair; the MOCK value is (Thievery, 1) and the owner decides the real skill. See "Mission requirements, assignment, timer and outcomes" below.

Mission attempts and successes feed character levels ([character-progression.md](character-progression.md)); how a mission succeeds is undecided.

## Owner Statement: districts, intel and control (2026-12-25, verbatim)

> You have a level of intel and control in the different city districts that allow for more actions. You can pickpocket in the market with no infiltration or control, but you need a high level of control to do a shakedown of the merchants. Higher control and intel gives better chances of success as well. Higher intel gives you better chance to detect competitors' missions as well.

> Your organization has an infamy level, which makes missions harder and directs authorities to you more often. (see [infamy.md](infamy.md))

## Owner Statement: missions (2026-12-25, verbatim, name - description)

- Gather Intel - Case the district and increase your Intel level.
- Bribe Guards - Increase control by getting local constabulary on your side.
- Pickpocket - Steal smaller amounts of money from strangers.
- Burglary - Steal a larger amount of money and items from a rich home.
- Heist - Steal a significant item from a museum or important place.
- Blackmail - Increase control or get money in areas with very high intel.
- Make Contact with Supplier - Allow smuggling of certain contraband items.
- Purchase Contraband - Exchange money for contraband items.
- Smuggle Contraband - Get some contraband items.
- Fence Items - Sell items discreetly.
- Shakedown - Collect money from local merchants etc.
- Root Out Enemy Holding - Attempt to remove an enemy's holding from a district.
- Patrol - Increase chances of detecting enemy missions, increase control.
- Call in Hit - Eliminate an enemy agent.
- Assassinate Official - Increase control? (the question mark is the owner's own; open question)
- Scry - Use magic to find something or just increase Intel.
- Tail Agent - Get notified when missions start or agents move.

## Owner Statement: assigning characters, timer and outcomes (2026-12-28, verbatim)

> "Missions are selected from the main screen by choosing a district and then choosing an available mission. You would then be prompted to assign characters to the mission. Different missions have different requirements regarding character assignments (lvl 2 lockpicking or better for example). Missions can require multiple skills and those different skills can be covered by multiple characters. For example, a bank heist might need level 2 lockpicking, level 1 intimidation. A single character could maybe provide both, or two characters could each provide 1 skill. Skill levels are not cumulative - two characters with lvl 1 lockpicking are not the same as 1 character with lvl 2."

> "One the characters [sic] are chosen for the mission, it can be started. Each mission has a time to complete as the game clock ticks. Assigned characters are set as busy for the duration of the mission and can't be used elsewhere. Once the timer completes, the mission will have a randomized chance for success. On success, rewards may be obtained (money from a bank heist for example). On failure, negative consequences are randomly applied like imprisoned or wounded characters or decreased control in the area."

(Typo in the owner's text: "One the characters" means "Once the characters"; quoted as written, marked [sic].)

Earlier owner statements still apply: higher control and intel give better chances of success; extra characters may be added to some missions to improve success rate or yield; some missions are single agent, others need a team; missions are gated by district intel and control; infamy makes missions harder.

## Mission requirements, assignment, timer and outcomes

Each point is marked **owner-stated** (from the statement above) or **TBD** (not stated; never invent). **MOCK** values may exist in data files for building, and are not rules.

| Topic | What is recorded | Marking |
|---|---|---|
| Selecting | A mission is selected from the main screen: choose a district, then choose an available mission; the player is then prompted to assign characters. | owner-stated |
| Requirements | Each mission has requirements about character assignments, as a list of (skill, minimum level) pairs. Example from the owner: "lvl 2 lockpicking or better". A mission may require several skills. | owner-stated; the list-of-pairs form is chosen, owner may change |
| Per-mission requirements | Which skills and levels each mission needs. The bank heist (level 2 lockpicking, level 1 intimidation) is the owner's **example only**, not a rule for the Heist mission. | TBD (MOCK values only, e.g. Pickpocket = Thievery 1) |
| Coverage | Different skills may be covered by different characters. One character may provide several skills, or two characters may each provide one. A requirement is covered when one assigned character holds that skill at the minimum level or higher. Skill levels are **not cumulative**: two characters with level 1 lockpicking do not equal one with level 2. | owner-stated (REQ-012) |
| Starting | Once the characters are chosen, the mission can be started. Reading: the mission can be started only when every skill requirement is covered (REQ-014). | owner-stated; "only when" is a reading of "once chosen" plus the requirements |
| Busy characters | Assigned characters are set as busy for the duration of the mission and cannot be used elsewhere (REQ-013). | owner-stated |
| Timer | Each mission has a time to complete as the game clock ticks. Durations count in game days ([game-clock.md](game-clock.md)). | owner-stated; how long each mission takes is TBD (MOCK values: 10 to 30 game days, see "Owner Statement: mission length") |
| Success roll | When the timer completes, the mission has a randomized chance for success. Owner 2026-12-30: 50% generally, Gather Intel 80%, +20% per required-skill level above the minimum, +20% per optional skill covered, up to 3 extra characters at +10%, +5%, +5% ([mission-resolution.md](mission-resolution.md)). Earlier statements (higher control and intel help, infamy hurts) are not in that formula. | roll and the formula terms: owner-stated (REQ-027 to REQ-032); adding points, the clamp to 0 to 100 and the best-character reading are chosen, owner may change; control, intel and infamy effects on the chance: open question |
| Rewards | On success, rewards may be obtained (money from a bank heist, for example). | owner-stated; amounts and kinds TBD |
| Failure consequences | On failure, negative consequences are randomly applied, like imprisoned or wounded characters or decreased control in the area. Owner 2026-12-30: a random outcome of Clean Getaway, Close Call, Fight Broke Out, Character Captured, Character Wounded, Character Killed, by a per-mission percentage band with the most severe closest to 0%; a Safehouse in the district adds 20% to the score ([mission-resolution.md](mission-resolution.md)). | owner-stated (REQ-033 to REQ-035); the effect of each outcome, the score roll and every band number are chosen or MOCK, owner may change; how long imprisonment or wounds last, how imprisoned characters are freed and how much control is lost are TBD |
| Character status | Busy, imprisoned and wounded are character statuses (names chosen, owner may change; see [data-model.md](../design/data-model.md)). | busy owner-stated; imprisoned and wounded named by the owner as failure examples |

Not stated, TBD: whether extra characters raise yield (owner 2026-12-30: they raise the chance, +10%, +5%, +5%); whether control and intel gate mission availability numerically (the earlier statement says missions are gated by district intel and control, with no numbers); what a mission attempt counts as for the progression counts ([character-progression.md](character-progression.md)).

## Owner Statement: mission length (2026-12-29, verbatim)

> "Mission times are fine in days, though the current mock data is a bit quick. Most missions should be around 20 or 30 days."

Reading: durations stay in game days; the earlier MOCK values (2 to 12 days) were too short. The MOCK durations were lengthened to 10 to 30 game days. At one real second per game day (owner-stated, [game-clock.md](game-clock.md)) that is 10 to 30 real seconds at 1x; most missions are 20 or 30. Which missions are longer or shorter in the real game is not decided.

MOCK durations (chosen, owner may change):

| Mission | Game days | Real seconds at 1x | Why (chosen, owner may change) |
|---|---|---|---|
| Pickpocket | 10 | 10 | Short mission (owner example) |
| Scry | 10 | 10 | Short mission (owner example) |
| Gather Intel | 10 (was 15; MOCK, shortened 2026-12-30 so rivals reach intel 5 in a playable time, see [rival-ai.md](rival-ai.md) "MOCK data tuned") | 10 | Short mission (owner example) |
| Bribe Guards | 20 | 20 | Most missions |
| Burglary | 20 | 20 | Most missions |
| Blackmail | 20 | 20 | Most missions |
| Make Contact with Supplier | 20 | 20 | Most missions |
| Purchase Contraband | 20 | 20 | Most missions |
| Fence Items | 20 | 20 | Most missions |
| Shakedown | 20 | 20 | Most missions |
| Patrol | 20 | 20 | Most missions |
| Tail Agent | 20 | 20 | Most missions |
| Smuggle Contraband | 30 | 30 | Long mission |
| Heist | 30 | 30 | Long mission (owner example) |
| Assassinate Official | 30 | 30 | Long mission (owner example) |
| Root Out Enemy Holding | 30 | 30 | Long mission (owner example) |
| Call in Hit | 30 | 30 | Long mission |

All values are MOCK in `src/AdventurersGuild.Core/Data/mock_missions.json`, chosen by a worker, owner may change. 2x speed halves the real seconds. Recovery times (MOCK settings, kept proportionate to the longer missions, about five times the old values): wounded 30 game days (was 6), imprisoned 50 game days (was 10). The calendar months are 28 to 31 game days, so one mission now takes about one month; monthly pay arrives after roughly one mission per character (see [monthly-cycle.md](monthly-cycle.md), [open-questions.md](../notes/open-questions.md) item 1k). No rule changed: the MOCK start wound of Jory (24 days, `MockData.StartWoundedDays`) was left as it was.

## Owner Statement: the constabulary (2026-12-30)

Owner statement (2026-12-30): the constabulary works like a rival guild but without territory and takes actions such as stepping up patrols and rooting out your holdings; recorded verbatim in [constabulary.md](constabulary.md). Not built. How Bribe Guards, Patrol and Root Out Enemy Holding relate to it is not stated (implied, owner to confirm).

## Owner Statement: team size (2026-12-25, verbatim)

> Some missions are a single agent. Others require a team. You can put additional characters on some missions to improve success rate or yield.

Which missions are single-agent, which need a team, which accept extra characters, and the size or effect: TBD (not stated by the owner).

## Owner Statement: only the missions allowed for the district (2026-12-30, verbatim)

> "Don't show all missions for all districts - only the ones allowed for the district."

Built 2026-12-30. A district's action pane lists only the missions whose district types include the district's type, plus the missions that can run anywhere. A mission that is allowed in the district but not yet unlocked (control, intel or a prerequisite is missing) is still listed, greyed out with the reason (chosen, owner may change); a mission the district's type does not allow is not listed at all. The same list is the only mission picker in the game (the map's action pane); `MissionRunner` and the assignment dialog still refuse a mission in a district of the wrong type as a second line of defence.

### Which missions run in which district type

Owner-stated rows are marked **owner**; everything else is **chosen, owner may change** and MOCK. The data is `districtTypes` in `src/AdventurersGuild.Core/Data/mock_missions.json` (an empty list means anywhere); the district types are in `game/data/district_types.json`.

| Mission | Listed in districts of type | Source |
|---|---|---|
| Gather Intel | anywhere | **owner** ("missions that can be run anywhere, like patrol, gather intel, or bribe guards") |
| Patrol | anywhere | **owner** (same sentence) |
| Bribe Guards | anywhere | **owner** (same sentence) |
| Scry | Academy and Temple districts only (by district id, not by type) | **owner** (2026-12-30: "Scry is only academy and temple district."; supersedes the earlier chosen "anywhere") |
| Root Out Enemy Holding | anywhere | chosen |
| Call in Hit | anywhere | chosen |
| Tail Agent | anywhere | chosen |
| Pickpocket | Market, BlackMarket, Slums, Inns, Park, Temple, Gate, Docks | **owner**: Market (2026-12-25), Slums (pickpocket allowed, "no special missions"), gates "similar to docks"; the other types chosen |
| Shakedown | Market, Craft, Inns, Docks, Warehouses | **owner**: Market (2026-12-25); the other types chosen |
| Make Contact with Supplier | Docks, Gate, Coast | **owner**: Docks (2026-12-29) and gates ("missions similar to docks"); Coast chosen |
| Smuggle Contraband | Docks, Gate, Coast | **owner**: Docks (2026-12-29) and gates; Coast chosen |
| Purchase Contraband | BlackMarket, Docks, Gate, Coast | chosen |
| Fence Items | BlackMarket, Slums | chosen |
| Burglary | Noble, Residential | chosen |
| Heist | Museum, Noble, Civic, Temple, Academy | chosen |
| Blackmail | Noble, Civic, Market, Temple, Academy, Military | chosen |
| Assassinate Official | Noble, Civic | chosen |

Added 2026-12-30 (owner): Scry is listed only in the districts Academy and Temple; Establish Storehouse only in Warehouse, Docks, Marina, Smugglers' Shore and Off Market; Establish Safehouse in every district except Citadel, Ironhold and Old Guard (32 of 35). These missions are listed by district id, not by type; see [section-types-and-yields.md](section-types-and-yields.md). Docs ahead of code: the table rows above for the other missions are as built.

Consequences (all derived from the table, before the 2026-12-30 owner statement): every district type lists at least Gather Intel, Patrol and Bribe Guards. A Residential district does not list Smuggle Contraband. A Slums district lists Pickpocket, Fence Items and the anywhere missions and nothing else. Docks list Make Contact with Supplier and Smuggle Contraband (Smuggle is greyed until the supplier-contact chain exists). A Market lists Pickpocket, Shakedown and Blackmail plus the anywhere missions. Slums "no special missions" (owner) is read as: none of the docks-style or noble missions; Fence Items is a chosen addition the owner may remove.

The owner's Docks chain (Make Contact first, then Smuggle, the item coming from a contact, one or two agents) is **not built here**; it is the next card ([open-questions.md](../notes/open-questions.md) item 1l). Smuggle Contraband stays always locked with "Needs a supplier contact".

## Owner Statement: success chance, failure outcomes, Scry and the Establish missions (2026-12-30, verbatim)

Quoted exactly as written, typos included ("impoves", and the double space after "If it fails,"). Full rules, formula, worked examples, failure bands and outcome effects: [mission-resolution.md](mission-resolution.md).

> "Missions should have a 50% chance of success generally. Gather Intel should be 80%. Levels of required skills above what is specified improve chances by 20% per level. Missions can have optional skills specified too. Covering those skills improves by 20%. 3 arbitrary extra characters can also be added regardless of skills. The first additional character on the mission improves chances by 10%. Second and third impoves by 5%."

> "If a mission succeeds, apply the success effects. If it fails,  pick a random outcome from:
> Clean Getaway
> Close Call
> Fight Broke Out
> Character Captured
> Character Wounded
> Character Killed"

> "Each mission has different chances of getting the various failure effects and not all missions have all effects. The effects should be associated with the mission with a percentage band with most severe closest to 0%. Having a Safehouse in the district of the mission adds 20% to your score when determining negative effects."

> "All failures other than clean Getaway add 1 to infamy."

> "Scry is only academy and temple district."

> "Add "Establish Storehouse" mission to warehouse, docks, Marina, smugglers' Shore, and off market. This costs 50 gold and on success puts a Storehouse holding on the district."

> "Add "Establish Safehouse" mission to all districts except citadel, ironhold and old guard. This costs 50 gold and on success puts a Safehouse holding in the district."

Facts (a summary of the quotes, not extra rules): base chance 50%, Gather Intel 80%; +20% per required-skill level above the minimum; +20% per optional skill covered; up to 3 extra characters whatever their skills, +10%, +5%, +5%; success applies the success effects; failure picks one of six outcomes (Clean Getaway, Close Call, Fight Broke Out, Character Captured, Character Wounded, Character Killed) by a per-mission percentage band, most severe closest to 0%, not every mission having every outcome; a Safehouse in the mission's district adds 20% to the score for negative effects; Scry only in the Academy and Temple districts; Establish Storehouse (Warehouse, Docks, Marina, Smugglers' Shore, Off Market) and Establish Safehouse (every district except Citadel, Ironhold and Old Guard) cost 50 gold and on success put a holding in the district.

Interpretations, all **chosen, owner may change** (detail and arithmetic in [mission-resolution.md](mission-resolution.md)); none is an owner statement:

- The chances are percentage points added together: base 50 (Gather Intel 80, the Establish missions 50); for each required skill, +20 per level the best assigned character holds above the required minimum (levels run 0 to 3); each optional skill covered by any assigned character at level 1 or more gives a flat +20 (not per level).
- A mission needs `teamMin` characters; each assigned character beyond that is an extra; at most 3 extras (the largest team is `teamMin` + 3, `teamMax` becomes `teamMin` + 3 by rule); first extra +10, second +5, third +5; extras count whatever their skills.
- The result is clamped to 0 to 100. The owner stated no cap; the clamp is a choice. This formula REPLACES the old MOCK chance, the MOCK cap 0.95 and the MOCK extra-agent bonus.
- Control and intel improving the chance and infamy making missions harder (earlier owner statements) are NOT in the owner's formula; they are not implemented in it and no term is added. Open question ([open-questions.md](../notes/open-questions.md) item 1n).
- On failure, roll a score 0 to 100 (uniform, seeded); a Safehouse in the district adds 20 to it (capped at 100); the outcome is the band of the mission's ordered band table that contains the score; severity order Killed, Captured, Wounded, Fight Broke Out, Close Call, Clean Getaway; a mission lists only the outcomes it can have; bands cover 0 to 100; the band numbers are MOCK.
- Outcome effects: Clean Getaway none; Close Call a message only; Fight Broke Out the district loses control (existing MOCK loss); Captured one random participant Imprisoned; Wounded one random participant Wounded; Killed one random participant removed from the roster permanently. Success effects: only those that already exist (MOCK reward gold, Gather Intel +1 intel, level progress, a holding for the Establish missions).
- Establish cost 50 gold charged at Start, not refunded on failure, Start disabled with "Not enough gold (need 50)"; one Storehouse and one Safehouse per district at most, then listed greyed "Already established"; needs control of the district (owner 2026-12-30: "You must have control over a district to be able to establish Storehouse or Safehouse"; locked "Need control of this district" otherwise, replacing the earlier chosen "whoever controls it", see [mission-resolution.md](mission-resolution.md)); MOCK requirements Persuasion 1 (Storehouse) and Streetwise 1 (Safehouse), team 1, 20 days.
- Infamy: every failed mission whose outcome is not Clean Getaway adds exactly 1 infamy, once per failed mission (not per affected character); successes add 0; infamy is capped at 10 (owner: "Infamy cap at 10."); no other effect of infamy is defined, so none is built ([infamy.md](infamy.md); open question: what infamy does).
- Scry in the Academy and Temple only supersedes the earlier chosen rule that Scry is offered everywhere.

## Control gained on success (specified 2026-12-30; MOCK, chosen, owner may change; docs ahead of code)

The owner said Bribe Guards, Patrol, Blackmail and Assassinate Official increase control (Assassinate Official with the owner's own question mark) and gave no amounts. So that the control contest and the rival income strategy ([rival-ai.md](rival-ai.md)) can work, each of these missions adds control for the mission's guild in the mission's district on SUCCESS, by a MOCK amount in `mock_missions.json`:

| Mission | Control gained on success (MOCK) |
|---|---|
| Bribe Guards | +10 |
| Patrol | +5 |
| Blackmail | +10 |
| Assassinate Official | +10 |

The gain is taken from the other guilds' control in that district (highest first, floor 0), so the total never exceeds 100 ([city-map.md](city-map.md)). A failed mission gains nothing. Fight Broke Out still lowers the mission guild's control. The same rules apply to the player and to rival guilds. Whether Assassinate Official really raises control stays an open question (the owner's question mark).

## Root Out Enemy Holding and Call in Hit: effects (2026-12-30, later; chosen, owner may change; BUILT as Core logic 2026-12-30, card 2 of 4, see [mission-resolution.md](mission-resolution.md) "Targets and elimination effects"; the rival planner does not start them yet)

Owner statements (above, verbatim): Root Out Enemy Holding, "Attempt to remove an enemy's holding from a district." Call in Hit, "Eliminate an enemy agent." The owner also said (2026-12-30, later, [victory-and-rivals.md](victory-and-rivals.md)): "Add the win condition for only 1 guild standing." The effects below are interpretations, **chosen, owner may change; none is an owner statement**. They hold for the player and for rivals alike; teams, skills, durations, chances and other numbers stay MOCK.

- **Root Out Enemy Holding.** The mission targets ONE holding of another guild in the mission's district. On SUCCESS that holding is destroyed: removed from its guild (a Headquarters can be destroyed too; the Holdings screen of its guild loses it). On failure the usual outcomes apply. A guild left with no holdings is eliminated ([victory-and-rivals.md](victory-and-rivals.md)). (Update 2026-12-30: valid targets are listed only at intel 5 in the district, see the next two bullets and [intel-levels.md](intel-levels.md).)
- ~~**Call in Hit.** The mission targets ONE other guild that has a presence in the mission's district (it holds control there or has a holding there) and, on SUCCESS, kills one random character of that guild: the character is removed for good (the "Character Killed" effect, [mission-resolution.md](mission-resolution.md)). A guild left with no characters is eliminated.~~ **Superseded 2026-12-30 (docs only): Call in Hit targets ONE enemy CHARACTER located in the mission's district, listed only at intel 5 there (locked "Need intel 5 here"); on SUCCESS the character is removed for good (leaves their guild; a guild left with no characters is eliminated). See [intel-levels.md](intel-levels.md) interpretation 9 and "Owner Statement: intel levels, character location and notices" above.**
- ~~**Intel needed.** A guild can target a holding or a guild only where its own intel in the district is 1 or more (it then knows the holdings there). Without intel the mission is listed locked "Need intel here" (the same lock style as other locked missions). Rivals follow the same rule with their own intel ([rival-ai.md](rival-ai.md) interpretation 32).~~ **Superseded 2026-12-30 (docs only): Root Out Enemy Holding and Call in Hit need intel 5 in the district to list their targets (holdings; characters located there), otherwise they are locked "Need intel 5 here"; intel 1 no longer reveals holdings. Rivals follow the same rule with their own intel.**
- **Rivals use them.** The Domination strategy ([rival-ai.md](rival-ai.md) interpretation 34) sends rivals on both missions against any other guild, the player included.
- Open: which holding or guild the player picks (a choice in the assignment dialog is chosen but not designed), whether the target is warned, whether holdings are visible to enemies, balance: [open-questions.md](../notes/open-questions.md) item 1p.

### The target picker and result cards (card 4 of 4, 2026-12-30; BUILT in the UI, headless tested, **not tested on a device**; all chosen, owner may change)

Owner statements that apply (verbatim): Root Out Enemy Holding "Attempt to remove an enemy's holding from a district"; Call in Hit "Eliminate an enemy agent"; and the three of 2026-12-30: "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out".

- **Picker (mission dialog).** Root Out Enemy Holding lists the enemy holdings in the district, one row each (guild colour swatch, guild name, holding kind); Call in Hit lists the enemy characters located in the district (portrait, name, guild and colour). Only what the intel-5 view shows is listed (`MissionTargets.Valid`). One target: preselected. Several: none preselected and Start says "Choose a target". None: the mission is listed locked in the action pane, "Need intel 5 here" below intel 5 or "No target here". The chance line and the requirement and optional checklists are unchanged. (The first card text said "choose a guild" for Call in Hit and "Need intel here"; the intel levels statement superseded both, [intel-levels.md](intel-levels.md).)
- **Result card.** On success the card adds the effect: "Safehouse of the Crimson Hand destroyed", "A Silver Serpents agent was eliminated", "The Iron Syndicate has fallen" when it ended a guild ("The target was already gone" when it was gone by then). Only the player's own missions have a result card, so nothing a rival does to another rival is ever reported.
- **Loss card.** When a rival's mission destroys one of the player's holdings or kills one of the player's characters a stone card says "Your Safehouse in Docks was destroyed" or "Mara was killed by Crimson Hand". The owner has not asked for notifications; chosen, owner may change. See [victory-and-rivals.md](victory-and-rivals.md).

## Owner Statement: intel levels, character location and notices (2026-12-30, verbatim)

> "Intel level 1: Who has control of a district
> 2: get notifications when a rival operation happens there but not what or who
> 3: notifications when a rival operation happens and what it is but not who
> 4: notifications of rival missions what and who
> 5: all rival missions plus rival holdings and characters in the district"

> "Characters have to be in a district. They start in your HQ district. They move to a district when sent on a mission there and stay until the next mission."

Later the same day:

> "I would rather the notice come at completion. You always get a message if it fails too (who and what)"

All readings are chosen, owner may change, and are in [intel-levels.md](intel-levels.md): a rival operation notice is raised when the mission COMPLETES, for each other guild with intel 2 or more in the district at that moment (level 2 the district only, 3 adds the mission, 4 adds the guild, 5 adds the pane with holdings, characters and running missions); a FAILED rival mission notifies every other guild with who, what and where whatever its intel (even 0), without naming the outcome; nothing is raised at the start; a character moves to the mission's district when the mission starts (no travel time) and stays after it ends. **Built as Core logic 2026-12-30** (see "Built: Core logic" in [intel-levels.md](intel-levels.md)): the notices, the Events log, character locations, and the level 5 targets (Root Out lists holdings, Call in Hit one enemy character located in the district; locked "Need intel 5 here" below 5, "No target here" when none is seen). The UI for them is not built. Open: [open-questions.md](../notes/open-questions.md) item 1q.

## Experience from missions (2027-01-01, built)

A successful mission gives experience points to the characters that took part: the mission's points (from its REQUIRED skills and required team size only) divided equally among everyone sent, extras included, rounded up to hundredths. Failure gives none. The mission dialog shows the value as `XP value: N (shared among the team)` (`XpValueLabel`); the result card lists each share. Owner statements verbatim, the formula, the table of every mission's value and the worked examples: [mission-resolution.md](mission-resolution.md) "Experience points of each mission", [character-progression.md](character-progression.md). Extra characters (up to 3 beyond the team size) still raise the success chance but add no points, so they dilute the split (owner's intent).

## Requirements Satisfied

REQ-059 to REQ-062 (experience points, level-up fee), REQ-001, REQ-002, REQ-003, REQ-012, REQ-013, REQ-014, REQ-022 (Gather Intel raises intel), REQ-050 to REQ-052 (intel levels, character location; [intel-levels.md](intel-levels.md)), REQ-027 to REQ-039 (success chance, infamy on failure, failure outcomes, Scry and Establish districts; [mission-resolution.md](mission-resolution.md))

## Behaviour

Only what the owner stated:

- Actions are unlocked by the guild's intel level and control level in a district. Examples: Pickpocket in the market needs no minimum control; Shakedown needs a high level of control.
- Higher control and higher intel give a better chance of success. Higher intel also gives a better chance to detect competitors' missions.
- Infamy makes missions harder (see [infamy.md](infamy.md)).
- Extra characters on some missions improve success rate or yield.

Built 2026-12-29 (chosen, owner may change; see [new-game.md](new-game.md)):

- A successful **Gather Intel** mission raises the player's intel in that district by 1, capped at the MOCK pip count (6); no other mission changes intel yet (owner: "Case the district and increase your Intel level"). A failed Gather Intel changes no intel. **Cap superseded 2026-12-30 (docs only): the cap is 5, not the MOCK pip count 6 ([intel-levels.md](intel-levels.md)).**
- The missions a district lists are derived from the mission catalogue for any district, not hand-written per district: every mission whose district types allow the district's type, locked until the player's control and intel there meet the MOCK minimums in `mock_missions.json` (`minControl`, `minIntel`) or always locked with a MOCK reason (`lockedReason`). Every district lists Gather Intel with no minimum. Since 2026-12-30 most missions carry a district type list and are no longer listed everywhere (see "Which missions run in which district type" above).

### Mission table

"Skill(s) / district / gate" is TBD unless the owner said. The owner wrote "infiltration" in the pickpocket sentence; whether that means intel is an open question, so no intel gate is assigned to any mission here. "Team size" and "Extra characters allowed" are TBD for every mission.

| Mission | Owner description | Skill(s) / district / gate | Team size | Extra characters allowed |
|---|---|---|---|---|
| Gather Intel | Case the district and increase your Intel level. | TBD | TBD | TBD |
| Bribe Guards | Increase control by getting local constabulary on your side. | TBD | TBD | TBD |
| Pickpocket | Steal smaller amounts of money from strangers. | Skill requirement (Thievery, 1) (MOCK; replaces the owner's Pickpocketing, owner decides the real skill); market; no control needed (owner) | TBD | TBD |
| Burglary | Steal a larger amount of money and items from a rich home. | TBD | TBD | TBD |
| Heist | Steal a significant item from a museum or important place. | TBD | TBD | TBD |
| Blackmail | Increase control or get money in areas with very high intel. | Areas with very high intel (owner); value TBD | TBD | TBD |
| Make Contact with Supplier | Allow smuggling of certain contraband items. | TBD | TBD | TBD |
| Purchase Contraband | Exchange money for contraband items. | TBD | TBD | TBD |
| Smuggle Contraband | Get some contraband items. | TBD | TBD | TBD |
| Fence Items | Sell items discreetly. | TBD | TBD | TBD |
| Shakedown | Collect money from local merchants etc. | High level of control (owner); value TBD | TBD | TBD |
| Root Out Enemy Holding | Attempt to remove an enemy's holding from a district. | TBD | TBD | TBD |
| Patrol | Increase chances of detecting enemy missions, increase control. | TBD | TBD | TBD |
| Call in Hit | Eliminate an enemy agent. | TBD | TBD | TBD |
| Assassinate Official | Increase control? (owner's own question mark: open question) | TBD | TBD | TBD |
| Scry | Use magic to find something or just increase Intel. | Academy and Temple districts only (owner, 2026-12-30); skill TBD (MOCK Arcane Spellcasting 1) | TBD | up to 3 extras (owner 2026-12-30, all missions) |
| Tail Agent | Get notified when missions start or agents move. | TBD | TBD | TBD |
| Establish Storehouse (owner 2026-12-30, new) | Puts a Storehouse holding on the district on success. | Warehouse, Docks, Marina, Smugglers' Shore, Off Market; cost 50 gold (owner); needs control of the district (owner 2026-12-30); MOCK Persuasion 1, 20 days (chosen) | 1 (MOCK, chosen) | up to 3 extras (owner) |
| Establish Safehouse (owner 2026-12-30, new) | Puts a Safehouse holding in the district on success. | All districts except Citadel, Ironhold and Old Guard; cost 50 gold (owner); needs control of the district (owner 2026-12-30); MOCK Streetwise 1, 20 days (chosen) | 1 (MOCK, chosen) | up to 3 extras (owner) |

Numbers, thresholds, durations, costs, risk and outcomes: TBD.

### The stealthy flag of each mission (BUILT 2027-01-02; chosen, owner may change)

Owner, 2027-01-02, verbatim: "Infamy makes stealthy missions harder. Intel makes them easier." (recorded in [infamy.md](infamy.md), [intel-levels.md](intel-levels.md) and [mission-resolution.md](mission-resolution.md); REQ-064). The owner did not say which missions are stealthy; the list below is **chosen, owner may change**: the covert missions are stealthy, the open combat and public ones are not. The flag is the field `stealthy` of each mission in `mock_missions.json`; the loader **requires** it on every mission (true or false), so a new mission cannot be added without deciding it. A stealthy mission takes the infamy and intel terms of the success chance (-2 per infamy point, +4 per intel level in the district, MOCK); any other mission takes neither.

| Mission | `stealthy` | Reading |
|---|---|---|
| Gather Intel | true | Casing a district quietly |
| Pickpocket | true | Theft from strangers |
| Burglary | true | Theft from a home |
| Heist | true | Theft from a guarded place |
| Blackmail | true | Secret leverage |
| Make Contact with Supplier | true | A covert contact |
| Purchase Contraband | true | Illegal trade |
| Smuggle Contraband | true | Illegal trade |
| Tail Agent | true | Following someone unseen |
| Call in Hit | true | A killing |
| Assassinate Official | true | A killing |
| Bribe Guards | false | Public dealing with the constabulary |
| Fence Items | false | Selling, a public trade |
| Shakedown | false | Open intimidation of merchants |
| Root Out Enemy Holding | false | Open attack |
| Patrol | false | Public, uniformed work |
| Scry | false | Magic, not secrecy |
| Establish Storehouse | false | Building, a public act |
| Establish Safehouse | false | Building, a public act |
| Bribe Officials | false | Public dealing with officials (chosen) |
| Launder the Evidence | false | Paperwork and bought silence, not sneaking (chosen, card) |
| Loosen Tongues | true | Quiet talk in an inn |
| Broker a Stolen-Goods Auction | false | A sale, like Fence Items |
| Raid a Shipment | true | Theft from a guarded place |
| Hide Loot in the Kilns | true | Hiding goods |
| Rob a Merchant Prince | true | Theft from a home |
| Learn the Confessional | true | Secret leverage |
| Rob the Collection Plate | true | Theft from strangers |
| Steal a Rare Tome | true | Theft from a guarded place |
| Steal Archive Records | true | Theft from a guarded place |
| Jailbreak | true | A covert rescue |
| Steal the Armoury Keys | true | Theft from a guarded place |
| Explore the Tunnels | true | Moving unseen |

The two infamy missions and the twelve district missions below set their flag like the rows above: 22 stealthy missions in all (the chosen 11 and 11 district missions), 11 not (the 8 above and Bribe Officials, Launder the Evidence, Broker a Stolen-Goods Auction). The loader still refuses a row without the field.

### Unique district missions, Bribe Officials and Launder the Evidence (BUILT 2027-01-02, card 4 of 7; chosen, owner may change; every number MOCK)

Owner statements, verbatim ([district-rewards.md](district-rewards.md), [infamy.md](infamy.md)):

> "Lowering infamy is done by bribing officials in administrative districts. Need control to do that."

> "Washer reward lowering infamy is good too"

> "These suggestions are accepted."

The accepted district reward proposal gave each district a mission name and an effect. They are in `mock_missions.json` now: 14 missions, each offered **only in its district (`districtIds`, no `districtTypes`)**, base chance 50 (owner), the usual failure bands, durations 15 to 30 days, team 1 to 3 (`teamMin`; up to 3 extras as for every mission). Skills, durations, costs and gold are MOCK, chosen by the build card. Items are not built yet (card 5 of 7), so the item parts of the proposal (Raid a Shipment, Rob a Merchant Prince, Steal a Rare Tome, the auction's sale) are **gold or XP only for now**.

The table as built (printed by the test `TheMissionTable_IsPrinted_AndEveryRowFollowsTheCardsRanges`; bands are in [mission-resolution.md](mission-resolution.md), XP values there too):

| Mission | District (id) | Requires | Team | Days | Cost | Gold (`rewardGold`, before the type multiplier) | Success effect | Hold needed |
|---|---|---|---|---|---|---|---|---|
| **Bribe Officials** | Citadel (`citadel`), Old Guard (`old_guard`) | Persuasion 1 (optional Politics) | 1 | 20 | 40 | 0 | Infamy -1 (floor 0) | yes |
| **Launder the Evidence** | Washer District (`washer_district`) | Streetwise 1 (optional Deception) | 1 | 20 | 20 | 0 | Infamy -1 (floor 0) | yes |
| Loosen Tongues | Traveller's Hearth (`travellers_hearth`) | Gather Information 1 (optional Persuasion) | 1 | 15 | 0 | 0 | +1 intel there | no |
| Broker a Stolen-Goods Auction | Off Market (`off_market`) | Persuasion 1 (optional Streetwise) | 1 | 20 | 0 | 120 | gold | no |
| Raid a Shipment | Warehouse (`warehouse`) | Intimidation 1 (optional Stealth, Combat: Melee Weapons) | 2 | 25 | 0 | 180 | gold | no |
| Hide Loot in the Kilns | Potters' Rise (`potters_rise`) | Stealth 1 (optional Streetwise) | 1 | 15 | 0 | 70 | gold (card: "use gold MOCK") | no |
| Rob a Merchant Prince | Pearl (`pearl`) | Stealth 1, Lockpicking 1 (optional Disguise, Acrobatics) | 2 | 30 | 0 | 300 (x2 Noble = 600 in Pearl) | gold, the biggest payout | no |
| Learn the Confessional | Moonstone (`moonstone`) | Religion 1 (optional Disguise, Gather Information) | 1 | 20 | 0 | 100 (x2 Noble) | gold and +1 intel there | no |
| Rob the Collection Plate | Temple (`temple`) | Thievery 1 (optional Disguise) | 1 | 15 | 0 | 80 | gold | no |
| Steal a Rare Tome | Academy (`academy`) | Stealth 1, History 1 (optional Magic Items, Disguise) | 2 | 25 | 0 | 0 | +2 bonus XP points | no |
| Steal Archive Records | Citadel (`citadel`) | Stealth 1, Lockpicking 1 (optional Disguise, Politics) | 2 | 25 | 0 | 0 | +2 intel in one district the player chooses | no |
| Jailbreak | Old Guard (`old_guard`) | Lockpicking 1, Stealth 1 (optional Intimidation, Disguise) | 2 | 30 | 0 | 0 | frees one imprisoned character at once | no (locked "Nobody to free" without a prisoner) |
| Steal the Armoury Keys | Ironhold (`ironhold`) | Thievery 1, Stealth 1 (optional Disguise, Acrobatics) | 2 | 25 | 0 | 200 | gold (card: no new state) | no |
| Explore the Tunnels | Oerwall (`oerwall`) | Traps 1 (optional Tracking, Nature) | 2 | 25 | 0 | 0 | +1 intel in two neighbouring districts | no |

Shakedown already exists for the Market, Artisans, Warehouse and Docks by type and is unchanged.

**Effects vocabulary (data).** A mission row may carry `"effects": [ { "kind", "amount", "count" } ]`. The vocabulary of the card is `gold`, `intelHere`, `intelNeighbours`, `intelChosen`, `freePrisoner`, `infamyDelta`, `bonusXp`, `controlGain`. **`gold` and `controlGain` are the existing fields `rewardGold` and `controlGain`** (built earlier, paid once in the runner's success path, with the type multiplier, control scale and perks); the other six are entries of `effects`, each implemented **once** in `MissionRunner.ApplyEffects` (`bonusXp` in `ExperienceRules.MissionPoints`):

| Kind | Fields | Meaning (chosen readings) |
|---|---|---|
| `intelHere` | amount | +amount intel for the acting guild in the mission's district (cap 5) |
| `intelNeighbours` | count, amount | +amount intel in `count` different neighbouring districts (districts that share a border, see [district-rewards.md](district-rewards.md) card 2), drawn at random among the neighbours still below the cap (fewer when fewer qualify) |
| `intelChosen` | amount | +amount intel in ONE district chosen when the mission **starts**: the player picks it in the dialog (a drop-down of every district, with the intel now; Start says "Choose a district" until then); the rival planner picks a random one below the cap. Start refuses a missing or unknown district, and a mission without the effect refuses one |
| `freePrisoner` | none | frees ONE imprisoned character of the acting guild at once (their status becomes Available): the one with the most days left. Listed locked "Nobody to free" while nobody is imprisoned, Start refuses it, and a success when the prisoner has served the time meanwhile frees nobody |
| `infamyDelta` | amount (negative lowers) | changes the acting guild's infamy, within 0 and 10 |
| `bonusXp` | amount | adds points to the mission's XP, which are split among the participants as usual ([character-progression.md](character-progression.md)) |

A failure gives none of the effects (the usual failure outcomes and infamy apply). The dialog shows the line `On success: infamy -1` (gold and control first: `On success: gold 100, intel +1 here`); only the district missions have such a line. The result card lists `Intel +2 in Market`, `<name> is freed`, `Infamy -1` (or `Infamy is already 0`), `Bonus XP +2 points`.

**Hold rule (Bribe Officials, Launder the Evidence).** Data flag `requiresHold`. Owner: "Need control to do that." The mission is offered only while the acting guild HOLDS the district (control at or above the territory threshold and the highest there, the rule of the perks and of Establish Storehouse and Safehouse); otherwise it is listed locked **"Need control of this district"** and Start refuses it. The hold is checked when the mission starts, not again when it ends (chosen). Gold is charged at start, not refunded on failure (chosen, as for Establish). For Launder the Evidence the hold rule is chosen by analogy (the owner's words were about bribing).

**Rivals** play the same missions through the same code and the same effects. The rival planner treats most of them as ordinary filler (legal missions in known districts, gold missions first); the two infamy missions are never filler. **Planner hook (chosen, owner may change; MOCK in `rival_settings.json`):** a rival with infamy at least `lowerInfamyAt` (3) and the gold for the mission runs Bribe Officials or Launder the Evidence first in its day's plan, before any strategy, in a district it holds and knows; one such mission at a time per guild. Jailbreak is planned only while the rival has a prisoner, Steal Archive Records with a random district.

There is no cap on infamy reductions (for example one per month per guild); it is **not built** (chosen). With a bribe at 40 gold and laundering at 20 gold, infamy may be too cheap to lower: open question for the owner ([open-questions.md](../notes/open-questions.md) item 1r).

Other facts: gold earned by a mission is its `rewardGold` x the district type multiplier (Noble x2, Slums x0.5, others x1) x held-district payout perks. Perks can change a mission's chance, failure score, control gain, XP, duration and recovery times ([district-rewards.md](district-rewards.md) vocabulary). **Stealthy missions** (owner, 2027-01-02: "Infamy makes stealthy missions harder. Intel makes them easier."): see above. Still open: item and contact missions and the rival planner running them (cards 5 to 7).

Built in the UI (playable missions card, 2026-12-28): the assignment dialog (requirement checklist, character rows, Start that shows what is missing), Start through the Core `MissionRunner` on the game clock, Busy characters on the Guild screen, a running-missions row in the map's action pane with progress and game days left, result cards on finish (success or failure, reward, wounded or imprisoned characters, control lost, pending level-ups), wounded and imprisoned status with days left, and district control reflected in the district panel and on the map. UI details are chosen, owner may change: [main-ui.md](main-ui.md) "Mission dialog", [frontend.md](../design/frontend.md) "Mission Dialog". Every number (duration, chance, reward, team size, recovery days, control lost, extra-character bonus) stays MOCK in `src/AdventurersGuild.Core/Data/mock_missions.json`; which missions a district lists and whether they are locked stays MOCK in `game/scripts/mock/MockData.cs`; no rule was added. The pickpocket-only `MissionEligibility` check in Core is no longer used by the UI (the skill requirement on the mission replaced it; the Core class and its tests remain until the owner or a cleanup card removes them).

Built (mission logic card, 2026-12-28): the mission model, coverage, character status and runner as pure Core logic with xUnit tests; ALL numbers are MOCK in `src/AdventurersGuild.Core/Data/mock_missions.json` (durations in game days, chances, rewards, team sizes, failure weights, recovery days, control loss, extra-character bonus: none owner-stated). The UI is wired to it by the playable missions card (see above). See [data-model.md](../design/data-model.md) "Built as Core logic".

## Data

See [data-model.md](../design/data-model.md) ("Missions, active missions and character status").

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers. Full list in [open-questions.md](../notes/open-questions.md):

- Mission resolution and risk: control, intel and infamy effects on the chance (not in the owner's 2026-12-30 formula); the cap on the chance (none stated); the real failure band numbers per mission (MOCK); what Close Call and Fight Broke Out do exactly; who is hit among several participants; Killed-character handling; whether extras raise yield; the Establish questions (cost timing, rival-controlled districts, limits, Storehouse contents). Full list: [open-questions.md](../notes/open-questions.md) item 1n
- Mission duration and relation to the month, and how many missions per month (owner 2026-12-29: most around 20 or 30 days; the per-mission values are MOCK)
- Skill thresholds beyond the example (the stat requirements for skill levels are owner-stated, 10 / 13 / 16; which skills each mission needs is not)
- Pickpocketing versus Thievery (skill conflict above)
- Rewards (amounts and kinds) and the list and likelihood of failure consequences; how long imprisonment or wounds last; how imprisoned characters are freed; how much control is lost
- Per-mission skill requirements (the lockpicking and intimidation heist is the owner's example only)
- Whether extra characters raise yield (the chance bonus is owner-stated, 2026-12-30)
- Whether control and intel gate mission availability numerically
- Game clock speed, month length and month rollover (see [game-clock.md](game-clock.md), [open-questions.md](../notes/open-questions.md) item 1g)
- Numeric rules, including what "high" and "very high" mean
- Per-mission team size and which missions accept extra characters
- Whether Assassinate Official raises control (owner's question mark; the +10 above is a MOCK reading so rivals can use it)
- The real control amounts of the four control missions (the table above is MOCK)
- What Scry needs (a magic skill?)
- How Tail Agent notifies the player
- What contraband items exist and what Make Contact with Supplier unlocks
