# Integration tests: Character Progression (level-up button and screen)

Feature spec: [`docs/features/character-progression.md`](../features/character-progression.md) (Draft), owner statements of 2026-12-28 recorded there verbatim. Rules in Core (levels, `CanTake`, draft) are covered by xUnit (`ProgressionTests`, `GeneratedSkillsTests`); this record covers the UI on top of them.

**Spec basis.** Owner-stated: a button with a green upward arrow on the Guild row of a character who earned a level; it opens a screen with the listing information at the top and all skills below; one circle per skill level, dark blue when held; click a skill name to level it up; Save and Cancel pinned to the bottom; skill levels need stat 10 / 13 / 16, in order, at most three. **Chosen (owner may change), tested as chosen:** one skill level per level earned; greyed row with the reason for a skill that cannot be taken; gold ring and "unsaved" for staged choices; the screen replaces the list; the whole skill row is the tap target; leaving the tab drops staged choices. Mission attempt and success counts have no source (no mission resolution), so they are driven by the temporary DEBUG control (LU-12..LU-14), which is to be removed with it. All character values (stats, counts, pending level-ups) are MOCK.

**Tested:** branch `aglvui` on `hermes` 7f579ce, 2026-12-28, run by the implementer, Linux Mint, Godot 4.3.stable.mono.official.77dcf97d8, .NET SDK 8. Headless uses the dummy renderer and its inflated text metrics: nodes, text, layout and state are real, nothing is drawn. **Not tested on a device**; how the arrow, circles and greyed rows look, and touch scrolling of a list of buttons, are unverified.

## How to run

```bash
dotnet build game
godot --headless --path game --import
godot --headless --path game --script "$PWD/tests/integration/level_up_flow.gd"   # LU-01..LU-15
godot --headless --path game --script "$PWD/tests/integration/lists_screens.gd"   # LS-01 updated: the level-up and DEBUG buttons are allowed on the Guild screen
dotnet test AdventurersGuildCore.sln --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none
```

## Cases

All run in a 390 x 844 viewport; results below are from the run on the commit above (all cases passed on that run).

| ID | Purpose | Steps | Expected (source) | Status |
|---|---|---|---|---|
| LU-01 | Rows show level and mission counts | Open Guild tab; read `ProgressLabel` | `Level 3 · Missions: 6 attempted, 4 succeeded` for Mira (MOCK); every row has a level line (owner statement; wording chosen) | Passed |
| LU-02 | Arrow button only with pending level-ups | Read rows; measure button | Arrow on Mira and Pim (the two MOCK characters starting with a pending level-up), none elsewhere; button 48 x 48 px (touch minimum 44); arrow is a drawn control, no image | Passed |
| LU-03 | Button opens the level-up screen in place of the list | Tap Mira's arrow | Screen open, Guild list hidden, info card has Mira's name, status, level line and six stats like her row, `Level-ups to spend: 1` (owner: info at the top) | Passed |
| LU-04 | All 24 skills with stat and three circles | Count skill rows | 24 rows, each with three circles and a stat label (`(Str)`..`(Cha)`, since 2027-01-01); Melee shows (Str), Alchemy (Int) (owner: skill list) | Passed |
| LU-05 | Circles show held levels | Read circle states for Thievery 3, Stealth 2, Alchemy 0 | held x3; held, held, empty; empty x3 (owner: filled for held levels) | Passed |
| LU-06 | Save and Cancel pinned | Scroll the skill list to the end | Buttons not inside the scroll area, do not move, bottom edge 8 px above the bottom of the screen area, at least 44 px high (owner: pinned to the bottom) | Passed |
| LU-07 | Greyed rows with reasons | Read rows (Mira: Str 8, Dex 17, Int 11) | Melee `Needs Str 10 (has 8)`, Thievery `Already at level 3`, both disabled with the reason line visible (second line under the name, 2027-01-01); Acrobatics and Arcane Spellcasting level 1 enabled (stat rule, owner-stated; look chosen) | Passed |
| LU-08 | Taking a skill stages a draft | Tap Acrobatics, then a greyed row | Circle 1 `draft`, stat label says `(Dex) · unsaved`, pending 0, every row disabled with `No pending level-up`; tapping a greyed row changes nothing | Passed |
| LU-09 | Cancel | Tap Cancel | List shown, screen gone, Mira's skills unchanged, arrow still shown | Passed |
| LU-10 | Save | Open again, take Acrobatics, Save | List shown, Mira has `Acrobatics 1`, her arrow gone, Pim's remains; Pim's screen shows saved circles as held (Persuasion 3, Magic Items 2) and can take Religion 1 (Wis 13) | Passed |
| LU-11 | Double tap | Emit the button signal twice | One level-up screen | Passed |
| LU-12 | DEBUG control (debug build) | Read Brakk's row | `DEBUG` label with `+1 attempt` and `+1 attempt, success` buttons (chosen layout; temporary) | Passed |
| LU-13 | DEBUG attempt | Press `+1 attempt` on Brakk | `Level 1 · Missions: 1 attempted, 0 succeeded`, no arrow | Passed |
| LU-14 | DEBUG success, two level-ups, spend both | One success, then two more; open the screen | Level 2 with arrow after one success (threshold 1, chosen reading); level 3 after two more (threshold 2); `Level-ups to spend: 2`; Melee 3 (Str 17) then Alchemy 1 (Int 10) staged; every row greyed at 0; Save removes the arrow | Passed |
| LU-15 | Leaving the tab drops the draft | Stage Religion for Pim, switch to Hires and back | List shown, Religion not saved, Pim keeps the arrow (chosen) | Passed |

