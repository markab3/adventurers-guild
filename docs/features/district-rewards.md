# District Rewards, Perks, Items and Contacts

**Status:** Draft. Built so far: card 1 of 7, "Stop paying gold for control: payout by district" (2027-01-02), card 2 of 7, "Perk engine A: chance, failure, payout, control and XP perks" (2027-01-02), card 3 of 7, "Perk engine B: costs, recovery, wages, recruits, notices" (2027-01-02), card 4 of 7, "Unique district missions (without items) and Bribe Officials" (2027-01-02), and card 5 of 7, "Items, storehouse inventory and supplier contacts" (2027-01-02); see "Built so far" below. Everything else here is specified only (docs, 2027-01-02); later cards extend this file.

## Chosen readings (owner may change; read this list first)

None of these is an owner statement. Each is a reading chosen by the worker to turn the owner's words into rules. Every number is MOCK and belongs in a data file, never in code.

1. **Control is an enabler, not a paycheck.** Patrol and bribing raise control. Rewards come from missions run in a district and from perks that holding the district gives.
2. **The monthly gold income table is removed.** `district_income.json` `byType` and `byDistrict` (Market 25, Noble 30, Pearl 40, gates 30 ...) and the default reward of 20 gold are gone. Kept, because the owner stated them as rules: **Headquarters 80 gold a month** and **Docks 30 gold a month**. The Slums' 2 recruits and the Traveller's Hearth's intel stay. (Note: the owner also said on 2026-12-31 "Pearl stays 40" and "all gates are 30". Those two go with the table because the owner asked to replace straight gold rewards and accepted the proposal; this is an open question.)
3. **Holding** is the existing rule: control at or above the territory threshold and the highest there (a tie holds nobody). Perks apply to the holder, player and rivals alike, and stop the moment control is lost.
4. **Payout multiplier by district type** for a mission's gold (`rewardGold`), applied where the mission is earned, on top of perk payout scales: Noble x2; Slums x0.5; every other type x1 (Market, BlackMarket, Inns, Docks, Warehouses, Craft, Residential, Gate, Civic, Military, Academy, Temple, Coast, Park). It applies whether or not the district is held.
5. **Pearl's "pay x2" and Moonstone's "Blackmail pays x2"** are the Noble type multiplier, not an extra perk. Pearl's held perk is the +20 chance. **Changed on card 2 (2027-01-02): the card for the perk engine lists Moonstone as a `payoutScale` 2 perk for Blackmail, so it IS built as a perk, on top of the Noble multiplier.** Blackmail run in Moonstone by the holder of Moonstone therefore pays x2 (Noble) x2 (perk) = x4; elsewhere the holder's Blackmail pays x2. Pearl stays chance only. Open question (item 1r): drop the perk if the Noble multiplier alone was meant.
6. **Perk scope.** A perk that names missions applies to those missions wherever the holder runs them (Smiths: Root Out Enemy Holding and Call in Hit anywhere). A perk that says "there", "here" or names districts applies only to missions in those districts.
7. **Infamy is lowered by two new missions: Bribe Officials (here) and Launder the Evidence (8).** Offered only in the administrative districts Citadel and Old Guard, and only to a guild that holds the district (owner: "Need control to do that"). MOCK: costs 40 gold at start, needs Persuasion 1, team 1, 20 days; success lowers the guild's infamy by 1 (floor 0); failure uses the usual outcomes.
8. **Washer District has Launder the Evidence** (owner, 2027-01-02: "Washer reward lowering infamy is good too"): offered only there, only to a guild that holds the district; 20 gold at start, success lowers infamy by 1 (floor 0). A second way to lower infamy besides Bribe Officials. It has no held perk.
9. **Stacking.** Same kind adds up (chance, failure score, flat control, recruits, intel). Scales multiply (payout, XP, costs, recovery, duration, Safehouse bonus, percent control gain). Only held districts count. The chance total is still clamped 0 to 100.
10. **Items and contacts** are built as a design (owner: "Go ahead with all, Including items and contacts"): high level below and in [guild-assets.md](guild-assets.md); detail on a later items card.
11. **Rivals** get the same perks and multipliers through the same code. The rival planner does not run item or contact missions in this work; they become available to rivals later.
12. **Stealthy missions** are the first defined effect of infamy and intel (owner, 2027-01-02, below). BUILT 2027-01-02 (card "Infamy makes stealthy missions harder, intel makes them easier"): the amounts (-2 per infamy point, +4 per intel level in the district) are MOCK in `settings`, and which missions are stealthy is a chosen MOCK list, see [missions.md](missions.md) "The stealthy flag of each mission".
13. **Kinds added to the card's vocabulary** because the accepted proposal needs them: mission duration scale (North Gate), monthly item drop (Smugglers' Shore), and payout that rises with control (Market). Percent control gain (Bridge) is treated as a scale.

## Built so far

### Card 1 of 7: stop paying gold for control, payout by district (2027-01-02; Core and the month-end card; xUnit and headless; not tested on a device)

