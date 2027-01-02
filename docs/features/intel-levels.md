# Intel Levels, Notices and Character Location

**Status:** Specified 2026-12-30 (card "Record intel levels 1 to 5 and character locations"); **built as Core logic 2026-12-30** (card "Intel levels, character locations, rival operation notices as logic", xUnit tests, see "Built: Core logic" below); **the UI built 2026-12-30** (card "Events screen, intel panes by level, character locations in the UI", see "Built: the UI" below; the Root Out and Call in Hit picker was built by the card before it). Headless tested, **not tested on a device**. Every reading below is chosen, owner may change, and is labelled as such; only the quoted sentences are owner statements.

## Summary

The owner defined five intel levels per district and said that characters are always in a district. This file records both verbatim, then the readings chosen to make them buildable, then the rules that follow (what each level shows, when notices are raised, where characters are). Where an earlier chosen rule said otherwise it is marked superseded in its own file.

## Owner Statement: intel levels 1 to 5 (2026-12-30, verbatim)

> "Intel level 1: Who has control of a district
> 2: get notifications when a rival operation happens there but not what or who
> 3: notifications when a rival operation happens and what it is but not who
> 4: notifications of rival missions what and who
> 5: all rival missions plus rival holdings and characters in the district"

## Owner Statement: intel makes stealthy missions easier (2027-01-02, verbatim)

> "Infamy makes stealthy missions harder. Intel makes them easier."

