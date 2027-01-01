# Game Clock

**Status:** Built (headless tested, not tested on a device)

## Summary

The game clock drives time in the game: a date shown top left of the status bar and a speed set by the Pause, Play and 2x buttons. It is built and advances the date only. Mission logic, pay, income and month rollover are not built (missions will run on this clock later, see [missions.md](missions.md)).

## Owner Statements

Owner statement 2026-12-28 (verbatim):

> "If we do not already have a game clock/loop, I want to have one built. Show a date at the top left in format "20 January 1312". Start at 1312 for the year. A day should be the basis unit of time passed and should take 1 second of real time at 1x speed. Have the date display added and wire up the time speed buttons"

Owner statement 2026-12-29 on mission length (verbatim):

> "Mission times are fine in days, though the current mock data is a bit quick. Most missions should be around 20 or 30 days."

Effect on the clock (not a rule): at 1 game day per real second, a 20 or 30 day mission takes 20 or 30 real seconds at 1x and half that at 2x. The MOCK mission durations are now 10 to 30 game days (table in [missions.md](missions.md)). Calendar months are 28 to 31 game days, so about one mission fits in a month. The month length and the clock speed are unchanged and still undecided by the owner (item 1g).

Owner statement 2027-01-01 on pausing (verbatim):

> "It should auto pause when your missions finish until you clear the pop up notification"

Effect: see "Auto pause" below. Everything in that section beyond this one sentence is chosen by the worker, owner may change.

Owner statement 2027-01-01 on rival notices (verbatim):

> "Don't pause for rivals but when you tap a notification about a rival operation it should pause and select the district"

Effect: see "Notice tap" below. Everything in that section beyond this one sentence is chosen by the worker, owner may change.

Earlier owner statement for the buttons: Pause, Play, 2x, top right, floating over the map ("Put time controls at the top right - floating over the map", [main-ui.md](main-ui.md)).

The earlier paraphrase of the clock statement (recorded from the mission-spec card, not verbatim) is replaced by the verbatim text above. Mission durations count in game days (see [missions.md](missions.md)).

## Behaviour

Owner-stated: the date is shown like "20 January 1312"; the game starts in the year 1312; a game day is the basis unit and takes 1 second of real time at 1x; the buttons are Pause, Play and 2x and are wired to the clock.

Chosen by the worker, **owner may change** (everything below is not owner-stated):

- **Start date:** 1 January 1312 (only the year was stated).
- **Calendar:** twelve months of 31/28/31/30/31/30/31/31/30/31/30/31 days, 365 days a year, **no leap years**. Month names are the full English names, formatted with the invariant culture. A date is stored as a whole number of days since the start (`GameDate` in Core).
- **Format:** day without a leading zero, full month name, year number: "1 January 1312", "28 February 1312", "31 December 1312" then "1 January 1313".
- **Speeds:** Paused 0, Play (1x) 1 game day per real second, 2x 2 game days per real second (the 2x doubling is chosen, only 1x was stated). Default speed on a new game: Paused (as before the clock existed).
- **Ticking:** `GameClock.Tick(realSecondsElapsed)` adds `realSeconds x multiplier / 1.0` days. Fractions of a day are kept (decimal arithmetic, so ten 0.1 s ticks at 1x are exactly one day) and nothing is lost between frames. The `DayAdvanced` notification is raised once per whole day crossed, in order, with the new date; a delta spanning several days raises several. Paused does nothing (the partial day is kept).
- **Clamp:** one Tick accepts at most **1 real second**; a longer delta (for example the first frame after the app was in the background) counts as 1 s, so at most 2 game days pass in one tick at 2x. Zero, negative and NaN deltas are ignored.
- **When it runs:** only after New Game (the clock lives in the main game scene, which only New Game enters). It ticks on every tab, also while the player looks at the Guild, Hires or Holdings screen; it is not paused when a dialog is open. It does pause itself while a result, month-end or loss card waits (see "Auto pause").
- **No wall clock:** `GameClock` and `GameDate` never read the system time; the caller passes the elapsed real seconds (Godot `_Process` delta).
- **Display:** the date is the first item of the status bar and replaces the old "MONTH 4" item (the old month counter was a MOCK constant with no source; the date supersedes it). The text changes when the day changes. See [main-ui.md](main-ui.md) and [../design/frontend.md](../design/frontend.md).

