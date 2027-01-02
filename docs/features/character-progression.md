# Character Progression

**Status:** Draft

## Summary

How characters gain levels and skills, and the level-up screen. Owner statements of 2026-12-28 are recorded verbatim; every interpretation is marked "chosen, owner may change". Since 2027-01-01 levels come from **experience points shared among the mission's participants** and a level-up costs 20 gold (sections "Experience points" and "Level-up fee" below). **Built so far (2026-12-28): the rules as pure logic in `src/AdventurersGuild.Core` (`Progression.cs`, `Skills.cs`, data in `Data/skills.json`) with unit tests, and the UI on top of it: level, mission counts and the green arrow button on the Guild rows, the level-up screen, and the temporary DEBUG control (see "Built UI" below). Tested headless only, not on a device.**

## Owner Statements

- Levels and counts (owner, 2026-12-28), verbatim: "Characters have a level and a running count of missions attempted and missions successfully completed. Characters gain a level when they successfully complete missions, scaling per fibbonacci sequence. So to gain a level at level 1, successfully complete 1 mission. To gain the next level, you must successfully complete 2. Then 3, 5, 8, 13, 21, 34, 55. Repeat at 55, but realistically I don't think it will get to that point in a game."
- Level-up screen (owner, 2026-12-28), verbatim: "When a character earns a level, put a button with a green upward arrow on their profile row in the guild screen that lists characters. Clicking that button opens a screen that shows the information from the listing at the top and then lists all skills below. Skills have up to three levels. Show a circle for each level next to each skill and fill in with dark blue if the character already has that skill at that level. Click on a skill name to level it up. Have save and cancel buttons pinned to the bottom of the screen."
- Skill requirements (owner, 2026-12-28), verbatim: "Skills have a stat basis. To take the first level in a skill you must have 10 in the relevant stat. Second requires 13, third 16. You have to take level 1 before level 2 before level 3 of course."

- Stat growth (owner, 2026-12-28), verbatim: "Status growth is a no - perhaps you could obtain an item or something to grant an extra point to be allocated but for now stats are static after the character is initially generated."

Recorded: **stat growth: none.** Stats are static after the character is generated. A future item that grants an extra point to allocate is only something the owner suggested ("perhaps"); it is not a rule, nothing is designed and nothing is built.

The skill list with stat basis is in [characters.md](characters.md).

**Wage follows the level (2026-12-30, owner, [characters.md](characters.md)):** a character's monthly wage is 20 + 5 per level past 1, read from the current level, so a level-up raises the next month-end payment (built, `WagePolicy`; the level-up screen and the Guild row show the current wage).

### Owner statement: experience for successful missions (2027-01-01, verbatim; BUILT 2027-01-01)

> "Split experience for successful missions across all characters that took part. If a mission requires 2 skills, it now rewards 2 successes. If it requires skills above level 1, each level rewards an additional point. Each "warm body" extra character required adds a point as well. This is all for just the required items not the optional ones. If a mission requires thievery level 3 and intimidation level 1, it would be 4 points. If a single character covered both skills, they could possibly earn 4 points worth on their own. If you put 4 characters on a patrol, they would each only get 0.25 though."

### Owner statements of 2027-01-01, later (verbatim; BUILT 2027-01-01)

> "Round up instead of down so that if I send 3 characters on patrol 3 times, they all level up."

> "The idea was to dilute the split - otherwise it was way too easy to level people up by throwing them on missions as extra characters."

> "Add a gold charge for leveling up - 20 gold"

These supersede the first readings of the experience card (share rounded down; "do extras dilute" as an open question; no fee).

### Owner statement of 2027-01-01 recorded with the same card (verbatim)

> "Default to 2 starting characters - one still has gather info and 160 starting gold."

(Built by an earlier card, see [new-game.md](new-game.md). The roles statement follows below.)

## Experience points (built 2027-01-01; chosen readings marked, owner may change)

The level thresholds 1, 2, 3, 5, 8, 13, 21, 34, 55, 55 (owner 2026-12-28) are unchanged. They now count **experience points since the last level-up** instead of successful missions. Experience is a `decimal` (never floating point), so four shares of 0.25 are exactly 1.