- **Income table removed.** `src/AdventurersGuild.Core/Data/district_income.json` now lists only what the owner stated: `byType` `Docks` 30 (owner 2026-12-29: "If you hold the docks you get 30 gold a month"). `defaultReward`, the MOCK `byType` amounts (Market 25, Noble 30, gates 30, ...) and the `pearl` 40 override are gone. A district with no entry pays nothing, so holding it earns no gold; a custom city file that lists no rewards loads and pays nothing except a Docks-type district ([city-files.md](../city-files.md)). `holding_income.json` (Headquarters 80), the Slums' 2 recruits and the Traveller's Hearth's intel are unchanged. The Hearth no longer earns Inns gold.
- **Payout multiplier.** `game/data/payout_scale.json` (embedded into Core like `district_types.json`): `byType` (every legal type listed: Noble 2, Slums 0.5, the rest 1; a type not listed pays x1), `byDistrict` overrides (none), and `byControl`: `{ "missionId": "shakedown", "districtIds": ["market"], "base": 0.5, "perControl": 0.01 }`. `MissionRunner` applies it when a mission succeeds, for every guild: `gold = floor(rewardGold x type scale x control scale)`, where the control scale uses the acting guild's own control in that district (Market's Shakedown pays x0.5 at 0 control, x1 at 50, x1.5 at 100; the lock "Needs high Control (TBD)" of `mock_missions.json` stays). Pearl's Burglary and Heist get only the Noble x2 here; the Pearl +20 chance perk and the other perk payout scales (Off Market, The Heights) come on later cards and multiply on top. It applies held or not.
- **Month-end card.** Income lines are `Headquarters: +80 gold` and, when the Docks are held, `Docks: +30 gold`; the Slums and Hearth lines are as before. The scroll box of 4 lines stays as a limit.
- **Rivals.** The same month end and payout code. The rival planner ranks control targets by `max(1, district income)` per control still needed, so every known district stays a candidate (the Slums too, which used to be skipped) and the Docks come first; nothing else in its behaviour was changed. Rival item and contact missions are not run (listed in [open-questions.md](../notes/open-questions.md) item 1r).
- **MOCK mission rewards were not changed** (Pickpocket 40, Burglary 150, Shakedown 90, Fence Items 60, Smuggle 200, Heist 500, Blackmail 120): the simulation (10 seeds x 365 days, [rival-ai.md](rival-ai.md)) showed wages are paid without them (the Headquarters' 80 alone covers the 40 wages of 2 characters). Numbers are in the changelog.
- **Not built on this card** (later cards of the 7; the perks, the district missions, Bribe Officials and Launder the Evidence have been built since, see cards 2 to 4 below): perks, the district missions, Bribe Officials, Launder the Evidence, items and contacts. (Stealthy missions: built 2027-01-02, a separate card.)

### Card 2 of 7: the perk engine, part A: modifiers to missions (2027-01-02; Core, mission dialog and result card; xUnit and headless; not tested on a device)

**What is built.** A data-driven perk system for the six kinds that change a mission: `chanceBonus`, `failureScoreBonus`, `payoutScale`, `controlGainBonus`, `xpScale` and `safehouseBonus`. Not built here (next card): costs, recovery times, recruits, notices, duration, items, and the unique district missions.

- **Data file: `game/data/district_perks.json`** (chosen location; embedded into Core like `payout_scale.json`, so the game and the tests read one file). `{ "entries": [ { "districtId", "label", "perks": [ ... ] } ] }`. Every number is MOCK and lives there, never in code.
- **Perk fields.** `kind`; `missions` (a list of mission ids or the string `"any"`; for chance, payout and control perks); `where`; `districtTypes` and `districts` lists when `where` names them; and the number: `amount` (chance points, failure score points, control points or percent, Safehouse bonus), `factor` (payout) or `percent` (XP).
- **`where` values allowed per kind** (anything else is refused at load): chanceBonus and payoutScale: `anywhere`, `thisDistrict`, `districtTypes`, `districts`; controlGainBonus: those four plus `neighbours`; failureScoreBonus: `thisDistrict`, `thisAndNeighbours`, `types`, `anywhere`; xpScale: `charactersAtDistrict`, `anywhere`; safehouseBonus: none (it applies to Safehouses in the perk's own district).
- **Neighbours** come from the map: `CityMap.Neighbours(districtId)` returns the districts that share a border with it (two polygon edges that are collinear and overlap along a stretch of positive length; touching at one corner does not count). File order, never the district itself, computed once per map, symmetric (tested on the shipped map). `thisAndNeighbours` is the district plus those; `neighbours` excludes the district.
- **Held, not stored.** At mission resolution the runner asks the table for the perks of the districts the ACTING guild holds at that moment (`WorldState.HolderOf`: control at or above the threshold and the highest there, a tie holds nobody). Player and rival go through the same code. A perk is gone the moment control drops below the threshold or another guild takes the lead, even for a mission already running (it is read when the mission finishes, not when it starts). A perk of a district that is not on the map (a custom city) simply never applies.
- **Chance.** `chanceBonus` points are added to the chance before the 0 to 100 clamp and are lines of `ChanceBreakdown.Perks`, shown in the mission dialog's chance line as `Perk: <district label> +10`, e.g. `Success chance 60%: base 50, Perk: Artisans District +10`. The dialog shows the player's perks at the time it is open; the roll uses them at resolution.
- **Failure score.** `failureScoreBonus` points are added to the rolled score, after the Safehouse bonus, capped at 100. The result card lists `Perk: Ironhold +10` under the failure score.
- **Safehouse.** The Safehouse adds +20 (owner). A held `safehouseBonus` perk replaces that 20 with its amount (The Brambles: 30) for the guild's own Safehouses IN the perk's district only (a Safehouse elsewhere stays at +20). With several such perks the largest applies. It is a replacement amount, not the scale of 1.5 that the earlier vocabulary table below says; the result is the same for 20 to 30. The card reads `Safehouse bonus +30`.
- **Payout.** `gold = floor(rewardGold x district type multiplier x control scale x product of the held payoutScale factors)`; the result card lists `Perk: Moonstone x2`. Only shown when the mission has a reward.
- **Control gain.** `controlGainBonus` changes the control a successful mission with a `controlGain` gives: `(base + flat perk points) x product of (1 + percent / 100)`, rounded DOWN to whole control (chosen). Citadel: `amount` 5 in points for `bribe_guards` anywhere (10 becomes 15). **Bridge: `amount` 50 with `"unit": "percent"`** for `patrol` with `where` `neighbours`: Patrol's 5 becomes 7 (5 x 1.5 = 7.5, down) in a district next to the Bridge, and stays 5 in the Bridge itself and elsewhere. A perk adds nothing to a mission that gives no control.
- **XP.** `xpScale` scales the mission's points BEFORE the split, per participant: `share = ceil(points x product of (1 + percent / 100) / participants, to hundredths)`. `charactersAtDistrict` applies to a participant whose location is the perk's district (Big Hill: location Big Hill; chosen reading of "for characters located at Big Hill's district"), `anywhere` to every participant. A character is moved to the mission's district when the mission starts, so in practice Big Hill's +25% applies to missions run in Big Hill. Shares still round up to 0.01 ([character-progression.md](character-progression.md)); the owner's XP rule is unchanged without a perk. `MissionResult.ExperienceValue` stays the mission's own points; the card lists `Perk: Big Hill +25% XP`.
- **Stacking** is as in the stacking rules below: same kind adds (chance, failure score, flat control), scales multiply (payout, XP, percent control gain).
- **Validation at load** (`DistrictPerkTable.FromJson`): an unknown kind, a `where` not allowed for the kind, a missing or wrong-typed number, a missing `missions`, an unknown mission id, an unknown district id or district type, an empty `missions` list, a negative amount or a duplicate district entry is refused with a `FormatException` that names the path, for example `entries[3].perks[0].missions[1]: unknown mission 'x'`. The shipped table is checked against the shipped map's district ids, the mission catalogue and the district types in a test.
- **Rivals** get the same perks through the same code (tested); one existing fixed-seed test (`AFixedSeed_ADominationRival_Explores_FindsAHolding_AndAttacksIt`) moved from seed 6 to seed 7 because perks change rival chances and with them the random stream (the test's own comment says any seed that reaches an attack is valid).

**The table as built** (ids from `tor_caelis.json`; accepted proposal entries; all numbers MOCK):

| District | Kind and scope | Amount |
|---|---|---|
| Artisans District (`artisans_district`) | chanceBonus: Burglary, Heist, anywhere | +10 |
| Smiths (`smiths`) | chanceBonus: Root Out Enemy Holding, Call in Hit, anywhere | +10 |
| Pearl (`pearl`) | chanceBonus: Burglary, Heist, thisDistrict (missions in Pearl) | +20 (the payout ticket is the Noble type multiplier) |
| Moonstone (`moonstone`) | payoutScale: Blackmail, anywhere | x2 (on top of the Noble type multiplier, see reading 5) |
| The Heights (`the_heights`) | payoutScale: Blackmail, Fence Items, anywhere | x1.5 |
| Off Market (`off_market`) | payoutScale: Fence Items, anywhere | x1.5 |
| Docks (`docks`) | chanceBonus: Smuggle Contraband, anywhere | +10 |
| Watch Cliffs (`watch_cliffs`) | chanceBonus: Smuggle Contraband, districts Docks, Marina, Smugglers' Shore | +10 |
| South Gate (`south_gate`) | chanceBonus: Make Contact with Supplier, anywhere | +10 |
| Ironhold (`ironhold`) | failureScoreBonus: anywhere | +10 |
| Mist View (`mist_view`) | failureScoreBonus: thisAndNeighbours | +10 |
| Marina (`marina`) | failureScoreBonus: types Coast and Docks | +10 |
| The Brambles (`the_brambles`) | safehouseBonus: Safehouses in The Brambles | 30 (instead of 20) |
| Bridge (`bridge`) | controlGainBonus: Patrol, neighbours, unit percent | +50% |
| Citadel (`citadel`) | controlGainBonus: Bribe Guards, anywhere | +5 |
| Big Hill (`big_hill`) | xpScale: charactersAtDistrict | +25% |

No entry yet for Academy (its bonus XP belongs to the unique missions card), Washer District, or the districts whose perks are costs, recovery, recruits, notices or duration (next card): North Gate, Main Gate, Smugglers' Shore, Warehouse, Potters' Rise, Northreach, The Stretch, Basin, South Shore, Commons, Temple, Old Guard, North Lighthouse. Slums and the Traveller's Hearth keep their existing rows in `district_rewards.json`.

**Tests.** `DistrictPerkTests` (Core xUnit): every perk on at the threshold and off one below (a table-driven test over every entry in the shipped file), ties, each accepted entry's scope, the amounts, stacking, the result values for a failure, Safehouse, payout, control, XP, rivals, control lost before a mission finishes, read at resolution, the neighbours query (synthetic squares and the shipped map), validation errors with paths, determinism (same seed, same result). Headless `tests/integration/perk_ui.gd` (PK-01..PK-05): the Burglary dialog's chance line shows `Perk: Artisans District +10` at control 50 and 60, not at 49. **Not tested on a device.**

### Card 3 of 7: the perk engine, part B: costs, recovery, wages, recruits and notices (2027-01-02; Core, Hires, price labels, level-up screen and result card; xUnit and headless; not tested on a device)

**What is built.** Five more perk kinds in the same file, `game/data/district_perks.json`, and twelve more entries (28 districts now). The "No entry yet for ..." list of card 2 above is superseded for these twelve districts: Warehouse, Potters' Rise, Temple, Commons, Old Guard, South Shore, Academy, Northreach, The Stretch, Basin, Main Gate and North Lighthouse. Still without a perk: Washer District (see below), and the districts whose perks are mission duration, items or a unique mission (North Gate, Smugglers' Shore; later cards). Every number is MOCK and lives in the file.

- **`costScale {what, factor}`**, `what` one of `establishStorehouse`, `establishSafehouse`, `levelUpFee`, `wages`. It scales the holder's own cost **at the moment of payment**, for the holder wherever it acts (not only in the perk's district), and the UI shows the discounted price. Several perks multiply. Gold rounds **down** (chosen): 25 x 0.9 = 22. `wages` is rounded down **per character**, so two level 2 characters cost 22 + 22 = 44, not 45 (the total x 0.9 rounded down). The character's own wage (`GuildMember.MonthlyWage`) is unchanged; the discount is the guild's (`GuildState.WageOf`, `ScaleWage`), which is what the month end pays and the status bar, the Guild screen and the Hires screen show. The Establish cost is `MissionRunner.CostOf(mission)` (Storehouse uses `establishStorehouse`, Safehouse `establishSafehouse`), charged at start like before and checked against the gold ("Not enough gold (need 25)"). The level-up fee is `LevelUps.FeeFor(world, guildId)`: 20 becomes 10 with the Academy, per skill level, charged on Save; the level-up screen re-reads it on every refresh and at Save (a perk lost while the screen is open is not honoured).
- **`recoveryScale {status, factor}`**, `status` `wounded` or `imprisoned`. It scales the days when the status is **set** (chosen: the guild's perks at that moment; a character already wounded keeps the date it was given, also if the perk is lost or gained later). Days round **up** to whole days (chosen, the existing rounding rule above), at least 1. Temple and Commons halve wounded (30 days become 15; both held: 30 x 0.25 = 7.5, rounded up to 8), Old Guard halves imprisoned (50 become 25). The result card lists `Perk: Temple x0.5`.
- **`extraRecruits {count, level, skills}`** adds perk candidates to the next monthly hire list, **`extraCandidates {count}`** adds plain extra candidates (level 1, one random skill), both tagged with the district name. `skills` is `any` (one random legal skill), `combat` (one random legal Combat skill: the catalogue names that start with `Combat:`, that is Combat: Melee Weapons or Combat: Ranged Weapons) or `second` (two different legal skills, each at level 1, which is a level 2 character: the second skill is a legal random skill the stats allow, never one they forbid). The loader refuses a level that does not match (`any` and `combat` are level 1, `second` is level 2: one skill level per level, [character-progression.md](character-progression.md)). The Slums' 2 recruits stay in `district_rewards.json` and are unchanged.
- **Perk candidate generation** (`HireGenerator.Generate(..., perkRecruits)`): generated AFTER the base and extra candidates from the same random stream, so a month without a perk candidate is exactly the list it was before. For each one the stats are drawn as usual and again (bounded, 200 attempts, chosen) until they allow what the district promises (a legal Combat skill; two legal skills for `second`), then the skills are drawn among the legal ones (stat at least 10). A pool whose stats can never allow it is a setup error (`InvalidOperationException`), not a loop. Fee from the pool's range as for every candidate; the wage follows the level (`HireCandidate.Wage` = 20 + 5 x (level - 1): 25 at level 2), shown after the wages perks. A hired level 2 candidate joins at level 2 with no pending level-up and two skills at level 1.
- **`freeNotices {level, where}`** (North Lighthouse: level 2, `districtTypes` Coast and Docks): when another guild completes a mission in a district of those types, the holder gets the notice of that level even if its own intel there is lower ("A rival operation took place in Docks." at level 2), and never less than its own intel gives; every other notice rule is unchanged, failures notify everyone as before (`RivalOperationEvent.IntelLevel` still says the guild's own intel).
- **Rivals** get every one of these through the same code: the rival month end pays the discounted wages, pays the discounted level-up fee, generates its candidates with its perk candidates and reserves the discounted wage of a new hire; a rival's missions cost and recover the same way; its notices are kept in its feed. Tested.
- **Where the table is read.** `WorldState.Perks` (default `DistrictPerkTable.Default`) for the guild-level perks (wages, level-up fee, the hire list, free notices) and `MissionRunner.Perks` for mission costs and recovery, like card 2. Tests set either to `DistrictPerkTable.None`.
- **UI.** The Hires screen tags a perk candidate `PERK: THE STRETCH` (the district name; the other candidates keep CITY, SLUMS), the price line reads `Fee 62g · 22g/month · level 2` with the wage after the wages perks; the Guild rows and the status bar wages show the discounted wages; the mission rows and the mission dialog show the discounted Establish price (`25 gold`, and a line `Perk: Warehouse x0.5 (normally 50)`); the level-up screen shows `Cost: 10 gold per level · Perk: Academy x0.5 (normally 20)` and the draft cost and Save use 10.

**The table as built** (card 3; ids from `tor_caelis.json`; all numbers MOCK):

| District | Kind | Amount |
|---|---|---|
| Warehouse (`warehouse`) | costScale: establishStorehouse | x0.5 (Establish Storehouse 50 becomes 25) |
| Potters' Rise (`potters_rise`) | costScale: establishSafehouse | x0.5 (50 becomes 25) |
| Temple (`temple`) | recoveryScale: wounded | x0.5 |
| Commons (`commons`) | recoveryScale: wounded | x0.5 |
| Old Guard (`old_guard`) | recoveryScale: imprisoned | x0.5 |
| South Shore (`south_shore`) | costScale: wages | x0.9, rounded down per character |
| Academy (`academy`) | costScale: levelUpFee | x0.5 (20 becomes 10) |
| Northreach (`northreach`) | extraRecruits: 1, level 1, skills any | +1 recruit a month |
| The Stretch (`the_stretch`) | extraRecruits: 1, level 2, skills second | +1 recruit at level 2 with a second skill, wage 25 |
| Basin (`basin`) | extraRecruits: 1, level 1, skills combat | +1 candidate with a Combat skill |
| Main Gate (`main_gate`) | extraCandidates: 1 | +1 extra candidate |
| North Lighthouse (`north_lighthouse`) | freeNotices: level 2, Coast and Docks | free level 2 notices |

Slums (2 recruits) and the Traveller's Hearth (intel) keep their rows in `district_rewards.json`.

**Not built on this card (and why).** Bribe Officials and the other district missions, items and contacts (later cards; the district missions and the two infamy missions were built on card 4 below). At the time of card 3 **Launder the Evidence was NOT built and the Washer District has no perk** until the owner said (it is built now, see card 4; the Washer District still has no held perk): the owner defined the infamy reduction as bribing officials ("Lowering infamy is done by bribing officials in administrative districts. Need control to do that."); see [open-questions.md](../notes/open-questions.md) item 1r. The chosen readings above (held districts only, rounding, stacking) are not owner statements.

**Tests.** `PerkEngineBTests` (Core xUnit): the twelve entries and their amounts in the file; the loader errors with paths for every new kind; each perk with and without control (and at one below the threshold), also through `DistrictPerkTests`' table-driven threshold test; cost shown and charged (Establish Storehouse 50 to 25, Safehouse 50 to 25, the refusal text uses the discounted price, other missions unchanged); level-up fee 10 with the Academy, charged on Save, read at the moment of payment; wages per character (44 not 45), the month end and the drop rule use the discount; wounded and imprisoned days (15, 25, stacked 8, set when the status is set, not changed afterwards); the level 2 recruit over 1,500 seeds (legal stats, two skills at level 1 each, level 2, wage 25), the Basin candidate over 1,500 seeds (a Combat skill the stats allow), Northreach and Main Gate candidates, a hired level 2 recruit, the hire list with and without perk candidates (a month without one is unchanged), determinism, a pool whose stats cannot allow a perk candidate; free notices (Coast and Docks, not Market, never below own intel, failures unchanged, stop when control is lost); rivals for each kind. Headless `tests/integration/perk_costs_ui.gd` PB-01..PB-12 (the level-up screen, the wages, the Warehouse price in the list and the dialog, the month-end hire list with the perk tags and price labels). **Not tested on a device.**

### Card 4 of 7: unique district missions (without items), Bribe Officials and Launder the Evidence (2027-01-02; Core, data, mission dialog, result card, rival planner; xUnit and headless; not tested on a device)

Owner statements behind it (verbatim in the section below): "Lowering infamy is done by bribing officials in administrative districts. Need control to do that.", "Washer reward lowering infamy is good too", "These suggestions are accepted.", "Go ahead with all, Including items and contacts". **The card 3 sentence above that Launder the Evidence is not built is superseded.** Details: [missions.md](missions.md) (the table as built and the effects vocabulary), [mission-resolution.md](mission-resolution.md) (what the runner does, bands, XP), [infamy.md](infamy.md), [rival-ai.md](rival-ai.md).

- **14 missions in `mock_missions.json`**, each offered only in its district (`districtIds`): Bribe Officials (Citadel, Old Guard), Launder the Evidence (Washer District), Loosen Tongues (Traveller's Hearth), Broker a Stolen-Goods Auction (Off Market), Raid a Shipment (Warehouse), Hide Loot in the Kilns (Potters' Rise), Rob a Merchant Prince (Pearl), Learn the Confessional (Moonstone), Rob the Collection Plate (Temple), Steal a Rare Tome (Academy), Steal Archive Records (Citadel), Jailbreak (Old Guard), Steal the Armoury Keys (Ironhold), Explore the Tunnels (Oerwall). Base chance 50, the usual failure bands, 15 to 30 days, team 1 or 2. Every skill, duration, cost and amount is MOCK. **No items yet** (card 5 of 7): the item parts of the proposal are built as gold or XP only.
- **Effects** in data (`effects` list): `intelHere`, `intelNeighbours`, `intelChosen`, `freePrisoner`, `infamyDelta`, `bonusXp`; gold and control are the existing `rewardGold` and `controlGain`. Each is implemented once in `MissionRunner.ApplyEffects` (`bonusXp` in the XP points). The dialog shows `On success: infamy -1`; the result card lists the effects (`Infamy -1`, `Intel +2 in Market`, `<name> is freed`, `Bonus XP +2 points`).
- **Hold rule.** `requiresHold` on Bribe Officials and Launder the Evidence: offered only to a guild that holds the district, otherwise listed locked "Need control of this district" and refused at Start. Bribe Officials costs 40 gold at start, Launder the Evidence 20 (charged, not refunded); each success lowers infamy by 1, floor 0. The second way to lower infamy is the first plus a cheaper one: **open question, too cheap?** (40 gold and 20 gold; a cap such as one reduction per month per guild is NOT built, chosen).
- **Jailbreak** is locked "Nobody to free" without an imprisoned character; a success frees the one with the most days left at once. **Steal Archive Records** asks the player for the district (a drop-down in the dialog; Start says "Choose a district" until then); the rival planner picks a random district. **Explore the Tunnels** gives +1 intel to two different neighbouring districts drawn at random among those below intel 5.
- **Payouts** keep the card 1 rule: `rewardGold` x district type multiplier (Pearl, Moonstone and Old Guard are Noble: x2) x perk scales. Rob a Merchant Prince (300, so 600 in Pearl) is the biggest; it is not Burglary and gets no Pearl chance perk (that perk names Burglary and Heist).
- **Rivals.** Same code. The planner runs the two infamy missions by its own hook: infamy at least 3 (`rival_settings.json` `lowerInfamyAt`, MOCK, chosen) and the gold for the mission (40 or 20), in a district it holds and knows, one at a time, first in the day's plan. The other district missions are ordinary filler for rivals (gold missions first); Jailbreak only while the rival has a prisoner. The rival planner still runs no item or contact missions.
- **Stealthy flags.** Loosen Tongues, Raid a Shipment, Hide Loot in the Kilns, Rob a Merchant Prince, Learn the Confessional, Rob the Collection Plate, Steal a Rare Tome, Steal Archive Records, Jailbreak, Steal the Armoury Keys and Explore the Tunnels are stealthy; Bribe Officials, Launder the Evidence and Broker a Stolen-Goods Auction are not (chosen, [missions.md](missions.md)).
- **Perks that were already there** still apply to these missions where they name them (a payout scale names Blackmail or Fence Items, so none of these is scaled; Ironhold's failure score +10 applies to all missions of its holder, Steal the Armoury Keys included).

**Tests.** `UniqueDistrictMissionTests` (Core xUnit, prints the mission table): each mission only in its district on the shipped map, locked without control (below the threshold, a tie, a rival ahead), each effect (intel here, two distinct neighbours, the cap, a chosen district and its refusals, a rival's chosen district, the freed prisoner, bonus XP), gold with the type multiplier, costs charged and not refunded and the gold refusal, infamy lowered and floored at 0, a failed bribe, rival use (infamy 3, the gold, the hold, one at a time, the threshold in data), the loader's refusals, the dialog lines. Existing count, stealthy, XP and band-table tests were extended for the 14 new missions; `RivalAggressionTests` infamy over a year now also counts reductions. Headless `tests/integration/district_missions_ui.gd` DM-01..DM-09 (the locked rows and their text, Jailbreak "Nobody to free", a held Citadel, the dialog line and cost, a Bribe Officials run to a result card with `Infamy -1` and the pips, infamy 0, the lock returning, the district picker, the chance line). **Not tested on a device.**

### Card 5 of 7: items, Storehouse inventory and supplier contacts (2027-01-02; Core, data, Holdings screen; xUnit and headless; not tested on a device)

Owner statements behind it: "Go ahead with all, Including items and contacts" (below), "You need an HQ, and can have Storehouses to hold items" and "a supplier contact for certain types of items" ([guild-assets.md](guild-assets.md)). The design is a CHOSEN reading (owner may change); every number is MOCK data. Full text: [guild-assets.md](guild-assets.md) "Items, contacts and Storehouse inventory"; data: [data-model.md](../design/data-model.md).

- **Items.** `Data/mock_items.json`: 14 MOCK items (kinds Contraband, Loot, Curio, Tool), base value in gold, description; items stack by id; Storehouse capacity 40 item units.
- **Inventory.** `WorldState.Inventory`: per guild and Storehouse; a stack goes to the Storehouse in the mission's district when it has room, else the first with room, else it is refused and a mission that would yield items cannot start ("No storehouse space"); the Headquarters holds none; a destroyed Storehouse loses its items. No move between Storehouses.
- **Contacts.** `WorldState.Contacts`: `{id, guild, districtId, itemKinds, createdDate}` with 1 or 2 Contraband ids in `itemKinds` from the district's stock in `game/data/district_stock.json`, drawn with the seeded Random; one per district per guild, "Already known" for a second success.
- **Screens.** The Storehouse drill-down shows "12 of 40" and the items (name, kind, quantity, value), the Holdings list ends with a Contacts section; the Guild screen is unchanged. A DEBUG block (debug builds, to be removed) adds a test item and a contact.
- **Not built (card 6 of 7 and later).** No mission produces or uses items or contacts yet: Make Contact, Smuggle, Purchase Contraband, Fence Items, Burglary and Heist items, Raid a Shipment, Rob a Merchant Prince, Steal a Rare Tome, the Auction and the Smugglers' Shore drop are still as card 4 left them (gold or XP only). The rival planner runs no item or contact mission (they become available to rivals later).
- **Washer District** still has no held perk (its Launder the Evidence mission is built on card 4 after the owner's 2027-01-02 "Washer reward lowering infamy is good too").

**Tests.** `ItemsInventoryContactsTests` (Core xUnit, 28): the catalogue and its loader errors, the stock list (contraband only, gates, Docks and Coast covered), capacity exactly 40 and refusal with nothing changed, stacking, the stack never split, district then first-with-room placement, all-or-nothing removal, unknown items and bad quantities, guilds keep their own items, a destroyed Storehouse and an eliminated guild lose their items, determinism, a custom capacity read from data; contacts: guild, 1 or 2 stocked kinds, date, "Already known" over 50 seeds, several contacts, no supplier, same seed same contact, every stocked item can be drawn. Headless `tests/integration/items_ui.gd` IC-01..IC-09 (the Contacts section at the bottom, the DEBUG refusal, capacity "0 of 40", items with name, kind, quantity and value, exactly 40 of 40 and the refusal, contacts with district and item kinds, the Guild screen unaffected, touch scroll). `mission_rules_ui.gd` MR-13 changed its expected text: the empty Storehouse no longer says "No inventory system yet" but "Empty" and "0 of 40" (an intended change of this card). **Not tested on a device.**

## Owner statements (verbatim)

2027-01-01:

> "Want to generally replace straight gold rewards for district control. You should need to do other missions beyond patrol. Places like market would make sense... But Pearl might make more sense as a place to burglarize. Rich people wouldn't pay protection money really. Suggest some creative rewards for different districts"

2027-01-02 (on the proposal below):

> "These suggestions are accepted."

> "Lowering infamy is done by bribing officials in administrative districts. Need control to do that."

> "Go ahead with all, Including items and contacts"

> "Infamy makes stealthy missions harder. Intel makes them easier."

> "Washer reward lowering infamy is good too"

Earlier owner statements that still apply (full quotes in [section-types-and-yields.md](section-types-and-yields.md), [guild-finances.md](guild-finances.md), [guild-assets.md](guild-assets.md)):

- The Slums give 2 additional recruits per month (2026-12-29).
- "If you hold the docks you get 30 gold a month" (2026-12-29).
- The Headquarters grants 80 gold a month (2026-12-30).
- The Traveller's Hearth grants Intel in a random district every month (2026-12-31).
- The Docks run Contact Supplier (a supplier contact for certain types of items), then Smuggle (an agent or two man the district; on completion you get an item from a contact; contact first). Gates may run docks-like missions. Fence Items = sell items discreetly. Purchase Contraband = exchange money for contraband items. Burglary = a larger amount of money AND items. Heist = a significant item. Storehouses hold items.
- "Districts that provide extra recruits may provide recruits at level 2 with an additional skill."

## The accepted proposal (all 35 districts ACCEPTED, 2027-01-02)

Source: the concierge's district reward proposal v2 of 2027-01-01, accepted by the owner ("These suggestions are accepted."). Copied from it without cuts. Mission names are the proposal's. Amounts are the proposal's, all MOCK. Three entries are read with a choice: the **Market**, **Pearl** and **Moonstone** lines, read as in readings 4 and 5. Everything else is accepted as written.

The proposal's idea, recorded: control becomes an enabler, not a paycheck; gold comes from missions whose payout depends on the district (wealth multiplier by type); perks use systems that exist today (recruits, intel, success chance, failure score, recovery times, costs, XP); anything marked NEW needs a system that does not exist yet.

**Gate and trade**

- North Gate (ACCEPTED): NEW contacts. Make Contact and Smuggle like the docks. Held: Smuggle takes 25% fewer days.
- Main Gate (ACCEPTED): one extra hire candidate each month (travellers arrive). Missions as North Gate.
- South Gate (ACCEPTED): as North Gate; held: Make Contact succeeds more often (+10).
- Traveller's Hearth (ACCEPTED): owner: +1 intel in a random district each month. Mission: Loosen Tongues (+1 intel).
- Market (ACCEPTED): Shakedown is the gold source; payout rises with control (owner: needs high control).
- Off Market (ACCEPTED): Fence Items pays 50% more. Mission: Broker a Stolen-Goods Auction.
- Docks (ACCEPTED): owner: Make Contact, then Smuggle. Held: Smuggle +10 chance. Owner's 30 gold a month stays (chosen; still desired? open).
- Smugglers' Shore (ACCEPTED): NEW items. Smuggle missions here yield a contraband item. Held: a drop each month.
- Marina (ACCEPTED): getaway boats: failure score +10 for missions in Coast and Docks districts.
- Warehouse (ACCEPTED): Establish Storehouse costs half. Mission: Raid a Shipment.
- Potters' Rise (ACCEPTED): Establish Safehouse costs half (kilns hide things). Mission: Hide Loot in the Kilns.

**Craft and homes**

- Artisans District (ACCEPTED): custom tools: +10 chance for Burglary and Heist.
- Smiths (ACCEPTED): weapons: +10 chance for Root Out Enemy Holding and Call in Hit.
- Washer District (ACCEPTED): NEW infamy reduction. Mission: Launder the Evidence (costs 20 gold, infamy -1). Built into the spec (owner, 2027-01-02: "Washer reward lowering infamy is good too").
- Big Hill (ACCEPTED): mentors: +25% XP for missions run by characters here.
- The Heights (ACCEPTED): rich merchants: Blackmail and Fence Items pay 50% more.
- Northreach (ACCEPTED): new housing: +1 recruit a month (migrants).
- The Stretch (ACCEPTED): working-class graduates: +1 recruit a month at level 2 with a second skill (owner's idea for district recruits; wage 25).
- Basin (ACCEPTED): off-duty soldiers: a hire candidate with a Combat skill each month.
- South Shore (ACCEPTED): guild lodging: wages -10% (rounded down).
- Mist View (ACCEPTED): mist cover: failure score +10 for missions here and next door.
- Oerwall (ACCEPTED): old wall tunnels. Mission: Explore the Tunnels (+1 intel in two neighbouring districts).
- The Brambles (ACCEPTED): thorn hedges: your Safehouses here give +30 instead of +20.
- Commons (ACCEPTED): herbalists and fresh air: wounded characters recover in half the time.
- Slums (ACCEPTED): owner: 2 extra recruits a month; Pickpocket allowed.

**Wealth, faith, power**

- Pearl (ACCEPTED): no protection money. Burglary and Heist pay x2; held: +20 chance there (inside informants). Mission: Rob a Merchant Prince.
- Moonstone (ACCEPTED): wealthy clerics with secrets: Blackmail pays x2. Mission: Learn the Confessional.
- Temple (ACCEPTED): wounded recover in half the time. Mission: Rob the Collection Plate.
- Academy (ACCEPTED): level-up fee 20 -> 10. Mission: Steal a Rare Tome (bonus XP). Scry stays here.
- Citadel (ACCEPTED): clerks on your payroll: Bribe Guards gains +5 control anywhere. Mission: Steal Archive Records (+2 intel in one district). Also offers Bribe Officials (reading 7).
- Old Guard (ACCEPTED): the jail: imprisoned characters freed in half the time. Mission: Jailbreak (frees one). Also offers Bribe Officials (reading 7).
- Ironhold (ACCEPTED): guards on your side: failure score +10 on all your missions. Mission: Steal the Armoury Keys.
- Watch Cliffs (ACCEPTED): harbour guns look away: Smuggle +10 at Docks, Marina, Smugglers' Shore.
- Bridge (ACCEPTED): you watch who crosses: Patrol gains +50% in neighbouring districts.
- North Lighthouse (ACCEPTED): the beacon sees the coast: rival operations in Coast and Docks districts give you a level 2 notice for free.

Needs a new system (proposal, now accepted): items and contacts (Smugglers' Shore, the gates, Docks); perks that change costs, recovery times or payouts need new data fields (small). The infamy reduction (Washer District, Launder the Evidence) and Bribe Officials are the two ways to lower infamy.

## Perk vocabulary (chosen)

A **perk** is a row: the district id it belongs to, a kind, an amount and a scope (which missions, which districts). All perk numbers are MOCK data in `district_perks.json` (data-model.md).

| Kind | Unit | Scope examples | Stacks |
|---|---|---|---|
| Mission chance bonus | points added to the success chance | Smuggle (Docks, Watch Cliffs); Burglary and Heist (Artisans); Burglary and Heist in Pearl | adds |
| Failure score bonus | points added to the score that decides negative effects | Marina (Coast and Docks districts); Mist View (here and neighbours); Ironhold (all) | adds; the total stays capped at 100 as today |
| Payout scale | multiplier on a mission's gold | Blackmail and Fence Items (The Heights); Fence Items (Off Market) | multiplies |
| Control gain bonus | flat points (Citadel: Bribe Guards +5 anywhere) or a percent (Bridge: Patrol +50% in neighbours, a scale) | named missions, named districts | flat adds; percent multiplies |
| XP bonus | percent of a mission's XP (Big Hill +25% for missions run by characters here) | characters in the district | multiplies |
| Cost scale | multiplier on: Establish Storehouse (Warehouse 0.5), Establish Safehouse (Potters' Rise 0.5), level-up fee (Academy 0.5, 20 becomes 10), wages (South Shore 0.9, rounded down) | the guild | multiplies |
| Recovery time scale | multiplier on days to recover: wounded (Commons, Temple 0.5), imprisoned (Old Guard 0.5) | the guild's characters | multiplies |
| Extra recruits or hire candidates | count, with a level and a skill kind when stated | Slums 2; Northreach 1; Main Gate 1; The Stretch 1 at level 2 with a second skill; Basin 1 with a Combat skill | adds |
| Intel grant | +N intel in a random district each month (Hearth) | monthly | adds |
| Free level 2 notices | rival operations in the named districts give a level 2 notice without intel there (North Lighthouse: Coast and Docks districts) | type list | any one holder suffices |
| Safehouse bonus scale | multiplier on the Safehouse failure bonus (The Brambles: 20 becomes 30, scale 1.5) | Safehouses in that district | multiplies |
| Unique district missions | a mission offered only in that district, with its effect (table below) | the district | n/a |
| Mission duration scale (added) | multiplier on days (North Gate: Smuggle x0.75) | named missions | multiplies |
| Monthly item drop (added) | an item each month (Smugglers' Shore) | monthly, needs the items system | adds |

Rounding (chosen): gold amounts round down to whole gold; days round up to whole days; XP as today (hundredths, up).

## Stacking rules (chosen)

1. Only **held** districts give perks. Losing control removes the perk at once.
2. Bonuses of the same kind **add** (two +10 chance perks give +10 + 10). Scales **multiply** (two recovery scales of 0.5 give 0.25).
3. The chance total (formula, perks, the stealthy modifier below) is **clamped 0 to 100** last.
4. Payout order: `rewardGold` x district type multiplier x perk payout scales, rounded down.
5. The Safehouse bonus scale multiplies the Safehouse's 20; the failure score stays capped at 100.

## Mission modifiers (the list of what changes a mission)

1. The owner's formula terms ([mission-resolution.md](mission-resolution.md)).
2. Perks of held districts (this file).
3. **Infamy and intel on stealthy missions** (owner, 2027-01-02, verbatim, the first defined effect of infamy):

> "Infamy makes stealthy missions harder. Intel makes them easier."

BUILT 2027-01-02 ([mission-resolution.md](mission-resolution.md) "Infamy and intel on stealthy missions"). Chosen reading, MOCK: a mission flag `stealthy`; the chance changes by **-2 per infamy point** (0 to 10, so at most -20) and **+4 per intel level** the guild has in the district (0 to 5, so at most +20); it applies to every guild that runs the mission (rivals too); which missions are stealthy is not stated (a chosen MOCK list of 11 is built, [missions.md](missions.md)). It is added to the chance before the 0 to 100 clamp.

## Launder the Evidence (BUILT on card 4, 2027-01-02)

Owner, 2027-01-02, verbatim: "Washer reward lowering infamy is good too". The proposal entry for the Washer District is therefore accepted as written and IS built into the spec: the mission **Launder the Evidence**, offered only in the Washer District (`washer_district`) and only to a guild that holds it (chosen, same rule as Bribe Officials; otherwise locked "Need control of this district"). Cost 20 gold charged at start (from the proposal, MOCK), success lowers the guild infamy by 1 (floor 0); other numbers (skill, team, days) MOCK, chosen by the build card. It is a second way to lower infamy besides Bribe Officials. REQ-063.

## Bribe Officials (BUILT on card 4, 2027-01-02)

Offered only in **Citadel** and **Old Guard**, listed by district id, and only to a guild that holds the district (otherwise listed locked "Need control of this district"). MOCK: 40 gold charged at start (refused with "Not enough gold (need 40)"), Persuasion 1, team 1, 20 days. Success lowers the guild's infamy by 1 (floor 0, `GuildState.ChangeInfamy(-1)`). Failure uses the usual outcomes and the usual +1 infamy unless Clean Getaway. It is not Bribe Guards, which raises control.

## Unique district missions (effects from the proposal; BUILT on card 4 without items, the table as built is in [missions.md](missions.md))

| Mission | District | Effect |
|---|---|---|
| Loosen Tongues | Traveller's Hearth | +1 intel (in the district) |
| Broker a Stolen-Goods Auction | Off Market | sells items (Fence Items style); amount MOCK |
| Raid a Shipment | Warehouse | items and gold; amounts MOCK |
| Hide Loot in the Kilns | Potters' Rise | effect not stated in the proposal; open |
| Explore the Tunnels | Oerwall | +1 intel in two neighbouring districts |
| Rob a Merchant Prince | Pearl | gold (Noble x2) and an item; amounts MOCK |
| Learn the Confessional | Moonstone | a Blackmail-style yield; amounts MOCK |
| Rob the Collection Plate | Temple | gold; amount MOCK |
| Steal a Rare Tome | Academy | an item and bonus XP |
| Steal Archive Records | Citadel | +2 intel in one district |
| Jailbreak | Old Guard | frees one imprisoned character |
| Steal the Armoury Keys | Ironhold | effect not stated in the proposal; open |
| Bribe Officials | Citadel, Old Guard | infamy -1 (above) |
| Launder the Evidence | Washer District | infamy -1 (above); 20 gold, must hold the district |

## Per-district table (all 35, id as in `tor_caelis.json`; every number MOCK)

Type multiplier: Noble x2, Slums x0.5, every other type x1. Status of every row: ACCEPTED.

| District (id, type) | Payout x | Held perk | Unique mission |
|---|---|---|---|
| North Gate (`north_gate`, Gate) | 1 | Smuggle takes 25% fewer days | Make Contact, Smuggle (docks-like) |
| Main Gate (`main_gate`, Gate) | 1 | +1 hire candidate a month | as North Gate |
| South Gate (`south_gate`, Gate) | 1 | Make Contact +10 chance | as North Gate |
| Traveller's Hearth (`travellers_hearth`, Inns) | 1 | +1 intel in a random district a month | Loosen Tongues |
| Market (`market`, Market) | 1 | none; Shakedown payout rises with control | none |
| Off Market (`off_market`, BlackMarket) | 1 | Fence Items payout x1.5 | Broker a Stolen-Goods Auction |
| Docks (`docks`, Docks) | 1 | Smuggle +10 chance; 30 gold a month | Make Contact, Smuggle (owner) |
| Smugglers' Shore (`smugglers_shore`, Coast) | 1 | a contraband item drop each month; Smuggle here yields a contraband item | none |
| Marina (`marina`, Coast) | 1 | failure score +10 in Coast and Docks districts | none |
| Warehouse (`warehouse`, Warehouses) | 1 | Establish Storehouse cost x0.5 | Raid a Shipment |
| Potters' Rise (`potters_rise`, Craft) | 1 | Establish Safehouse cost x0.5 | Hide Loot in the Kilns |
| Artisans District (`artisans_district`, Craft) | 1 | Burglary and Heist +10 chance | none |
| Smiths (`smiths`, Craft) | 1 | Root Out Enemy Holding and Call in Hit +10 chance | none |
| Washer District (`washer_district`, Craft) | 1 | none | Launder the Evidence (owner: infamy -1, 20 gold, must hold) |
| Big Hill (`big_hill`, Residential) | 1 | +25% XP for missions run by characters here | none |
| The Heights (`the_heights`, Residential) | 1 | Blackmail and Fence Items payout x1.5 | none |
| Northreach (`northreach`, Residential) | 1 | +1 recruit a month | none |
| The Stretch (`the_stretch`, Residential) | 1 | +1 recruit a month, level 2, a second skill | none |
| Basin (`basin`, Residential) | 1 | a hire candidate with a Combat skill each month | none |
| South Shore (`south_shore`, Residential) | 1 | wages x0.9, rounded down | none |
| Mist View (`mist_view`, Residential) | 1 | failure score +10 here and in neighbours | none |
| Oerwall (`oerwall`, Residential) | 1 | none | Explore the Tunnels |
| The Brambles (`the_brambles`, Residential) | 1 | Safehouse bonus x1.5 (30) here | none |
| Commons (`commons`, Park) | 1 | wounded recover in half the time | none |
| Slums (`slums`, Slums) | 0.5 | +2 recruits a month (owner) | none (Pickpocket allowed) |
| Pearl (`pearl`, Noble) | 2 | Burglary and Heist +20 chance in Pearl | Rob a Merchant Prince |
| Moonstone (`moonstone`, Noble) | 2 | Blackmail payout x2 (perk, built on card 2, on top of the Noble multiplier) | Learn the Confessional |
| Temple (`temple`, Temple) | 1 | wounded recover in half the time | Rob the Collection Plate |
| Academy (`academy`, Academy) | 1 | level-up fee x0.5 | Steal a Rare Tome |
| Citadel (`citadel`, Civic) | 1 | Bribe Guards +5 control anywhere | Steal Archive Records; Bribe Officials |
| Old Guard (`old_guard`, Noble) | 2 | imprisoned freed in half the time | Jailbreak; Bribe Officials |
| Ironhold (`ironhold`, Military) | 1 | failure score +10 on all your missions | Steal the Armoury Keys |
| Watch Cliffs (`watch_cliffs`, Military) | 1 | Smuggle +10 at Docks, Marina, Smugglers' Shore | none |
| Bridge (`bridge`, Residential) | 1 | Patrol control gain x1.5 in neighbouring districts | none |
| North Lighthouse (`north_lighthouse`, Coast) | 1 | free level 2 notices for rival operations in Coast and Docks districts | none |
| Headquarters (a holding, not a district) | n/a | 80 gold a month (owner) | n/a |

That is 35 district rows plus the Headquarters line. (Old Guard's type in the shipped map is Noble; the owner describes it as administrative elites.)

## Items and contacts (high level; chosen design; the system is BUILT on card 5 of 7, see above and [guild-assets.md](guild-assets.md); the missions that use it come on card 6)

- **Item:** a catalogue entry (id, name, category such as contraband, stolen goods or a significant item, a MOCK gold value). Items live in a guild's **Storehouses** ([guild-assets.md](guild-assets.md)). Sources: Smuggle (from a contact), Burglary (money and items), Heist (a significant item), Purchase Contraband (money for an item), Raid a Shipment, Rob a Merchant Prince, Steal a Rare Tome, the monthly drop at Smugglers' Shore. Sinks: Fence Items and Broker a Stolen-Goods Auction (gold from the item's value).
- **Contact:** a guild's supplier contact, made by Make Contact with Supplier (owner: "Contact Supplier"), covering certain item categories. Smuggle needs a contact first and gives an item from a contact the guild has (owner).
- **Not decided, for the items card and the owner:** catalogue, values, capacity, what happens with no Storehouse, whether items have uses, which district holds which contact.

## Requirements and data

Requirements: REQ-063 (infamy is lowered by bribing officials), REQ-064 (infamy and intel and stealthy missions), REQ-065 (Storehouses hold items), REQ-066 (a supplier contact is for certain types of items); the stated Slums, Docks and Headquarters rules stay REQ-024, REQ-025, REQ-053 ([requirements.md](../spec/requirements.md)). Data: [data-model.md](../design/data-model.md) "District perks, items and contacts". Related: [section-types-and-yields.md](section-types-and-yields.md), [districts.md](districts.md), [missions.md](missions.md), [mission-resolution.md](mission-resolution.md), [guild-finances.md](guild-finances.md), [guild-assets.md](guild-assets.md), [infamy.md](infamy.md), [intel-levels.md](intel-levels.md), [victory-and-rivals.md](victory-and-rivals.md).

## Open questions

Mirrored in [open-questions.md](../notes/open-questions.md) item 1r.
