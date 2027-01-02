# Mission Resolution

**Status:** Rules built as Core logic (2026-12-30, xUnit tested) and shown in the UI (2026-12-30, headless tested, not tested on a device). Every number except the owner-stated ones is MOCK

## Summary

How a finished mission is resolved: the chance of success, what happens on success, and what happens on failure. The owner's statement of 2026-12-30 is recorded verbatim below. The owner gave a few numbers and rules; the rest is chosen by a worker so the rules can be built and tested, and each choice is marked **chosen, owner may change**. Every concrete band number is **MOCK**. Nothing here adds a mechanic beyond the owner's statement and those labelled choices. The mission list, requirements, assignment and timer are in [missions.md](missions.md); the Establish missions and the holdings they create are in [guild-assets.md](guild-assets.md); the districts where Scry and the Establish missions are offered are in [section-types-and-yields.md](section-types-and-yields.md). Requirements: REQ-027 to REQ-039 in [requirements.md](../spec/requirements.md).

## Owner Statement (2026-12-30, verbatim)

Quoted exactly as written, typos included ("impoves", and the double space after "If it fails,").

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

### Owner statements of 2026-12-30 (later): control to establish and the default district reward (verbatim)

> "You must have control over a district to be able to establish Storehouse or Safehouse"

> "Give districts with no control reward a default 40 gold/ month reward."

The first statement changes the Establish missions (section "Establish Storehouse and Establish Safehouse" below, REQ-055). The second is an income rule ([guild-finances.md](guild-finances.md) interpretation 15, [section-types-and-yields.md](section-types-and-yields.md), REQ-056), recorded here because the same card made both.

### Owner statements of 2027-01-01 recorded with the experience card (verbatim)

> "Default to 2 starting characters - one still has gather info and 160 starting gold."

> "They have roles assigned to them like Fence or Strong-Arm looks like. Remove those. They don't seem to line up with skills or stats."

(Both built by an earlier card: [new-game.md](new-game.md), [characters.md](characters.md).)

### Owner statement of 2027-01-01: experience for successful missions (verbatim; BUILT 2027-01-01)

> "Split experience for successful missions across all characters that took part. If a mission requires 2 skills, it now rewards 2 successes. If it requires skills above level 1, each level rewards an additional point. Each "warm body" extra character required adds a point as well. This is all for just the required items not the optional ones. If a mission requires thievery level 3 and intimidation level 1, it would be 4 points. If a single character covered both skills, they could possibly earn 4 points worth on their own. If you put 4 characters on a patrol, they would each only get 0.25 though."

### Owner statements of 2027-01-01, later (verbatim; BUILT 2027-01-01)

> "Round up instead of down so that if I send 3 characters on patrol 3 times, they all level up."

> "The idea was to dilute the split - otherwise it was way too easy to level people up by throwing them on missions as extra characters."

> "Add a gold charge for leveling up - 20 gold"

### Experience points of each mission (built; chosen readings, owner may change)

The rule is in [character-progression.md](character-progression.md) "Experience points". In short, from the REQUIRED items only: +1 per required skill, +1 per level of a required skill above 1, +1 per required warm body (`max(0, teamMin - distinct required skills)`); a mission with no skill requirements is worth `teamMin`. On **success** the points are split equally among ALL characters sent (required and extra; extras add no points, they dilute), each share rounded UP to hundredths. **A failure gives no experience** (chosen; the attempt still counts). The value is computed from `requirements` and `teamMin` (no new data field): `ExperienceRules.MissionPoints`. Extras never change the value or the success reward, only the split and the success chance.

The XP value of every mission in the MOCK catalogue (printed by the test `EveryMission_XpValue_FromTheData_AndThePrintedTable`, which also asserts each number):

| Mission | Required skills | Team min | XP value |
|---|---|---|---|
| Gather Intel | Gather Information 1+ | 1 | 1 |
| Bribe Guards | Persuasion 1+ | 2 | 2 |
| Pickpocket | Thievery 1+ | 1 | 1 |
| Burglary | Stealth 1+ | 1 | 1 |
| Heist | Lockpicking 2+, Intimidation 1+ | 2 | 3 |
| Blackmail | Deception 1+ | 1 | 1 |
| Make Contact with Supplier | Streetwise 1+ | 1 | 1 |
| Purchase Contraband | none | 1 | 1 |
| Smuggle Contraband | Stealth 1+ | 2 | 2 |
| Fence Items | Persuasion 1+ | 1 | 1 |
| Shakedown | Intimidation 1+ | 1 | 1 |
| Root Out Enemy Holding | Combat: Melee Weapons 1+ | 3 | 3 |
| Patrol | none | 1 | 1 |
| Call in Hit | Combat: Ranged Weapons 1+ | 1 | 1 |
| Assassinate Official | Poisons 1+, Stealth 2+ | 2 | 3 |
| Scry | Arcane Spellcasting 1+ | 1 | 1 |
| Tail Agent | Tracking 1+ | 1 | 1 |
| Establish Storehouse | Persuasion 1+ | 1 | 1 |
| Establish Safehouse | Streetwise 1+ | 1 | 1 |
| Bribe Officials | Persuasion 1+ | 1 | 1 |
| Launder the Evidence | Streetwise 1+ | 1 | 1 |
| Loosen Tongues | Gather Information 1+ | 1 | 1 |
| Broker a Stolen-Goods Auction | Persuasion 1+ | 1 | 1 |
| Raid a Shipment | Intimidation 1+ | 2 | 2 |
| Hide Loot in the Kilns | Stealth 1+ | 1 | 1 |
| Rob a Merchant Prince | Stealth 1+, Lockpicking 1+ | 2 | 2 |
| Learn the Confessional | Religion 1+ | 1 | 1 |
| Rob the Collection Plate | Thievery 1+ | 1 | 1 |
| Steal a Rare Tome | Stealth 1+, History 1+ | 2 | 4 |
| Steal Archive Records | Stealth 1+, Lockpicking 1+ | 2 | 2 |
| Jailbreak | Lockpicking 1+, Stealth 1+ | 2 | 2 |
| Steal the Armoury Keys | Thievery 1+, Stealth 1+ | 2 | 2 |
| Explore the Tunnels | Traps 1+ | 2 | 2 |