## Pass: skill name always readable (owner report 2027-01-01, run by the implementer, branch `aglunames`)

Report, verbatim: "In the level up screen, you can't read the skill name if there is a stat problem keeping you from taking that skill. I still want to be able to see what skill it is. See screenshot." Script `tests/integration/name_visibility.gd`, at 360x740 and 390x844:

```bash
godot --headless --path game --script "$PWD/tests/integration/name_visibility.gd"                          # CI-style, dummy text metrics
godot --path game --rendering-driver opengl3 --script "$PWD/tests/integration/name_visibility.gd"       # real display: also asserts the row encloses its labels
```

| ID | Case | Expected | Result |
|---|---|---|---|
| NV-01 | Every skill row, before and after spending the only level-up (held, takable, blocked by stat, at the maximum level, "No pending level-up") | Name equals the skill, `(Stat)` shown, both visible; the reason label (when shown) does not overlap the name or stat rectangles; row at least 44 px; (real display only) name, stat and reason inside the row | Passed, headless and real display |
| NV-02 | Contrast (theme colour of the text over the row colour) | Greyed rows: name, stat and reason at least 4.5:1; takable rows: name at least 3:1 (existing look) | Passed |
| NV-03 | Melee (stat-blocked), Thievery (maxed), Acrobatics (takable) | Melee `Combat: Melee Weapons (Str)` with `Needs Str 10 (has 8)`; Thievery keeps its name and three held circles; Acrobatics has no reason line | Passed |
| NV-04 | Tap a blocked row | Circles and the pending counter unchanged | Passed |
| NV-05 | Take Acrobatics | Draft circle, `(Dex) · unsaved`, all rows blocked with `No pending level-up`, names still shown | Passed (at 360x740 headless the list is about 23 px high because of the inflated text metrics, so the take uses the row's `pressed` signal) |
| NV-06..NV-08 | Mission dialog (Pickpocket in Market) at both sizes: Sela (Busy) and Jory (Wounded) | Reason banner kept (owner 2026-12-26); name label visible, not overlapped by the banner or its label, not faded, at least 4.5:1; every row's name visible | Passed |

Findings: (1) the same defect existed in the mission dialog: a real render showed the banner across the middle of the row covering most of "Gunnar the Lame", and the name was also faded to 35 %; fixed (banner under the name, name in `DimText`). (2) "Blocked by order" (`Needs Stealth 1 first`) is a `CanTakeLevel` reason that the screen never reaches (it only asks for the next level), so it cannot appear on a row; "at the maximum level" stands in for it. (3) Not changed, out of scope: the small `HintLabel` stat text on a takable row has about 2.3:1 contrast (60 % parchment on the stone row); the same text style is used all over the UI. (4) The headless text server measures a 20 px font as 60 px high, so geometry that depends on line height (row encloses its labels) is asserted only on a real display. Real render (390x844, Mira's screen, read with the vision tool): every row shows `Name (Stat)`; the blocked Melee row shows the dimmed name and `Needs Str 10 (has 8)` in red below it; with no level-up left every row shows its name and `No pending level-up`; the mission dialog shows "Gunnar the Lame" in grey above the dark "Busy: Burglary in Pearl" band. Not tested on a device.

## Pass 2027-01-01: experience points and the level-up fee (`experience_flow.gd`, XP-01..XP-10)

Spec: [`character-progression.md`](../features/character-progression.md) "Experience points" and "Level-up fee", [`mission-resolution.md`](../features/mission-resolution.md); REQ-059 to REQ-062. Run by the implementer on branch `agxpshare` (headless Godot 4.3 mono, dummy renderer, 390 x 844; missions forced with the DEBUG roll controls; MOCK start roster). The Core rules (every mission's value, the split, rounding, carry-over, several levels, fee arithmetic, rival spending) are xUnit: `ExperienceTests.cs`.

```bash
godot --headless --path game --script "$PWD/tests/integration/experience_flow.gd"   # XP-01..XP-10
```

| ID | Purpose | Expected (source) | Status |
|---|---|---|---|
| XP-01 | The mission dialog shows the XP value | `XP value: 1 (shared among the team)` for Patrol, `XP value: 3 (...)` for Heist (required items only; chosen wording) | Passed |
| XP-02 | 4 characters on a 1-point Patrol | result card lists `<name> +0.25 XP` four times (owner: 0.25 each); Guild rows `XP 0.25 of 1`, `XP 0.25 of 2`, `XP 1.25 of 2`, `XP 1.25 of 3`; counts stay whole (`1 attempted, 1 succeeded`) | Passed |
| XP-03 | 3 characters, 3 patrols | `+0.34 XP` each time (1/3 rounded up), `XP 0.68 of 1` after two, level 2 and `XP 0.02 of 2` after three, third card `can level up`, green arrow (owner: "they all level up") | Passed |
| XP-04 | A failed mission | no XP line on the card, XP unchanged, attempts +1, successes unchanged | Passed |
| XP-05 | Level-up header | same `XP ...` line as the row, `Cost: 20 gold per level`, `Draft cost: 0 gold` | Passed |
| XP-06 | Save charges once per level taken | tap: `Draft cost: 20 gold`, gold unchanged; Save: gold 1000 to 980; arrow gone | Passed |
| XP-07 | Cancel charges nothing | gold unchanged, level-up still pending | Passed |
| XP-08 | Too little gold (10) | rows show `Not enough gold (need 20)`, a tap stages nothing, pending stays 1, gold stays 10 | Passed |
| XP-09 | Draft total and payment | `Draft cost: 20 gold` for one level, Save takes exactly that (totals of 2 and 3 levels: xUnit) | Passed |
| XP-10 | DEBUG success button | labelled `+1 attempt, success (1 XP)` | Passed |

Observations: the scripts that read `ProgressLabel` (`level_up_flow.gd`, `characters_flow.gd`, `monthly_cycle_flow.gd`, `new_game_ui.gd`) needed no change because the XP text is a separate label (`XpLabel`) under it. The rival level-up spending is checked in xUnit only (no headless run of a rival's month end spending).

## Not executed (blocked by environment or not defined)

- Look of the arrow, the circles, the greyed rows and the gold ring, and any real-finger touch (scrolling a list of buttons, tap on the arrow): no device, emulator or renderer. **Not tested on a device.**
- Behaviour in a release export (the DEBUG buttons must be absent): not run; `OS.IsDebugBuild()` gates the control. Tested only in a debug (editor binary) run.
- Undo of one staged choice, Cancel confirmation: not built, undecided.
- iOS: impossible on this host.