Rival planning and the clock (2026-12-30, card "Rival debug view", chosen, owner may change): in the running game the computer player's planning for a game day is spread over frames within a budget of 2 ms per frame; `Main._process` pumps the queued plans first and does not tick the clock while any are queued, so a game day is never lost, only that frame's real time, and the results are the same as planning inside the clock event ([rival-ai.md](rival-ai.md)).

Missions run on this clock (2026-12-28): `MissionRunner` is attached to `GameClock.DayAdvanced`; mission durations, progress and remaining time are game days read from the clock (`MissionProgress`), so nothing advances while Paused. Not built (not requested): month rollover, pay, income, saving the date.

## Auto pause (2027-01-01; built, headless tested, not tested on a device)

Owner statement (verbatim, also in [main-ui.md](main-ui.md)): "It should auto pause when your missions finish until you clear the pop up notification"

Interpretations, **chosen, owner may change**:

1. **Trigger.** A mission of the player's own guild completes (success or failure) and its result card is queued for display. The clock is paused at that moment, inside the same game day's handling, so the next game day is not processed while the player reads the card. If the card arrived as the first of the two days a 2x tick brings, the second day is not run; the day still owed stays in the clock (as with any Paused tick) and runs first after the resume, so no game time is lost.
2. **What pauses.** The game clock stops advancing. The speed is set to Paused, so the Pause glyph is selected (the time buttons follow the real speed). Rival missions, the rival planner, month end and everything else are driven by the clock and stop with it.
3. **Resume.** When the last pending popup is dismissed the clock returns to the speed it had before the auto pause (Play or 2x). A clock that was already Paused stays Paused. **If the player picks a speed while a popup is up** (presses Play, 2x, or Pause itself), that choice is honoured: the clock runs at (or stays at) the speed they chose, the popup stays until dismissed, and dismissing it changes nothing. If a new popup arrives while the player has the clock running, it pauses again and remembers the speed the player chose.
4. **Several popups.** Two missions finishing on the same day, or a month-end card behind them, pause once; the speed returns only after every queued popup is dismissed (a month-end card waiting in the queue counts from the moment it is queued).
5. **Which popups count.** The player's own mission result cards; also (chosen) the month-end card and the loss cards for the player's own losses (a holding destroyed, a character killed by a rival; [main-ui.md](main-ui.md)). A pending level-up is not a popup (it is a badge on the Guild screen). The short event toasts and Events log entries, including rival operation notices, do **not** pause by themselves (owner 2027-01-01: "Don't pause for rivals"; tapping one pauses, see "Notice tap"). The victory and dissolved popovers end the game anyway.
6. **Game over, New Game.** At game over the clock is locked at Paused; nothing is restored and the time buttons stay inert. The dissolved popover still waits for the cards as before. A New Game is a new scene with a fresh auto pause.

Built as `AutoPause` in Core (`src/AdventurersGuild.Core/AutoPause.cs`, no Godot types): `PopupShown()` and `PopupDismissed()` around a `TimeState`. `ResultToasts` raises `PopupShown` when it queues a result, month-end or loss card and `PopupDismissed` when the player dismisses one; `Main` connects them. `TimeState` gained the event `SpeedSelected` (raised on every accepted `Set`, also for the speed already selected) so a press on the already-down Pause button counts as the player's choice. `GameClock.Tick` stops its day loop when a handler leaves the clock Paused. `Main.SetAutoPause(bool)` exists only so the headless scripts of other features, which run months with cards left up, can switch it off; the player has no such setting.

## Notice tap (2027-01-01; built, headless tested, not tested on a device)

Owner statement (verbatim, also in [main-ui.md](main-ui.md)): "Don't pause for rivals but when you tap a notification about a rival operation it should pause and select the district"

Interpretations, **chosen, owner may change**:

1. **What a rival operation notice is.** Any Events log entry or event toast about another guild's operation: the level 2 to 5 notices and the always-on failure message ([intel-levels.md](intel-levels.md)). Showing one never pauses the clock (as in "Auto pause" point 5; unchanged).
2. **Tapping one pauses and selects.** A tap on the toast (toasts were not tappable before; they are now, the 3 second display is kept and a tap dismisses the toast at once, the next queued toast then shows) or on its entry on the Events screen: (a) the clock is set to Paused and the Pause glyph is selected. This is a **manual pause**, the same as pressing Pause: it is not an auto pause and nothing restores the speed; the player resumes with Play or 2x. (b) The Map tab is shown if another tab was showing. (c) The notice's district is selected and the map is centred on it (the tap-to-centre the Events screen already had, zoom kept), so its action pane shows, with the intel rules as usual.
3. **Loss notices** (your holding destroyed, your character killed) keep their loss cards unchanged; their toast and Events entry do the same as a rival notice when tapped (pause, select the district).
4. **A toast with no district** (none exists today) only dismisses on a tap; nothing else happens.
5. **Only the toast's own rectangle takes the tap** (mouse filter Stop on the toast panel, Ignore on its text and on the toast layer), so map gestures work everywhere else. The no-box style is kept. While a toast shows (3 seconds) it covers what lies under it at the top of the content area, on the Map tab the top of the map, including the floating time buttons at the top right on a narrow phone; a tap there is a tap on the toast (and pauses, which is what the buttons' Pause does anyway).
6. **No effect** when the game is over or a popover (dissolved, victory) is showing: the tap does nothing, the toast is not dismissed.
7. **Interaction with auto pause.** The tap's pause is the player's choice (`TimeState.Set(Paused)`), so if a result card is also up, dismissing the card afterwards does not bring the old speed back (the same as pressing Pause with a card up).

Built as `NoticeTap.Decide(gameOver, popoverShowing, districtId, mapShowing)` in Core (`src/AdventurersGuild.Core/NoticeTap.cs`, no Godot types) returning what to do (act, dismiss, pause, show the map, district). `EventToasts` raises `Tapped` from its panel's `GuiInput` and has `DismissCurrent()`; `EventsScreen.DistrictChosen` is unchanged; `Main.OnNoticeTapped` asks `NoticeTap` and does it for both.

## Tests

xUnit: `NoticeTapTests` (decision with and without a district, Map tab already showing, game over, popover, a manual pause is not restored by auto pause). Headless Godot: `tests/integration/notice_tap.gd` NT-01..NT-08 (result card still auto pauses and restores; a rival notice at 2x keeps the clock running; tapping the toast pauses, shows Map, selects and centres; the speed does not come back; the Events entry does the same from another tab; map gestures near a toast; game over taps do nothing).

xUnit: `AutoPauseTests` (pause on popup, restore Play and 2x, stays Paused, queue of several pauses once, the player's speed wins, Pause pressed again, a new popup while running, game over never restores, repeated and extra dismissals, a pause inside a day handler stops the tick and keeps the owed day). Headless Godot: `tests/integration/auto_pause.gd` AP-01..AP-06.

xUnit: `GameDateTests` (formats incl. month ends, 28 February to 1 March, 31 December 1312 to 1 January 1313, no leap years, culture independence) and `GameClockTests` (1x one day per 1.0 s, 2x two, ten 0.1 s ticks, multi-day order, Paused, clamp). Headless Godot: `tests/integration/game_clock.gd` (see [../integration-tests/main-ui.md](../integration-tests/main-ui.md)).

## Open Questions

Not decided by the owner; see also [open-questions.md](../notes/open-questions.md) item 1g:

- Month rollover and pay timing: whether months roll over automatically at the end of the calendar month and what happens then (income, wages, hires refresh; [monthly-cycle.md](monthly-cycle.md)).
- Calendar details: start day and month, month lengths, leap years (chosen: 1 January 1312, usual lengths, none).
- What the clock does while the app is in the background or closed (chosen: it only advances with frames, one tick is clamped to 1 s, nothing catches up).
- Whether the clock should pause automatically on other events (a dialog open, a level-up, a rival notice). Chosen: no; it pauses for the player's own result, month-end and loss cards only ("Auto pause" above). Rival notices do not pause by themselves (owner: "Don't pause for rivals"); a tap pauses ("Notice tap" above). Open: whether a tap on a rival notice should also open something else (for example the rival or the mission), whether the speed should come back after dismissal (chosen: yes), whether the month-end and loss cards should count (chosen: yes).
- Whether 2x is exactly twice as fast, and whether other speeds are wanted.
- Whether the clock keeps running on non-map screens (chosen: yes).
- What the clock does with Continue Game and saved games (no save exists).