The 14 district missions are in the table too (2027-01-02). Steal a Rare Tome is worth 4: 2 required skills plus the `bonusXp` effect of 2 points (the only mission with one). Worked examples: Heist (Lockpicking 2, Intimidation 1, team 2) = 2 skills + 1 level above 1 + 0 warm bodies = 3; two characters get 1.5 each, three get 1 each, four get 0.75 each. Root Out Enemy Holding (one skill, team 3) = 1 + 0 + 2 warm bodies = 3. The owner's Thievery 3 plus Intimidation 1 (team 2) = 4. Patrol with 3 characters: 0.34 each (1/3 rounded up), so three patrols give 1.02 and all three level up.

The result card of a success lists each participant's share (`Mira +0.5 XP`); the mission dialog shows `XP value: 3 (shared among the team)`.

## What is owner-stated and what is chosen

| Point | Marking |
|---|---|
| 50% chance generally; Gather Intel 80% | **owner-stated** (REQ-027, REQ-028) |
| Required skill levels above the specified level: +20% per level | **owner-stated** (REQ-029) |
| Optional skills on missions; covering them gives +20% | **owner-stated** (REQ-030) |
| Up to 3 arbitrary extra characters, regardless of skills; +10% for the first, +5% for the second and third | **owner-stated** (REQ-031, REQ-032) |
| Success applies the success effects; failure picks one of six outcomes | **owner-stated** (REQ-033) |
| Per-mission chances for the outcomes as percentage bands, most severe closest to 0%; not every mission has every outcome | **owner-stated** (REQ-034) |
| A Safehouse in the mission's district adds 20% to the score for negative effects | **owner-stated** (REQ-035) |
| Scry only in the Academy and Temple districts | **owner-stated** (REQ-036) |
| Every failure other than Clean Getaway adds 1 to infamy | **owner-stated** (REQ-039); once per mission and success adds 0 are chosen; the cap at 10 is **owner-stated** (2026-12-30): "Infamy cap at 10." |
| Establish Storehouse and Establish Safehouse: districts, 50 gold, a holding on success | **owner-stated** (REQ-037, REQ-038) |
| Everything in "Interpretations" below | **chosen, owner may change** |
| Every band number, every MOCK requirement | **MOCK** |

## Interpretations (chosen, owner may change)

The owner's sentences leave these open; each reading below is chosen so the rule can be built. None is an owner statement.