Intel therefore also has an effect on missions, not only on what the guild sees (it answers the owner's earlier "Higher control and intel gives better chances of success" for intel, for stealthy missions). **BUILT 2027-01-02** (Core, xUnit; dialog line headless tested; not tested on a device). Readings, **chosen, owner may change**, MOCK amount in the data (`settings.intelPerLevel`):

1. On a mission flagged `stealthy` the success chance rises by **4 percentage points per level of the acting guild's own intel in the mission's district** (0 to 5, so 0 to +20), added before the 0 to 100 clamp; infamy lowers it by 2 per point ([infamy.md](infamy.md), [mission-resolution.md](mission-resolution.md)). Example: intel level 2 shows `Intel +8 (level 2)` in the mission dialog's chance line.
2. The intel is the guild's own, in THAT district: the player's intel for the player; a rival's own intel for a rival (a rival's intel starts at 0 and rises with its own Gather Intel; the player's intel never helps a rival).
3. Stealthy missions are Pickpocket, Burglary, Heist, Blackmail, Make Contact with Supplier, Smuggle Contraband, Purchase Contraband, Tail Agent, Call in Hit, Assassinate Official and Gather Intel (chosen; [missions.md](missions.md)). A non-stealthy mission is unchanged by intel. Gather Intel is itself stealthy, so intel in a district makes the next Gather Intel there easier.
4. Control is not part of it (the owner did not say). REQ-064.

## Owner Statement: character location (2026-12-30, verbatim)

> "Characters have to be in a district. They start in your HQ district. They move to a district when sent on a mission there and stay until the next mission."

## Owner Statement: notices at completion (2026-12-30, later, verbatim)

> "I would rather the notice come at completion. You always get a message if it fails too (who and what)"

## Earlier owner statements that still apply

- Gathering intel raises the level: a successful Gather Intel gives +1 (the +1 was chosen earlier and approved by the owner, [new-game.md](new-game.md)). A second source since 2026-12-31: the Traveller's Hearth (interpretation 14a below).
- Intel does not decay (owner, 2026-12-29: "It doesn't necessarily need to decay though"). Enemy guilds can lower intel with certain missions (owner; which missions and how much is not defined and NOT built; `WorldState.LowerIntel` exists, nothing calls it).
- Call in Hit: "Eliminate an enemy agent." Root Out Enemy Holding: "Attempt to remove an enemy's holding from a district." ([missions.md](missions.md)).

## Interpretations (chosen, owner may change; NONE is an owner statement)

1. **Scale.** Intel runs 0 to 5, the owner's five levels. The earlier MOCK cap of 6 pips becomes 5 (the intel pips in the action pane draw five). The player's intel in every district starts at 0. A level includes everything the lower levels give.
2. **Level 1.** Shows the controlling guild of the district: the existing rule (owner and last-known snapshot, [city-map.md](city-map.md), [new-game.md](new-game.md)).
3. **"Rival operation".** A mission run by another guild (a rival guild; the future constabulary too, which is open) in that district. The guild's own missions never notify it.
4. **When a notice is raised: at COMPLETION.** When a rival mission completes (its timer ends and it resolves), every other guild whose intel in that district is 2 or more AT THAT MOMENT receives one notice. Nothing is raised when a mission starts (the first reading, "at the start", is superseded by the owner's later statement above). A notice does not say whether the operation succeeded.
5. **Notice text by level (wording chosen).**

| Intel in the district | Notice | Says |
|---|---|---|
| 0 or 1 | none (except failure, below) | |
| 2 | "A rival operation took place in <district>." | where only |
| 3 | "A rival ran <mission> in <district>." | where and what |
| 4 | "<guild> ran <mission> in <district>." | where, what and who |
| 5 | Same text as level 4, plus the pane (below) | where, what, who, and the district's contents |

6. **FAILURE always notifies.** When a rival mission FAILS (any failure outcome, Clean Getaway included), every other guild receives "The <guild> failed <mission> in <district>." naming WHO (the guild), WHAT (the mission) and the district, whatever its intel in that district, even 0. The message does not name the outcome (killed, captured and so on) and says nothing about the characters involved. A guild that would also receive a level 2 to 5 notice for the same completion gets ONE entry: the failure message (it carries who and what). The failure message is the owner's "who and what"; that it applies at intel 0 and that it hides the outcome is chosen.
7. **Level 5 pane.** In the district's action pane the player at intel 5 sees the rival holdings (kind, owner), the rival characters present (name, guild, portrait) and all rival missions currently running in that district. Running missions are visible information at level 5 (chosen), they do not raise a notice when they start. How the pane lays this out is open ([open-questions.md](../notes/open-questions.md) item 1q).
8. **Visibility of holdings and characters: ONLY at intel 5.** This SUPERSEDES the earlier chosen rule that intel 1 reveals holdings for targeting ([missions.md](missions.md), [open-questions.md](../notes/open-questions.md) item 1p). Level 1 shows only who controls the district.
9. **Targeting.** Root Out Enemy Holding needs intel 5 in the district to list valid targets (otherwise the mission is locked "Need intel 5 here"). Call in Hit targets ONE enemy CHARACTER located in the district and needs intel 5 to list them (locked "Need intel 5 here" otherwise). This SUPERSEDES the earlier chosen Call in Hit rule (kill a random character of a guild present in the district). A character killed by Call in Hit leaves their guild; a guild left with no characters is eliminated (as built, [victory-and-rivals.md](victory-and-rivals.md)).
10. **Rivals use the same levels** for their own knowledge: a rival learns of the player's (and the other rivals') operations and failures only at the same levels and by the same rules, and sees holdings and characters only in districts where its own intel is 5. Rival notices feed its planner as information, not as UI. What the planner does with them is open.
11. **Events log.** Notices are queued in an Events log for the receiving guild and the player's are shown as a short toast. The player's own mission results are NOT in it (they have result cards). Rival operation notices, rival failure messages and the player's own loss notices (a rival destroyed your holding or killed your character, from the earlier decision in [missions.md](missions.md)) are. Toast duration, log screen and spam handling are open.
12. **Character location.** Every character (the player's and the rivals') has a location, a district id. A new character starts in its guild's Headquarters district (hires too). A character moves to the mission's district when the mission is STARTED (chosen: immediately, no travel time) and stays there after the mission ends until its next mission. A character on a mission is in that district for as long as it runs. Wounded and imprisoned characters keep their location (chosen). Killed characters and the characters of an eliminated guild are removed.
13. **Where location is shown.** The player's Guild screen shows "In <district>" on each character row (and the roster rows, [guild-roster.md](guild-roster.md)). A rival's characters are visible only at intel 5 in that district (item 7).
14a. **A second source of intel: the Traveller's Hearth (owner 2026-12-31, [section-types-and-yields.md](section-types-and-yields.md), REQ-058).** Owner: "Traveler's Hearth grants Intel in a random district every month." Chosen, owner may change: at each month end the guild that holds the Hearth gets +1 intel in one district drawn uniformly (seeded) among the districts where ITS intel is below 5 (any district, its own included, one it already has intel in too; nothing when all are 5). It goes through the same `WorldState.RaiseIntel` as a successful Gather Intel, so the snapshot is taken at level 1 and the levels' visibility applies as usual; it applies to the player and to rivals by the same rule, is a line on the player's month-end card only (`Traveller's Hearth: +1 intel in <district>`), and notifies nobody (no rival notice, no Events entry).
14. **Gather Intel and caps.** +1 per success up to the cap 5; a rival's successful Gather Intel does the same for it.

## Built: Core logic (2026-12-30)

Plain C# in `src/AdventurersGuild.Core`, no Godot. Everything below is chosen, owner may change; none is an owner statement.

- **Scale.** `WorldSettings.IntelMax` is 5 (MOCK data and the RivalSim tool pass 5; the intel pips draw five). The player's and a rival's intel start at 0, Gather Intel adds 1 per success up to 5, `LowerIntel` is unchanged (nothing calls it). `IntelLevel` holds the thresholds (1 owner, 2 notices, 3 with mission, 4 with guild, 5 everything).
- **`WorldState.IntelViewOf(guildId, districtId)`** returns an `IntelView` for ANY guild: `Level`, `Owner` (the existing visibility rule, now `WorldState.VisibleDistrictInfo(world, guildId, district)`; the old two-argument call is the player's), `NotificationsEnabled`, `Notices` (`NoticeDetail`: none, district only, plus mission, plus guild), and at level 5 `Holdings`, `Characters` (name, guild, portrait) and `Missions` (running missions of other guilds in the district). Lists are empty below 5 and never contain the viewing guild's own things or an eliminated guild's. Running missions come from the guilds' `MissionRunner`s, which register with the world they run in (the latest runner of a guild counts).
- **Snapshots are per guild.** A rival's snapshot is taken when its intel reaches 1 (a successful Gather Intel) and refreshed each game day while its intel there is 1 or more, by the same rule as the player's (`SnapshotOf(guildId, districtId)`; `SnapshotOf(districtId)` is the player's).
- **Character location.** `GuildMember.LocationDistrictId` (backed by `MissionAgent.LocationDistrictId`). `WorldState.AddHolding` of the Headquarters sets `GuildState.HomeDistrictId` and places every character without a location there; later hires (`GuildState.TryHire`) start there. `MissionRunner.Start` moves every participant to the mission's district at once (a refused start moves nobody). The location stays after the mission, wounded or imprisoned too. A character removed from the roster (killed, dropped at month end) or disbanded by an elimination has no location. `Character` objects are plain data: there is no save system yet, so nothing is serialised; the field is a plain string on the record a later save will store.
- **Targets.** `MissionTargets.Valid` builds the list from the acting guild's level 5 `IntelView`: Root Out lists holdings of other guilds in the district, Call in Hit the characters of other guilds located there. `MissionTarget(GuildId, HoldingId?, CharacterId?)`. Below intel 5 the list is empty and the mission is listed locked **"Need intel 5 here"**; at intel 5 with nothing to target it is locked **"No target here"** (chosen text). `needsTarget` of Call in Hit in `mock_missions.json` is now `"Character"`. A success kills exactly the chosen character (no roll) or destroys the chosen holding; a target already gone leaves a success with no effect. A Call in Hit target that moved to another district after the mission started is still killed (the hit names that character, chosen). Rivals use the same rules.
- **Notices.** `RivalOperationNotifier` (`world.Notifier`), called by `MissionRunner` when a mission completes: every OTHER standing guild with intel 2 or more in the district at that moment gets one `RivalOperationEvent`; texts: level 2 "A rival operation took place in <district>.", 3 "A rival ran <mission> in <district>.", 4 and 5 "<guild> ran <mission> in <district>.". A failed mission (any failure outcome) notifies every other standing guild at any level, even 0: "The <guild> failed <mission> in <district>." (one entry only; the message names no outcome and no character). Own operations never notify the owner. Nothing is raised when a mission starts or is cancelled. No randomness is used, so the same world and rolls give the same notices.
- **Free notices (North Lighthouse, card "Perk engine B", 2027-01-02; chosen, owner may change).** A guild that HOLDS the North Lighthouse gets, for a rival operation completed in a Coast or Docks type district, the notice of intel level 2 ("A rival operation took place in Docks.") even when its own intel there is 0 or 1; with its own intel 2 or more the normal rules give the same or more detail (never less). Failure notices are unchanged (every guild, any intel). Read from the current control at the moment the operation completes, for the player and the rivals alike; the event's `IntelLevel` still names the guild's own intel. Data: the `freeNotices` perk in `game/data/district_perks.json` ([district-rewards.md](district-rewards.md) card 3).
- **Events log.** `world.Events` is an `EventLog`: a ring buffer of the last 100 `EventEntry(Date, Text, DistrictId, Kind)`, fed by the player's notices and by the player's loss notices: "The <guild> destroyed your <holding kind> in <district>." (`HoldingLost`) and "The <guild> killed <name> in <district>." (`CharacterLost`), raised when a rival's Root Out or Call in Hit succeeds on the player. The loss notice names the guild (chosen). Rivals' notices are not in the log: each rival has an in-memory feed (`world.Notifier.FeedOf(guildId)`, last 100, chosen cap) for its planner, never shown.
- **Planner hooks.** `RivalPlanner.IntelFor(guildId, districtId)` (the guild's `IntelView`) and `RivalPlanner.NoticesFor(guildId)`. The planner still does not plan Root Out or Call in Hit and treats its own districts as before; with the new rules it simply finds no targets. The planner card follows.
- **Tests.** `IntelLevelTests.cs`, `RivalNoticeTests.cs` (levels 0 to 5, one entry per failure, own operations, simultaneous operations, ring capacity, determinism over 200 planner days, loss notices, the target rules), plus `EliminationTests.cs` changed for the new targets.

## Built: the UI (2026-12-30)

Godot glue in `game/scripts/`, no rules (the rules are Core). Everything here is chosen, owner may change; none is an owner statement. Layout details are in [main-ui.md](main-ui.md) "Events, intel panes and character locations".

- **Action pane by level.** Level 0: the existing "Unknown: you need intel here to see who controls it". Level 1: the controlling guild and the control (as before, with the "Held by <guild>, last known <date>" note). Levels 2 to 4: the same plus one line, "Operation notices: level 2 (no details)", "level 3 (what)", "level 4 (what and who)", so the player learns what the next level gives. Level 5: the same plus "Operation notices: level 5 (what and who, and all rivals here)" (chosen: five tells what and who as four) and a **Rivals here** section: rival holdings (owner colour, kind, owner name), rival characters present (portrait, name, guild colour and name) and the rival missions running in the district (mission, guild, finish date; "No rival holdings / characters / missions" when there are none). A small hint under the intel pips says what the NEXT level reveals ("Level 3: notices tell you what operation"; level 5 says it is the highest). The pane follows the world: when the intel, the owner or the rival contents of the open district change, the pane is shown again (no tap needed).
- **Events screen and tab.** A fifth tab, **Events**, shows the Events log newest first: game date and text on each entry. An entry about a district is tappable: the clock is paused (owner 2027-01-01), the map tab is shown, the district is selected (its pane opens) and centred, the zoom is kept. The log holds only the player's rival operation notices, rival failure messages and loss notices (interpretation 11). An empty log says so.
- **Badge.** The Events tab shows a small orange badge with the number of entries added since the Events screen was last shown (99+ above 99). An entry that arrives while the Events screen is showing is listed at once and not counted. A New Game starts at 0.
- **Toast.** Each log entry (rival operation notice, failure message, loss notice) raises a small stone toast at the top of the content area for 3 real seconds, one at a time; entries that arrive together wait in a queue (oldest first). A tap on a toast or on its Events entry pauses the clock and selects its district on the map (owner 2027-01-01, [game-clock.md](game-clock.md) "Notice tap"); showing one never pauses. A loss notice also still shows its stone loss card (the earlier card, kept). The game keeps running meanwhile. Nothing is shown when a rival mission STARTS (owner: notices at completion); the running mission appears only in the level 5 pane.
- **Guild screen and mission dialog.** Each Guild row (and the top of the level-up screen) shows "In <district>", and "In <district> · <mission>" while on a mission (the existing status line is kept). The mission dialog shows "In <district>" under each character. A character with no location shows "Location unknown" (only the legacy MOCK start without New Game can have none). The map shows no character markers (not requested).
- **Pickers.** Root Out Enemy Holding and Call in Hit use the intel 5 targets of the Core logic (built by the card before this one): locked "Need intel 5 here" below 5, "No target here" at 5 with nothing to target, and the Call in Hit picker lists the enemy characters located in the district, the same as the pane's "Rivals here".
- **DEBUG (marked for removal).** The map's DEBUG panel has a row of buttons 0 to 5 that sets the player's intel in the selected district (up through the normal raise, so the owner snapshot is taken; down just sets it). Debug builds only.
- **Tab labels.** Unchanged: Map, Guild, Hires, Holdings, Events. At 360 px wide the five tabs are 59 to 84 px wide and every label fits (test MUI-18).
- **Tests.** `tests/integration/events_and_intel_ui.gd` (EI-01..EI-11), [record](../integration-tests/intel-levels.md); `main_ui_layout.gd` now has five tabs (MUI-06, MUI-07, MUI-18).

## Requirements Satisfied

REQ-050, REQ-051, REQ-052 (see [requirements.md](../spec/requirements.md))

## Data

`GuildMember.LocationDistrictId`, the intel scale 0 to 5 and the Events log: [data-model.md](../design/data-model.md) "Intel levels, character location and the events log".

## Edge Cases

- A district where the receiving guild has intel 1 or less: no level 2 to 5 notice; a failure message still arrives.
- A guild that is eliminated before the completion receives nothing.
- Intel lowered below a level between two completions changes only later notices (the level counts at the moment of completion).

## Open Questions

Not decided by the owner; do not invent answers. Full list in [open-questions.md](../notes/open-questions.md) item 1q (toast length 3 seconds, the queue, the Events screen and the badge are built as chosen above; the owner may change them): whether notices should come at the start as well, toast and log behaviour, travel time, whether wounded or imprisoned characters move, what rival notices mean for the planner, the cap of 5 and the MOCK pips, whether the constabulary's operations notify, how intel lowering works, how the level 5 pane is shown, notification spam handling.