**1. The mission's points (its XP value), from REQUIRED items only** (owner: "just the required items not the optional ones"):

- +1 for each required skill (owner: "If a mission requires 2 skills, it now rewards 2 successes");
- +1 for each level of each required skill above level 1 (owner: "each level rewards an additional point"; a skill required at level 3 adds 2);
- +1 for each required "warm body" (owner: "Each 'warm body' extra character required adds a point"). **Chosen formula:** `warmBodies = max(0, teamMin - number of distinct required skills)`. A mission with no skill requirements is worth `teamMin` points (Patrol, team 1: 1 point).
- Optional skills add nothing. Characters the player adds beyond the required team (up to 3 extras) add no points.

Owner's worked example: Thievery 3 plus Intimidation 1 is 2 skills + 2 levels above 1 = 4 points (teamMin 2 equals the 2 skills, so no warm bodies). The value is computed from the existing mission data (`requirements`, `teamMin`), no new field: `ExperienceRules.MissionPoints`. Table of all missions: [mission-resolution.md](mission-resolution.md) "Experience points of each mission".

**2. The split.** On success the points are divided equally among ALL characters that took part, required and extra. Each share is the points divided by the number of participants, **rounded up to two decimals** (owner: "Round up instead of down so that if I send 3 characters on patrol 3 times, they all level up."; the 0.01 precision is chosen). Decimal arithmetic, `Math.Ceiling` on hundredths (`ExperienceRules.Share`).

| Case | Each participant gets |
|---|---|
| 4 characters on a 1-point Patrol (owner) | exactly 0.25 |
| 3 characters on a 1-point Patrol | 0.34 (1/3 rounded up); three patrols give 1.02, so all three level up (owner) |
| 2 characters on a 3-point mission | 1.5 |
| 1 character on a 4-point mission (owner: "could possibly earn 4 points worth on their own") | 4 |

The shares may add up to more than the mission's value, by at most 0.01 per participant (intended; owner's rounding). **Dilution is intended** (owner: "The idea was to dilute the split - otherwise it was way too easy to level people up by throwing them on missions as extra characters."): extras count as participants and add no points, so each extra lowers everyone's share. A failed mission gives no experience (chosen, as before: the attempt is still counted).

**3. Progression data.** `CharacterProgression.ExperienceSinceLevelUp` (decimal) replaces `SuccessesSinceLevelUp`. It compares against the threshold of the current level; the **excess carries over** (1.5 points at a threshold of 1 gives the level and keeps 0.5). While the experience reaches the threshold the level rises and one more level-up becomes pending, so one success can give **several** levels (chosen; 4 points to a new hire: level 3, 2 pending, 1 carried). `MissionsSucceeded` stays a whole-number count of successful missions the character took part in (a share of 0.25 still counts as one success), `MissionsAttempted` a count of attempts.

**4. Display.** Guild row and level-up screen header (same card): a line `XP 1.25 of 3` (up to 2 decimals, trailing zeros trimmed, `XpLabel`) under the level and counts line, which keeps its old text. The result card of a success lists each participant's share (`Mira +0.5 XP`) and the level-ups (`Mira can level up (Guild screen)`, `... can level up 2 times ...`). The mission dialog shows `XP value: 4 (shared among the team)` (`XpValueLabel`, required items only).

**5. DEBUG controls** (`+1 attempt`, `+1 attempt, success (1 XP)`) award 1 point on a success (chosen; the button says so), so the thresholds behave as before when used.

**6. Rivals.** The same rule applies to the rivals' characters (their missions run through the same `MissionRunner`), so they gain experience and levels (their wages follow the level). Their skills are not chosen by a player: at each month end (`RivalMonthEnd`), after wages and hiring, a rival spends each pending level-up on a **random legal skill level** (any skill `SkillRules.CanTake` allows) drawn with a Random seeded from the world seed, the rival's index, year and month (chosen). Before this card rivals never spent level-ups.

## Level-up fee (owner 2027-01-01: "Add a gold charge for leveling up - 20 gold"; built)

Chosen readings, owner may change:

- The fee is **20 gold per skill level taken** (per pending level-up spent), charged when the player presses **Save**: not for each tap, not when a level is earned, not on Cancel. The number is data: `Data/progression.json` (`levelUpGold`: 20, `ProgressionSettings`).
- The level-up screen shows `Cost: 20 gold per level` and the running total of the draft (`Draft cost: 40 gold`). A draft of 3 levels costs 60.
- Tapping a skill when the draft's cost with that level would exceed the guild's gold is refused with the row reason `Not enough gold (need N)`; the pending level-up stays pending. Save is disabled with the same reason (`Not enough gold (need N)`, shown above the footer) when the draft costs more than the gold (for example a month end spent it while the screen was open).
- The level (the number) still rises from experience; only taking the skill level costs gold. Gold goes down through the guild state (`GuildState.Pay`, `LevelUps.Save`), never below 0. No effect on infamy.
- **Rivals** pay the same fee from their own gold. A rival that cannot pay keeps the level-up pending and tries again at each month end.

### Owner statement: characters have no role (2027-01-01, verbatim)

> "They have roles assigned to them like Fence or Strong-Arm looks like. Remove those. They don't seem to line up with skills or stats."

The Guild row, and the level-up screen card that repeats it, therefore show the status line alone where they showed "role · status" (details in [characters.md](characters.md)).

## Requirements Satisfied

REQ-008, REQ-009, REQ-010, REQ-011

## Behaviour

### Earning a level

Owner-stated: a character gains a level by successfully completing missions, following 1, 2, 3, 5, 8, 13, 21, 34, 55 and then repeating at 55. Table and chosen readings (counted since the previous level-up, start at level 1, no maximum level): [characters.md](characters.md) "Levels and mission counts".

Chosen, owner may change: each level earned adds one **pending level-up** to the character. A pending level-up is spent by taking one skill level (one click on one skill) on the level-up screen. Reason: the owner did not say how many skill levels a level grants.

### The level-up button

Owner-stated: when a character earns a level, a button with a green upward arrow appears on the character's row in the Guild screen. Chosen, owner may change: the button stays visible while the character has one or more pending level-ups (unspent level-ups stay pending) and disappears when none are left. See [guild-roster.md](guild-roster.md).

### The level-up screen

Owner-stated: tapping the button opens a screen that shows the information from the Guild listing at the top and all skills below. Each skill has up to three levels, shown as a circle per level next to the skill, filled dark blue where the character already has that level. Clicking a skill's name levels it up. Save and Cancel buttons are pinned to the bottom of the screen.

Chosen, owner may change:

- Top: the same content as the Guild listing row (portrait, name, status, wage, six stat scores), plus the number of pending level-ups.
- Skills: one row per skill of the 24-skill list, with its stat basis. Three circles per row, outline only for levels not held, dark blue fill for held levels.
- A click on a skill name takes its next level if all hold: the character has a pending level-up not yet used on this screen; the lower skill levels are held; the stat is at least 10 / 13 / 16 for skill level 1 / 2 / 3; the skill is below level 3. The circle fills at once, as a pending change.
- A skill that fails a rule is greyed and shows the reason (for example "Needs Dex 13 (has 11)"), **but the skill name and its stat are always shown and never covered** (owner report 2027-01-01 below; the reason used to be laid over the name in the mission dialog's style, which hid which skill the row was).

**Owner report, 2027-01-01, verbatim:** "In the level up screen, you can't read the skill name if there is a stat problem keeping you from taking that skill. I still want to be able to see what skill it is. See screenshot."

Reading (chosen, owner may change): every row shows `Name (Stat)` on its first line, for example `Disguise (Cha)`, on every row including held and blocked ones. A row that cannot be taken shows that line dimmed (`StoneTheme.DimText`, at least 4.5:1 contrast against the greyed row, so it stays fully legible) and the reason on a second line under it in the warning colour. Tapping a blocked row still does nothing. Rules, held skills, the gold-ringed draft circles and the level-up counter are unchanged.
- Changes are staged. **Save** commits them (skill levels updated, pending level-ups reduced by the number spent) and closes the screen. **Cancel** discards them and closes it. Both buttons stay on screen at the bottom while the skill list scrolls.

### Debug control (temporary)

Mission attempt and success counts have no source until the owner decides mission resolution (see [missions.md](missions.md)). So the level-up flow can be exercised, debug builds carry a clearly labelled **DEBUG** control that records one mission attempt on a character and optionally one success. It does not resolve missions, calculate success or give rewards. It must not exist in release builds and is to be removed once mission resolution exists.

Built (chosen layout): on every Guild row, a line `DEBUG` with two small buttons, `+1 attempt` (`DebugAttemptButton`, `RecordMission(false)`) and `+1 attempt, success (1 XP)` (`DebugSuccessButton`, `RecordMission(true, 1)`, one experience point since 2027-01-01). It exists only when `OS.IsDebugBuild()` is true, so an export-release build does not create it. **To remove:** delete the code between the `DEBUG-ONLY` comment markers in `game/scripts/lists/GuildScreen.cs` (the block in `MakeRow`, `MakeDebugControl`, `DebugButton`, `RecordDebug`), the three DEBUG names in the LS-01 filter of `tests/integration/lists_screens.gd`, cases LU-12..LU-14 of `tests/integration/level_up_flow.gd` (which use it to earn levels) and this section. The release behaviour (the DEBUG buttons not existing) has not been run, only reasoned from the `IsDebugBuild` check.

## Built UI (2026-12-28; details chosen, owner may change)

Code in `game/scripts/lists/`: `GuildScreen.cs` (row, arrow button, DEBUG control), `LevelUpScreen.cs`, `LevelUpWidgets.cs` (`GreenUpArrow`, `SkillCircle`). All character values are MOCK. **Not tested on a device**; checked only with headless Godot and pushed input events (`tests/integration/level_up_flow.gd`, LU-01..LU-15, see [`../integration-tests/character-progression.md`](../integration-tests/character-progression.md)).

- **Guild row.** Under the status line, one line `Level 3 · Missions: 6 attempted, 4 succeeded` (`ProgressLabel`). When the character has one or more pending level-ups, a stone button (`LevelUpButton`, 56 px wide like the portrait and 48 px high, above the 44 px touch minimum) sits directly under the portrait in the left column of the row (moved there 2026-12-29 by owner request, so the right side is never squeezed). Its green upward arrow is drawn in code (`GreenUpArrow`: triangle head and shaft with a dark outline, no image file). The button disappears when no level-up is pending.
- **Opening.** The button replaces the whole Guild list with the level-up screen (full replacement, not a modal; chosen). The status bar and tab bar stay. Pressing the button twice opens one screen. Leaving the Guild tab with the screen open drops the unsaved choices, like Cancel.
- **Top of the screen.** Heading "Level up", `Level-ups to spend: N` (the pending level-ups minus the ones used in the draft), then the same card as the Guild row (portrait, name, wage, status, level and counts, six stats, skill chips; the chips show saved skills only).
- **Skill list.** All 24 skills in the order of `skills.json`, one row (a button, 68 px high since 2027-01-01, was 60; never below the 44 px touch height) each: first line the skill name and its stat (`Acrobatics (Dex)`), second line (only when the row cannot be taken) the reason, and three circles on the right. Empty ring = level not held; filled dark blue (`SkillCircle.DarkBlue`) = held and saved; filled dark blue with a gold ring and the stat reading `(Dex) · unsaved` = taken on this screen, not saved. The whole row is the tap target (the name is part of it); the owner said to click the skill name.
- **Taking a level.** A tap on an allowed row stages the next skill level in a `LevelUpDraft` (Core) and uses up one pending level-up. A row that `CanTake` refuses is disabled and greyed: the name and stat (`NameLabel`, `StatLabel`) stay on the first line in the dimmed colour `StoneTheme.DimText` (`b3a98f`, about 5:1 on the greyed row), and the reason (`ReasonLabel`, warning colour, 12 px) sits on a second line under them; nothing is laid over the name (2027-01-01 change, owner report above; the earlier dark `ReasonBand` over the left 64 % of the row is gone). The circles on the right stay visible. Reasons are the Core ones: `Needs Dex 13 (has 11)`, `Already at level 3`, `No pending level-up`. When nothing is left to spend every row is greyed.
- **Save and Cancel.** In a footer outside the scroll area, so they never scroll away. The footer is the bottom of the screen area inside the safe area margin (8 px from the bottom edge of the content area, above the tab bar), both at least 44 px high. Save (gold) writes the draft to the MOCK character (`Commit`) and returns to the Guild list; Cancel (`Cancel`) discards and returns. The list is rebuilt, so the arrow is gone when no level-up is pending.
- **Not built (open):** undoing one staged choice, a confirm on Cancel with unsaved changes, animation.

## Logic (built, Core)

- `SkillCatalogue`: the 24 skills and their `Stat` (enum Str, Dex, Con, Int, Wis, Cha) read from `src/AdventurersGuild.Core/Data/skills.json`, embedded in the assembly. The list is data, not code.
- `LevelThresholds.ExperienceNeeded(level)` (was `SuccessesNeeded`): 1, 2, 3, 5, 8, 13, 21, 34, 55 for levels 1 to 9, then 55 for every later level (chosen reading, see characters.md). Now experience points, not successes (see "Experience points" above).
- `CharacterProgression` (immutable): level, missions attempted, missions succeeded, experience since the last level-up (decimal), pending level-ups, skill levels (0 to 3, by skill name). `RecordMission(success, experience = 1)` adds one attempt, and on success one success and the experience; while the experience reaches the threshold the threshold is taken off, the level rises and one level-up becomes pending (several per call are possible, the excess carries over). A failure adds nothing but the attempt. Unspent pending level-ups accumulate. `NewHire()` is level 1 with all counts 0.
- `ExperienceRules` (`MissionPoints`, `Share`, `Format`), `ProgressionSettings` (the fee), `LevelUps` (`Save`: charge and store together; `SpendForRival`) in `Progression.cs` and `LevelUps.cs`.
- `SkillRules.CanTake(scores, character, catalogue, skill)` returns allowed, or a reason. Reason order (chosen): unknown skill; `Already at level 3`; `Needs Dex 13 (has 11)` (stat for the next level: 10, 13, 16); `No pending level-up`. The stat comes before "no pending" so a skill's own restriction still shows when nothing can be spent. `CanTakeLevel` adds, for an explicit level, `Needs Stealth 1 first` (previous level not held) and `Already has Stealth 2`. `Take` spends one pending level-up and raises that skill by one level.
- `LevelUpDraft` (Save/Cancel): `Take` stages choices against the pending level-ups without changing the character; `Commit()` (Save) returns the progression with all choices applied; `Cancel()` drops them and returns the original. Staging more than the pending count is refused. With a fee and the guild's gold (constructor arguments, default no fee) it also refuses a tap the gold would not cover, exposes `Cost` and `CanSave()`, and `Commit()` throws when the cost exceeds the gold; the payment is made by `LevelUps.Save`. Undoing a single staged choice is not supported (open question). A committed or cancelled draft is closed.
- The Pickpocket skill rule is now the mission requirement (Thievery 1, MOCK; see missions.md); the Core `MissionEligibility` check remains but is no longer used by the UI.
- Generated recruits (`HireGenerator` with a `SkillCatalogue`): owner (2026-12-28) level 1 with ONE random skill at level 1 that their stats allow (stat 10 or more in the skill's stat; Con has no skill). A recruit whose five skill stats are all below 10 gets no skill. The MOCK stat values stay MOCK. Stats never change after generation (owner: no stat growth); nothing in the logic modifies `AbilityScores`.

## Data

Character fields: see [data-model.md](../design/data-model.md) "Character progression".

## Edge Cases

TBD. Owner-stated only: levels are taken in order, at most three levels per skill.

## Open Questions

Not decided by the owner; do not invent answers. Details in [open-questions.md](../notes/open-questions.md) item 1f:

- How many skill levels each character level gives (chosen: one)
- Resolved by the owner (2026-12-28): stats are static after generation, so no stat growth exists and a stat never drops below a skill requirement
- Experience (2027-01-01, all chosen): see [open-questions.md](../notes/open-questions.md) item 1f (rounding is decided by the owner; whether failed missions give partial experience, whether rivals should level up, and the fee reading are open)
- Starting level and skills: owner (2026-12-28) level 1 with one random allowed skill; level 2 recruits with an extra skill from some districts is future work
- Level cap (none chosen)
- What counts as a mission attempt
- Pickpocketing versus Thievery (skill list conflict)
- How a mission succeeds or fails
- Whether a staged skill click can be undone before Save