1. **Percentages are percentage points added together.** The chance is a sum of points, not a product. (chosen, owner may change)
2. **Base.** 50 for every mission, except Gather Intel at 80. The Establish missions use 50. (The 50 and the 80 are the owner's; that the Establish missions use the general 50 is chosen.) The base is the mission data field `baseChance`.
3. **Required skills.** For each required skill, add 20 for each level the **best assigned character** holds ABOVE the required minimum of that skill. A character with Lockpicking 3 on a Lockpicking 2 requirement gives +20. Skill levels run 0 to 3, so the most one requirement can add is 20 x (3 minus its minimum). Skills are never added across characters (REQ-012 still holds): only the best single character counts per skill. (chosen, owner may change)
4. **Optional skills.** A mission may list optional skills (data field `optionalSkills`). Each optional skill that any assigned character holds at level 1 or more adds a **flat +20**, not per level. (chosen, owner may change)
5. **Extra characters.** A mission needs a team size, the data field `teamMin` (the characters the mission needs). Each assigned character beyond `teamMin` is an **extra**. At most 3 extras, so the largest team is `teamMin` + 3; the data field `teamMax` becomes `teamMin` + 3 by rule. The first extra adds 10, the second 5, the third 5 (so 3 extras add 20). Extras count whatever their skills. (chosen, owner may change)
6. **Clamp.** The result is clamped to 0 to 100. **The owner stated no cap; the clamp is a choice.** Before the infamy term the lowest possible value was the base (50 or 80); a stealthy mission at infamy 10 can now lose up to 20 (30 is the lowest with the shipped data), and the clamp keeps the result a valid percentage for any data. The old MOCK cap of 0.95 (`maxSuccessChance`) and the old MOCK extra-agent bonus (`extraAgentChanceBonus`, 0.05 each) are **replaced** by this formula. (chosen, owner may change)
7. **Control is NOT in this formula; infamy and intel are, for stealthy missions only (owner 2027-01-02).** The owner said earlier (2026-12-25, [missions.md](missions.md)) that higher control and intel improve the chance and that infamy makes missions harder. Control still has no term (open question, [open-questions.md](../notes/open-questions.md) item 1n). On 2027-01-02 the owner said, verbatim: "Infamy makes stealthy missions harder. Intel makes them easier." The readings below are **chosen, owner may change, MOCK**: see "Infamy and intel on stealthy missions" at the end of the formula section.
8. **The roll.** A mission succeeds when a uniform random number in 0 to 100 is below the chance (seeded `Random`, as the existing runner). At 100 it always succeeds; the same roll style as the existing runner. (chosen, owner may change)

### Formula

```
chance = base                                   # 50, Gather Intel 80
       + sum over required skills of 20 x max(0, best assigned level - required minimum)
       + sum over optional skills of 20 if any assigned character has it at level 1 or more
       + extras bonus: 10 (1st extra) + 5 (2nd) + 5 (3rd)     # extras = assigned - teamMin, at most 3
       + perks of held districts                              # see "Perks in the chance" below
       - infamyPerPoint x the acting guild's infamy           # STEALTHY missions only; MOCK 2 per point, 0 to -20
       + intelPerLevel x the acting guild's intel in the district   # STEALTHY missions only; MOCK 4 per level, 0 to +20
chance = clamp(chance, 0, 100)                  # the clamp is a choice
```

### Infamy and intel on stealthy missions (BUILT 2027-01-02; the readings are chosen, owner may change; the amounts are MOCK)

Owner statement (2027-01-02, verbatim):

> "Infamy makes stealthy missions harder. Intel makes them easier."

It is the first defined effect of infamy ("makes missions harder", owner 2026-12-25) and it answers the owner's earlier "Higher control and intel gives better chances of success" for intel, for stealthy missions. It ADDS two terms; the owner's earlier formula (base 50 or 80, +20 per required skill level above the minimum, +20 per optional skill, +10/+5/+5 extras, then perks) is unchanged. REQ-064. Everything below is a **chosen reading** (owner may change; none is an owner statement):

1. **"Stealthy" is a per-mission flag** in `mock_missions.json` (`stealthy: true`; the loader REQUIRES the field on every mission, true or false, and refuses a mission without it, so each later mission must decide). Chosen stealthy set (11): Pickpocket, Burglary, Heist, Blackmail, Make Contact with Supplier, Smuggle Contraband, Purchase Contraband, Tail Agent, Call in Hit, Assassinate Official, Gather Intel. Not stealthy (open combat and public missions, 8): Root Out Enemy Holding, Patrol, Shakedown, Bribe Guards, Fence Items, Establish Storehouse, Establish Safehouse, Scry. The 14 district missions of 2027-01-02 set their own flag (11 stealthy, 3 not: Bribe Officials, Launder the Evidence, Broker a Stolen-Goods Auction), so 22 of the 33 missions are stealthy ([missions.md](missions.md)).
2. **Infamy term: -2 percentage points per point of the acting guild's infamy** (0 to 10, so 0 to -20), stealthy missions only. `settings.infamyPerPoint` in the mission data (MOCK 2).
3. **Intel term: +4 percentage points per level of the acting guild's own intel in the mission's district** (0 to 5, so 0 to +20), stealthy missions only. `settings.intelPerLevel` (MOCK 4). The guild is the one running the mission: the player's or a rival's (rivals get both terms, from their own infamy and their own intel; the player's intel never helps a rival).
4. **Shown in the breakdown and the dialog line** as `Infamy -6 (infamy 3)` and `Intel +8 (level 2)`, after the extras and before the perks, for stealthy missions only and only while the term is not 0 (like the other terms); a non-stealthy mission shows neither. The total stays clamped 0 to 100.
5. **Control is NOT added** (the owner did not say). Open question.
6. **Read at resolution** from the guild's infamy and intel at that moment (not stored), like the perks; the dialog shows the current values before Start.

Infamy and intel worked examples (MOCK numbers; the first column is the chance with the terms at infamy 0 and intel 0, which is the owner's earlier result):

| Mission (MOCK data) | Owner's formula (infamy 0, intel 0) | Infamy | Intel in the district | Terms | Chance |
|---|---|---|---|---|---|
| Pickpocket, Thievery 3 vs 1 | 50 + 40 = 90 | 3 | 2 | -6 + 8 = +2 | **92** |
| Heist, the first example above (raw 105) | 105 | 5 | 3 | -10 + 12 = +2 | raw 107, **100** (clamped) |
| Gather Intel, Gather Information 1 | 80 | 0 | 5 | +20 | raw 100, **100** |
| Gather Intel, Gather Information 1 | 80 | 10 | 0 | -20 | **60** |
| Assassinate Official, Poisons 1, Stealth 3 | 70 | 10 | 0 | -20 | **50** |
| Burglary, no bonus | 50 | 10 | 0 | -20 | **30** (the lowest with the shipped numbers) |
| Burglary, no bonus | 50 | 10 | 5 | -20 + 20 = 0 | **50** |
| Rival, Pickpocket, no bonus | 50 | 6 | 3 | -12 + 12 = 0 | **50** |
| Patrol (not stealthy), no bonus | 50 | 10 | 5 | none | **50** |
| Any mission with base 10 (test data) | 10 | 10 | 0 | -20 | raw -10, **0** (clamped) |

The lower clamp is only reached with data that is not shipped: the lowest shipped base is 50, so infamy 10 leaves 30.

### Worked examples (MOCK mission data, chosen)

The requirements and optional skills below are MOCK (the owner's Heist skills are an example only, [missions.md](missions.md)). The point of each row is the arithmetic.

| Mission (MOCK data) | Base | Required skills: best level vs minimum | Optional covered | Team (teamMin, assigned, extras) | Sum | Chance |
|---|---|---|---|---|---|---|
| Heist: Lockpicking 2, Intimidation 1; optional Stealth | 50 | Lockpicking 3 vs 2 = +20; Intimidation 1 vs 1 = +0 | Stealth covered = +20 | 2, 4, 2 extras = +10 +5 = +15 | 50 + 20 + 20 + 15 = 105 | **100** (clamped from 105) |
| Heist, bare minimum | 50 | Lockpicking 2 vs 2, Intimidation 1 vs 1 = +0 | none = +0 | 2, 2, 0 extras = +0 | 50 | **50** |
| Gather Intel: Gather Information 1 | 80 | 1 vs 1 = +0 | none listed | 1, 1, 0 extras | 80 | **80** |
| Pickpocket: Thievery 1 | 50 | Thievery 3 vs 1 = +40 | none listed | 1, 1, 0 extras | 90 | **90** |
| Assassinate Official: Poisons 1, Stealth 2 | 50 | Poisons 1 vs 1 = +0; Stealth 3 vs 2 = +20 | none listed | 2, 2, 0 extras | 70 | **70** |
| Patrol: no required skills | 50 | none | none listed | 1, 3, 2 extras = +15 | 65 | **65** |
| Root Out Enemy Holding: Combat: Melee Weapons 1 | 50 | 1 vs 1 = +0 | none listed | 3, 6, 3 extras = +20 | 70 | **70** |
| Root Out Enemy Holding, 7 assigned | | | | 3, 7: **refused**, more than 3 extras | | not allowed |
| Establish Storehouse: Persuasion 1 | 50 | Persuasion 2 vs 1 = +20 | none listed | 1, 2, 1 extra = +10 | 80 | **80** |

Reading the first row: Heist base 50, Lockpicking 3 against 2 gives +20, one optional skill covered gives +20, two extras give +10 and +5 = +15; 50 + 20 + 20 + 15 = 105, clamped to 100. The clamp is chosen (owner stated no cap).

## Success

"If a mission succeeds, apply the success effects." The owner did not list the success effects. Chosen, owner may change: **only the effects that already exist per mission, nothing new**: the MOCK reward gold, Gather Intel +1 intel in the district (capped at the pip count), level progress for each participant (attempt and success counted), and, for the two Establish missions, adding a holding to the district. Whether extra characters raise yield (the owner's 2026-12-25 statement) is an open question and the extras raise only the chance here.

## Failure

"If it fails, pick a random outcome from: Clean Getaway, Close Call, Fight Broke Out, Character Captured, Character Wounded, Character Killed." Each mission has its own chances for them, as percentage bands, with the most severe closest to 0%, and not every mission has every outcome. The Safehouse adds 20% to the score.

### The failure score and the bands (chosen, owner may change)

1. When a mission fails, roll a **score** from 0 to 100: a uniform whole number, from the same seeded `Random`.
2. **Safehouse.** If the player has a Safehouse holding in the mission's district, add 20 to the score (percentage points), capped at 100. Adding to the score moves the result away from 0, which is the severe end: a Safehouse makes the bad outcomes less likely. (REQ-035)
3. **Band table.** Each mission has an ordered list of bands from 0 upward, most severe first. The outcomes in order of severity are: **Character Killed, Character Captured, Character Wounded, Fight Broke Out, Close Call, Clean Getaway**. A mission lists only the outcomes it can have, each with an **upper bound** (the highest score that still gives it). The bands cover 0 to 100 with no gap and the last band's upper bound is 100.
4. **The outcome** is the first band whose upper bound is at or above the score. (Score 0 to the first bound is the first band; one above a bound is the next band.)

The band numbers are **MOCK** (the owner gave none). They differ between missions on purpose, so "not all missions have all effects" is visible: the low-risk missions (Gather Intel, Patrol, Pickpocket, Purchase Contraband) have no Killed band; the violent missions (Root Out Enemy Holding, Call in Hit, Assassinate Official, Heist) have all six.

| Mission | Killed | Captured | Wounded | Fight Broke Out | Close Call | Clean Getaway |
|---|---|---|---|---|---|---|
| Gather Intel | none | none | to 10 | to 20 | to 50 | to 100 |
| Bribe Guards | none | to 15 | none | to 40 | to 70 | to 100 |
| Pickpocket | none | to 15 | to 25 | none | to 55 | to 100 |
| Burglary | to 3 | to 20 | to 35 | to 45 | to 70 | to 100 |
| Heist | to 5 | to 25 | to 40 | to 55 | to 75 | to 100 |
| Blackmail | none | to 20 | to 30 | to 50 | to 75 | to 100 |
| Make Contact with Supplier | none | to 15 | to 25 | to 45 | to 70 | to 100 |
| Purchase Contraband | none | to 10 | to 20 | to 35 | to 60 | to 100 |
| Smuggle Contraband | to 2 | to 20 | to 30 | to 45 | to 70 | to 100 |
| Fence Items | none | to 10 | none | to 25 | to 60 | to 100 |
| Shakedown | none | to 15 | to 30 | to 55 | to 75 | to 100 |
| Root Out Enemy Holding | to 8 | to 20 | to 40 | to 60 | to 80 | to 100 |
| Patrol | none | none | to 10 | to 25 | to 60 | to 100 |
| Call in Hit | to 10 | to 30 | to 45 | to 60 | to 80 | to 100 |
| Assassinate Official | to 12 | to 35 | to 50 | to 65 | to 80 | to 100 |
| Scry | none | none | to 15 | none | to 50 | to 100 |
| Tail Agent | none | to 10 | to 20 | to 30 | to 60 | to 100 |
| Establish Storehouse | none | to 10 | none | to 25 | to 55 | to 100 |
| Establish Safehouse | none | to 10 | none | to 20 | to 50 | to 100 |
| Bribe Officials | none | to 15 | none | to 40 | to 70 | to 100 |
| Launder the Evidence | none | to 10 | none | to 25 | to 55 | to 100 |
| Loosen Tongues | none | none | to 10 | to 25 | to 55 | to 100 |
| Broker a Stolen-Goods Auction | none | to 10 | none | to 25 | to 60 | to 100 |
| Raid a Shipment | to 3 | to 20 | to 35 | to 50 | to 75 | to 100 |
| Hide Loot in the Kilns | none | to 10 | to 20 | none | to 55 | to 100 |
| Rob a Merchant Prince | to 4 | to 22 | to 37 | to 48 | to 72 | to 100 |
| Learn the Confessional | none | to 20 | to 30 | to 50 | to 75 | to 100 |
| Rob the Collection Plate | none | to 15 | to 25 | none | to 55 | to 100 |
| Steal a Rare Tome | none | to 15 | to 30 | to 45 | to 70 | to 100 |
| Steal Archive Records | none | to 20 | to 30 | to 45 | to 70 | to 100 |
| Jailbreak | to 5 | to 25 | to 40 | to 55 | to 75 | to 100 |
| Steal the Armoury Keys | to 4 | to 25 | to 40 | to 55 | to 75 | to 100 |
| Explore the Tunnels | none | none | to 15 | to 30 | to 60 | to 100 |

Each cell is the band's upper bound (a score from the previous bound plus one up to this value). Example, Heist: scores 0 to 5 Killed, 6 to 25 Captured, 26 to 40 Wounded, 41 to 55 Fight Broke Out, 56 to 75 Close Call, 76 to 100 Clean Getaway. The first column that is not "none" starts at 0.

Failure worked examples (Heist, MOCK bands):

| Score rolled | Safehouse in the district | Score used | Outcome |
|---|---|---|---|
| 22 | no | 22 | Character Captured |
| 22 | yes (+20) | 42 | Fight Broke Out |
| 4 | yes (+20) | 24 | Character Captured (Killed avoided) |
| 90 | yes (+20 = 110) | 100 (capped) | Clean Getaway |

### Outcome effects (chosen, owner may change)

The owner named the six outcomes only. The effects are chosen:

| Outcome | Effect |
|---|---|
| Clean Getaway | No effect at all. |
| Close Call | No lasting effect: a result message only. |
| Fight Broke Out | The district loses control (the existing MOCK control loss, `controlLossAmount`). |
| Character Captured | ONE random participant becomes Imprisoned (existing status, MOCK duration, `imprisonedDays`). |
| Character Wounded | ONE random participant becomes Wounded (existing status, MOCK duration, `woundedDays`). |
| Character Killed | ONE random participant is removed from the roster permanently (they die). They still count toward the mission's attempt. The guild state, the Guild screen and the lose condition (no characters, REQ-019) react exactly as for a dropped character. |

**Recovery perks and Establish costs (card "Perk engine B", 2027-01-02; BUILT; chosen, owner may change; MOCK).** The days of Wounded (`woundedDays`, 30) and Imprisoned (`imprisonedDays`, 50) are scaled when the status is set by the held districts' recovery perks of the acting guild: Temple and Commons x0.5 for wounded, Old Guard x0.5 for imprisoned; several multiply; days round up to whole days, at least 1 (30 becomes 15, and 8 with Temple and Commons together). A character already wounded or imprisoned keeps the date they were given. The result card lists `Perk: Temple x0.5`. The gold cost of Establish Storehouse and Establish Safehouse (`cost`, 50 each, charged when the mission starts) is scaled by the held costScale perks at that moment (Warehouse and Potters' Rise x0.5, rounded down), and the dialog and the mission rows show the scaled price. See [district-rewards.md](district-rewards.md) card 3.

### Infamy on failure (owner statement 2026-12-30; reading chosen, owner may change)

Owner statement, the cap (2026-12-30, verbatim):

> "Infamy cap at 10."

Owner: "All failures other than clean Getaway add 1 to infamy." Reading: every failed mission whose outcome is not Clean Getaway (so Close Call, Fight Broke Out, Captured, Wounded or Killed) adds exactly 1 infamy, once per failed mission, not per affected character; Clean Getaway and every success add 0; infamy is capped at 10 (owner, 2026-12-30, verbatim: "Infamy cap at 10."; see [infamy.md](infamy.md)), so the eleventh failure from 0 adds nothing. No other effect of infamy is defined, so none is built (REQ-039). Open question: what infamy does.

The old MOCK failure kinds map as: Imprisoned becomes Captured, Wounded stays Wounded, ControlLoss becomes Fight Broke Out. Which participant is hit is chosen at random, one of the team (the existing runner already picks one victim with `Next(teamSize)`); that this is the rule, and not the owner's, is an open question.

## Establish Storehouse and Establish Safehouse

Owner-stated: the districts, the cost of 50 gold, and a holding on success (verbatim above). Chosen, owner may change:

- **Cost timing.** The 50 gold is charged when the mission is **started**, not when it succeeds, and is **not refunded** on failure. Start is disabled with the text "Not enough gold (need 50)" when the guild's gold is below 50. (Open question: start or success.)
- **One of each per district.** At most one Storehouse and at most one Safehouse per district. Once one exists, that mission is still listed in the district but greyed with the text "Already established".
- **Control needed (owner statement above, REQ-055; reading chosen, owner may change).** The acting guild must HOLD the district: control at or above the territory threshold and the highest there (a tie holds nobody; `WorldState.HolderOf`). Otherwise (below the threshold, held by another guild, held by nobody) the mission is listed locked with the text "Need control of this district" (the list row shows it before the cost: "Need control of this district · 50 gold") and Start is refused with the same text; nothing is charged. The same rule applies to a rival's runner. This **replaces** the earlier chosen rule "allowed in a district whoever controls it". Holdings already built stay when control is lost later (chosen; whether they should go is an open question); a destroyed holding can be rebuilt only with control. The player's Headquarters district allows a Safehouse only if it is not one of the three excluded districts, and only while the player holds it. The cost, the district lists and the other rules are unchanged. Rivals still never start Establish missions ([rival-ai.md](rival-ai.md)), so the planner needs no change; a test confirms it never starts one.
- **MOCK requirements.** Establish Storehouse needs Persuasion 1; Establish Safehouse needs Streetwise 1; team 1 (so `teamMax` 4 by the extras rule); duration 20 days. Base chance 50. Band tables above.
- **Districts (owner).** Establish Storehouse: Warehouse, Docks, Marina, Smugglers' Shore, Off Market (5 districts). Establish Safehouse: every district except Citadel, Ironhold and Old Guard (35 minus 3 = 32 districts). Ids in [section-types-and-yields.md](section-types-and-yields.md).
- **On success** the holding is added to the player's guild, tied to the district ([guild-assets.md](guild-assets.md)).
- **Safehouse effect.** A Safehouse has no other effect than the failure score bonus above (chosen).

## Data

Fields (`baseChance`, `optionalSkills`, `failureBands`, `districtIds`, `excludeDistrictIds`, `cost`, `producesHolding`) are in [data-model.md](../design/data-model.md) "Mission resolution data". Names and shapes are chosen.

### As built (Core logic, 2026-12-30)

- `MissionChance.SuccessChance(mission, assigned, district)` returns a `ChanceBreakdown` (base, a bonus per required skill with the best level found, a flat bonus per optional skill, the extras count and bonus, the raw sum and the clamped total). It is pure; the district argument is accepted but no term reads it (the intel term is passed in as `StealthyTerms`, built by `MissionRunner.StealthyTerms(mission, district)` from the guild's own infamy and its own intel in that district, 2027-01-02; the settings carry `infamyPerPoint` and `intelPerLevel`). More than 3 characters beyond `teamMin` throws; `MissionCoverage` and `MissionRunner.Start` refuse the same team with "Takes at most N characters".
- `MissionRunner` rolls in this order from the seeded `Random`: `NextDouble() * 100` against the chance (success when below it); on failure `Next(101)` for the score, then `Next(teamSize)` for the victim of Captured, Wounded or Killed. The result record carries the outcome, score used, whether the Safehouse bonus was added, the chance, the infamy change and the affected character.
- A killed character is not in the result's participant list (they left the roster); they appear as the result's affected character with the outcome Killed. Everyone else on the mission is freed first, then the character is removed through `GuildState.RemoveCharacter`; if that empties the roster the guild dissolves and the runner drops everything running (choice: the dissolving mission still reports its result).
- The infamy change is what was actually added, so it is 0 at the cap of 10.
- Establish: the start order of checks is district, "Already established" (a holding of that kind in the district, or one already being established there), "Need control of this district", team, coverage, then gold ("Not enough gold (need 50)"). The 50 gold is charged only when everything else passes.
- The Holdings screen lists every holding with its kind and district.

### As built (UI, 2026-12-30, card "Mission rules in the UI")

All layout choices are **chosen, owner may change**; the full description is in [main-ui.md](main-ui.md) "Mission rules in the UI" and [guild-assets.md](guild-assets.md).

- The mission dialog shows the optional skills as a second checklist ("Optional", covered or not and by whom, not needed to start), the counter "Extra characters N of 3", and the pinned line `Success chance 85%: base 50, Lockpicking level +20, optional Disguise +20, extras +15` (with ` -> capped at 100` when the sum passes 100), updated as characters are ticked. The text comes from the Core `ChanceBreakdown`. Start shows "Not enough gold (need 50)" for the Establish missions; the cost is also shown in the dialog header and in the district's mission list.
- The result card shows the outcome name in the owner's words, "Failure score: N", "Safehouse bonus +20" when it applied, "Infamy +1" for every outcome except Clean Getaway ("Infamy stays at the maximum" at the cap), the affected character with the portrait, and on success the reward, "Intel +1 in <district>", "<Holding> established in <district>" and level-ups. The status bar infamy pips follow the real infamy.
- The Holdings screen has the Storehouse inventory view (the capacity line and the items, since 2027-01-02) and the Safehouse info card; the map marks districts with a Storehouse (crate) or Safehouse (house); the action pane lists the holdings of the selected district.
- DEBUG (debug builds only, marked for removal): `MissionRunner.DebugForcedChance` and `DebugForcedScore` (Core) set from the map's DEBUG panel (Chance 0 / 100 / auto, Force score / Score auto) apply to the next mission to resolve and are then cleared; "Give Storehouse here" and "Give Safehouse here" add a holding without the mission. They exist so every outcome, and the Safehouse bonus, can be tried on a phone.
- Not built: the earlier "Make Contact then Smuggle" chain; what infamy does.

## Targets and elimination effects (built 2026-12-30, card 2 of 4 "Elimination, Root Out and Call in Hit effects, win and no-holdings loss"; Core logic, xUnit; chosen, owner may change)

Owner statements of 2026-12-30 (verbatim; also in [rival-ai.md](rival-ai.md) and [victory-and-rivals.md](victory-and-rivals.md)): "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out". Earlier: Root Out Enemy Holding "Attempt to remove an enemy's holding from a district."; Call in Hit "Eliminate an enemy agent."; to know who holds a district a guild needs intel there. Everything below is an interpretation, **chosen, owner may change; none is an owner statement**; teams, skills, durations, chances and bands stay MOCK and unchanged.

- **Data.** `mock_missions.json`: `needsTarget` (`"Holding"` for Root Out Enemy Holding, `"Character"` for Call in Hit; was `"Guild"` before the intel levels card) and `needsIntel: true` on both; the MOCK requirements and team sizes are unchanged (Root Out: Combat: Melee Weapons 1, team of 3 plus up to 3 extras; Call in Hit: Combat: Ranged Weapons 1, team 1). Root Out's old MOCK `minIntel` 3 is replaced by `needsIntel` (intel 1 or more here, as the owner's "a level of intel"). **Spec change 2026-12-30 (docs only, the code below is NOT changed yet): Root Out Enemy Holding and Call in Hit need intel 5 (locked "Need intel 5 here") and Call in Hit targets one enemy CHARACTER located in the district, not a guild; see [intel-levels.md](intel-levels.md). The Data, Start request and Listing bullets below describe the code as built (intel 1, a guild target).**
- **Valid targets** (`MissionTargets.Valid(world, guildId, mission, districtId)`): empty unless the ACTING guild's own intel in the district is 1 or more (`WorldState.IntelOf(guildId, districtId)`; a rival's intel starts at 0 and a successful Gather Intel by that rival adds 1, the player's is the existing one). Root Out: every holding in the district of another standing guild. Call in Hit: every other standing guild that has a holding in the district or control there at or above the territory threshold. Never the acting guild's own holdings or characters; never an eliminated guild.
- **Start request.** `MissionRunner.Start(mission, team, district, today, target)` takes a `MissionTarget(GuildId, HoldingId?)` (holding for Root Out, guild only for Call in Hit). Refused with a reason: "Need intel here" when no target is valid, "<mission> needs a target" when none is given, "That is not a valid target for <mission> here" for an invalid one, "<mission> takes no target" for any other mission. The target is kept on `ActiveMission.Target`.
- **Listing.** Both missions are listed everywhere their type allows (unchanged: anywhere), locked with the text **"Need intel here"** while the guild knows no valid target there (`MissionAvailability`; the other lock texts are unchanged).
- **Success.** Root Out destroys the chosen holding (`WorldState.DestroyHolding`; the Headquarters too). Call in Hit kills one random character of the target guild (one `Next(count)` roll after the success roll; the character is removed for good through `GuildState.RemoveCharacter`). A target already gone when the mission finishes (the holding destroyed meanwhile, the guild eliminated) leaves a success with no effect and the summary "The target was already gone." Failure outcomes are unchanged.
- **Killed characters leave their missions.** `GuildState.CharacterRemoved` makes the guild's runner take the character off any mission they are on (the mission goes on with the rest, or ends with no outcome when nobody is left, as for a month-end drop).
- **Elimination.** A guild left with no holdings or no characters is eliminated at once ([victory-and-rivals.md](victory-and-rivals.md) "Built: standing, elimination and the end of the game"). Everything a mission result does is settled together at the end of the result: `MissionResult.EliminatedGuildIds` lists the guilds that fell and the summary adds "The X guild is eliminated."; the new result fields are `TargetGuildId`, `DestroyedHolding` (the kind) and `KilledCharacter` (the name).
- **Rivals.** Both missions work for any guild through the guild-generic runner (tested for a rival destroying the player's Headquarters and killing the player's last character: the player's loss). The rival planner does not start them yet (no target choice; the Domination strategy is a later card), so no rival start is refused.
- **Player UI until the picker exists (placeholder, chosen; REPLACED by the picker of card 4 of 4, 2026-12-30, [missions.md](missions.md) "The target picker and result cards").** The target picker and the new popovers are the UI card. Until then the player's Start for these two missions picks the only valid target by itself, and the mission is listed locked when there is none ("Need intel here") or several ("Several targets (picker not built yet)").
- **Superseded by the intel levels card (2026-12-30, built; chosen, owner may change; see [intel-levels.md](intel-levels.md) "Built: Core logic").** The valid targets are built from the acting guild's level 5 `IntelView`: the acting guild's intel in the district must be 5 (below it the list is empty and the mission is locked "Need intel 5 here"; at 5 with no target "No target here"). Root Out lists the holdings of other standing guilds in the district; Call in Hit lists the characters of other standing guilds LOCATED in the district (`MissionTarget(GuildId, HoldingId?, CharacterId?)`), not a guild. A Call in Hit success kills exactly that character (no roll after the success roll); the lines above about intel 1, a guild with a presence and a random character are the earlier rule. The player's auto-pick placeholder still picks the only valid target (now one holding or one character) and the mission is locked "Several targets (picker not built yet)" with more.
- **Gather Intel for a rival** now raises that rival's own intel by 1 (it changed nothing before, when rivals "knew the whole map"). The rest of the rival knowledge rules (snapshots, a planner that reads only what it knows) are a later card.

## Requirements Satisfied

REQ-027 to REQ-039 ([requirements.md](../spec/requirements.md)). Each states the owner's rule and, where it has one, a chosen reading.

## Open Questions

Not decided by the owner; do not invent answers. Full list: [open-questions.md](../notes/open-questions.md) item 1n.

- The cap on the chance (the owner gave none); the effect of control on the chance (infamy and intel on stealthy missions: owner 2027-01-02, amounts and the stealthy set chosen, below); what infamy does besides stealthy missions, and what the authorities do
- What Close Call and Fight Broke Out do exactly
- Who among several participants is hit (random one chosen)
- The real band numbers per mission (MOCK now)
- Whether extras raise yield
- Whether the Establish cost is charged at start or on success; whether losing control of a district should remove a Storehouse or Safehouse there (chosen: no, it stays)
- Whether one Safehouse per district is the limit; whether a Safehouse has effects besides the failure bonus
- What a Storehouse holds (items are not designed)
- Killed-character handling (memorial, replacement)
- The earlier "Make Contact then Smuggle" docks chain (still not built)

## Any guild, control gains (built 2026-12-30, card "Rival world rules")

The mission code works for ANY guild, the player's or a rival's, through a guild id: `MissionRunner(settings, rng, guild, world, guildId)` (default the player; one runner per guild; `guild` is that guild's `GuildState`). Nothing about the rules changes with the guild (chosen, owner may change; owner: rivals use the same rules, [rival-ai.md](rival-ai.md)):

- Characters belong to that guild's roster; wounded, captured and killed work as before, and a killed character leaves THAT roster (a rival with no characters left is `IsEliminated`; the player's empty roster is still the GameOver lose condition).
- The Safehouse failure bonus counts only that guild's OWN Safehouse in the district; an Establish success adds the holding to that guild; the 50 gold is charged to that guild's gold.
- Infamy changes only for the player (rivals have none yet). A rival's Gather Intel raises that rival's own intel (updated 2026-12-30, see "Targets and elimination effects"; it used to change nothing while rivals knew the whole map).
- Same seed and same inputs give the same resolution for a rival as for the player (tested).
- `minControl`, `minIntel` and `lockedReason` are checked by `MissionAvailability` from the guild's own control and intel, not by `Start`; the rival AI card will apply them the same way.

**Control effects.** A mission with `controlGain` in `mock_missions.json` (MOCK: Bribe Guards 10, Patrol 5, Blackmail 10, Assassinate Official 10; the owner said these missions increase control and gave no amounts) adds that much control for the mission's guild in the mission's district on SUCCESS, through `WorldState.ChangeControl` (zero-sum, taken from the other guilds highest first, floor 0, never above 100 in total; see [city-map.md](city-map.md)). The result carries `ControlGained` and the summary says "The guild gains N control in the district." (not shown on the card in the UI; the action pane and the map read the control from the world). A Fight Broke Out lowers that guild's control through the same call.

## Perks in the chance, failure score, payout, control gain and XP (BUILT 2027-01-02, card "Perk engine A"; chosen, owner may change; MOCK numbers)

New terms, all from the perks of the districts the ACTING guild holds when the mission finishes (`game/data/district_perks.json`; full table and rules in [district-rewards.md](district-rewards.md) "Card 2 of 7"). Not stored; read at resolution; player and rival alike.

- **Chance:** `chance = clamp(base + requirement levels + optional skills + extras + perk chance bonuses, 0, 100)`. Each perk is a line of the breakdown: `Perk: <district label> +10`. The roll is unchanged (`NextDouble` times 100 below the chance).
- **Failure score:** `score = min(100, rolled score + Safehouse bonus + perk failure score bonuses)`. The Safehouse bonus is 20, or the larger amount of a held Safehouse perk for Safehouses in that perk's district (The Brambles 30). The result card lists the Safehouse line and each perk line. The number of rolls is unchanged, so a seed gives the same rolls.
- **Payout:** `floor(rewardGold x district type multiplier x control scale x payout scale perks)`; scales multiply.
- **Control gain:** `floor((controlGain + flat perk points) x product of (1 + percent / 100))`, for a successful mission that has a `controlGain` (Bribe Guards +5 with the Citadel, Patrol +50% in the Bridge's neighbours).
- **XP:** each participant's share is `points x product of (1 + percent / 100)` divided by the participants, rounded up to hundredths; a perk for characters at a district applies to participants located there.
- **Neighbours** are the districts that share a border segment on the map (`CityMap.Neighbours`).
- **Held** is the existing rule (control at or above the threshold and the highest; a tie holds nobody). A perk stops the moment control is lost, even for a mission already running.

The original specification of these terms follows (2027-01-02, written before the build).

## Perks, type multipliers and the stealthy modifier (2027-01-02, specified before the build; the stealthy modifier is BUILT 2027-01-02 in the card "Infamy makes stealthy missions harder", see "Infamy and intel on stealthy missions" above; chosen, owner may change)

Owner statements: "Infamy makes stealthy missions harder. Intel makes them easier." and the accepted district reward proposal ([district-rewards.md](district-rewards.md)). This adds terms to the success chance and the failure score without changing the tables above: the chance is the owner's formula plus the held-district **mission chance bonuses**, plus the **stealthy modifier** (mission flag `stealthy`: MOCK -2 per infamy point, +4 per intel level in the district), clamped 0 to 100 last. The failure score gets the held-district **failure score bonuses** (and a Safehouse bonus scale), still capped at 100. A mission's gold is `rewardGold` x the district type multiplier x held-district payout scales, rounded down. The rule that the formula has no infamy term is therefore replaced for stealthy missions (built). Which missions are stealthy is a chosen MOCK set (open). Infamy is lowered by the missions Bribe Officials and Launder the Evidence ([infamy.md](infamy.md)).

## Success effects, the hold rule and the district missions (BUILT 2027-01-02, card 4 of 7 "Unique district missions and Bribe Officials"; chosen, owner may change; MOCK numbers)

Owner statements (verbatim): "Lowering infamy is done by bribing officials in administrative districts. Need control to do that." and "Washer reward lowering infamy is good too". The missions, their table and the effects vocabulary are in [missions.md](missions.md) "Unique district missions, Bribe Officials and Launder the Evidence"; this section is what the runner does. Everything below is chosen (none is an owner statement) except the two statements above.

- **Where the effects happen.** On a SUCCESS only, in `MissionRunner.ResolveCore` after the gold, the holding, the control gain and the target effect, in the order of the mission's `effects` list, through `ApplyEffects` (one implementation per kind). The rolls are unchanged: success `NextDouble`, failure score `Next(101)`, victim `Next(teamSize)`. `intelNeighbours` draws with `Next(n)` from the same `Random`, after the success roll, so a mission without it consumes exactly what it did before.
- **`intelHere`, `intelNeighbours`, `intelChosen`** raise the ACTING guild's intel through `WorldState.RaiseIntel(guildId, district, amount, day)` (the player's or a rival's; capped at 5; the last-known snapshot is taken at intel 1 as for Gather Intel). The result lists each district and the levels actually added (`MissionResult.Intel`); a district already at 5 lists 0.
- **`freePrisoner`.** The guild's imprisoned character with the most days left (ties: roster order) becomes Available at once and is removed from the runner's recovery list. Start refuses with "Nobody to free" when nobody is imprisoned, and the mission list shows it locked with that text; a prisoner who served the time before the mission ended leaves nobody to free and the result says nothing.
- **`infamyDelta`.** `GuildState.ChangeInfamy(delta)`, within 0 and 10; `MissionResult.InfamyChange` is the change that happened (-1, or 0 at infamy 0). The status bar pips follow the guild. A success of Bribe Officials or Launder the Evidence at infamy 0 still succeeds and the card says "Infamy is already 0".
- **`bonusXp`.** Counted in `ExperienceRules.MissionPoints` (so the dialog's "XP value" and the result card show it): Steal a Rare Tome is worth 2 required skills + 2 = 4 points, split among the participants as in [character-progression.md](character-progression.md).
- **The hold rule** (`requiresHold`): Start refuses Bribe Officials and Launder the Evidence with "Need control of this district" unless the acting guild holds the district (`WorldState.HolderOf`). The list shows the same text as the lock. Checked at Start only.
- **Costs.** Bribe Officials 40 gold and Launder the Evidence 20 gold, charged by `MissionRunner.Start` like the Establish missions ("Not enough gold (need 40)"), not refunded on failure. Costs are not touched by the `costScale` perks, which name only Establish Storehouse, Establish Safehouse, the level-up fee and wages.
- **A failure** of any district mission uses the mission's band table and the usual infamy (+1 unless Clean Getaway). The new bands and XP values are in the two tables above.
- **Rivals.** Same runner and same effects. The planner starts the infamy missions itself (infamy at least `lowerInfamyAt`, MOCK 3, and the gold; a district it holds and knows; one at a time), plays Jailbreak only while it has a prisoner and gives Steal Archive Records a random district (one below intel 5 when any). See [rival-ai.md](rival-ai.md).
