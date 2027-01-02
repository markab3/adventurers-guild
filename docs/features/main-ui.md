# Main UI

**Status:** Draft

## Summary

Skeleton. Contains owner-stated facts (2026-12-25, 2026-12-26, 2026-12-28) and clearly marked mockup choices; everything else is TBD.

## Owner Statements

Owner statements of 2026-12-26 (verbatim), approved together with the UI mockups in [../mockups/README.md](../mockups/README.md):

> "Since this is an android app, the layout should probably be adjusted with action pane at the bottom and map on top, with a thin status bar showing budget and infamy at the top."

> "General style of UI elements should resemble Baldur's Gate 1 and 2 in look and feel. Don't match exactly, but it should look and feel like carved stone that you are physically pressing in like that."

> "Main screen will show the city map. Show control by saturating the area with your player color. Show colors for other zones controlled by other players but only show the last obtained information - which will diverge from reality. Click on an area to show what bonus it gives for controlling it and what missions are available at the bottom. When you select a mission, show a dialog with available characters, greying out ineligible characters and putting the reason for ineligibility over the row."

> "There needs to also be the following screens: a screen that just lists out all your characters; a screen listing available hires (this changes every month - base is 3 randomized candidates with possibly more from areas under your control); a screen listing your holdings (buildings) with drill down into storehouses for inventory."

Owner statements of 2026-12-28 (verbatim):

> "Add normal gesture based map controls to the map - pinch to zoom and tap & drag to pan. Make the city map much larger - with 20 zones at least."

> "Add time controls at the top - play, pause, 2x. They can do nothing really for now because we don't have a timer or game loop I think. Just make them clickable and you can switch between them."

> "Put time controls at the top right - floating over the map" (2026-12-28 refinement of the time-controls statement above; the original statement stays as given)

> "Add a title screen that reads 'Underhanded Empire' which will be the title going forward. It should have a New Game button that goes to the map view and a Continue Game button that does nothing for now."

Owner statement of 2026-12-28 on the game clock (verbatim; also in [game-clock.md](game-clock.md)):

> "If we do not already have a game clock/loop, I want to have one built. Show a date at the top left in format "20 January 1312". Start at 1312 for the year. A day should be the basis unit of time passed and should take 1 second of real time at 1x speed. Have the date display added and wire up the time speed buttons"

Owner statements of 2026-12-29 (verbatim, from device screenshots):

> "Time controls have boxy buttons behind the symbols. Can those not show? If they are required for UI purposes they are also not well aligned."

> "When a character has a level up, the layout of the guild screen breaks. Maybe move the arrow button under the portrait?"

Consequences recorded from these statements (no further design is implied):

- **Title.** The game's title is "Underhanded Empire" going forward. The repository, solution, namespaces, Android package id and folders are not renamed (open question, item 1d in [open-questions.md](../notes/open-questions.md)).
- **Map controls.** Pinch to zoom and tap and drag to pan, as normal gestures. This replaces the earlier "map fits its area, no pan or zoom" behaviour once built. Tapping a district to select it stays (chosen).
- **Map size.** The city map is to be much larger, with at least 20 zones. The 11-district MOCK map is below that.
- **Time controls.** Controls at the top right, floating over the map (refinement, not in the status bar): play, pause and 2x. They set the game clock speed (see "Superseded" below and [game-clock.md](game-clock.md)).
- **Title screen.** Shows the text "Underhanded Empire". A New Game button goes to the map view; a Continue Game button does nothing for now.

**Superseded (2026-12-28):** the statement above that the time controls "can do nothing really for now because we don't have a timer or game loop" no longer holds. The owner's 2026-12-28 mission statement says missions have "a time to complete as the game clock ticks" (verbatim in [missions.md](missions.md)), so a game clock exists in the design ([game-clock.md](game-clock.md)). The statement is kept above as given. The game clock is now built (see "Game clock and date display" below and [game-clock.md](game-clock.md)); the time controls set its speed.

**Superseded** (2026-12-25, changed by the owner for Android by the first statement above): "Main UI: overhead map view of the city on the left, a panel on the right for controls."

## Mockup choices (chosen, owner may change)

Chosen by the worker when building the mockups; these are not owner statements. The owner approved the mockups on 2026-12-26 and may change any of them. All values in the mockups are placeholders.

- Portrait orientation (follows from the owner's "map on top, action pane at the bottom").
- Status bar at the top showing budget and infamy.
- Bottom tab bar with four tabs: Map, Guild, Hires, Holdings. (A fifth tab, Events, was added 2026-12-30: see "Events, intel panes and character locations" below.)
- A legend strip on the map screen.
- Hatching marks stale rival information on the map.
- Districts the player has no information about show "no information".

## Owner Statement: random New Game, headquarters, four characters, intel (2026-12-29, verbatim)

> "I also want to make the New Game button actually create random conditions. When you click on New Game it should start you out with a single territory and a single holding and that should be called your headquarters. I think right now it's labeled Thieves' Warren so change it to headquarters."
>
> "You should start out with four characters, each of them level 1, with random stats and random skills. The number of enemy guilds is fine but I also want to implement a system where you have to have a level of intel on a territory to know if it is controlled by a rival guild. Right now it just shows on the map."
>
> "For every guild every other guild should start the same way: four characters, one territory each, and that's it"

(Note: the owner's last sentence reads "For every guild every other guild should start the same way"; recorded as written. Meaning taken, chosen, owner may change: every guild, the player's and every rival, starts the same way.) How this is built and every interpretation: [new-game.md](new-game.md).

## Owner Statement: intel as contacts, and the New Game settings screen (2026-12-29, later, verbatim)

> "The Intel recommendations that you laid out there sound good. I think Intel should effectively represent the contacts and network that you have grown in an area rather than just a level of information. It doesn't necessarily need to decay though. Enemy guilds can disrupt your level of intel and drop it down if they do those particular missions"
>
> "Actually I like the idea of having a seed for a particular mission. I think after you click "New Game" we should probably show a screen that lets you customize some of the settings, like the number of different enemy organizations. It would let you select a map because maps, I expect, will be static. It would let you set your starting gold and starting number of recruits. That's probably it for now. I guess it would allow you to put in a seed and view the seed that's going to be used if you start a game"

(Note: the owner's "a seed for a particular mission" is read as "a seed for a particular game"; recorded as written. Reading chosen, owner may change.)

**New Game settings screen (built 2026-12-29).** After the player taps New Game on the title screen a settings screen is shown before the game starts. Its contents are the owner-stated list and nothing else: number of enemy guilds, map (chosen from a list of static maps), starting gold, starting number of recruits, and a seed. The seed that will be used is always visible. Chosen, owner may change (details, ranges and defaults in [new-game.md](new-game.md) "New Game settings"): a randomly drawn seed is shown from the start with a Reroll button; typing replaces it; blank means use the seed shown; a typed non-number is hashed to a number so words work as seeds, and the resulting number is shown; a Start button begins the game with the values shown. Built look and controls (chosen, owner may change; full table in [new-game.md](new-game.md) "Settings screen"): stone panels in a vertical scroll, steppers for enemy guilds (1 to 5) and recruits (1 to 8), a button list for the map (shown as "Tor-Caelis"), a number box for gold (0 to 10,000), a seed box with the line "Seed that will be used: <number>" and a Reroll button, a stone warning message when a value is clamped, and Back and Start pinned at the bottom above the safe area; every control at least 44 px; the screen shrinks above the on-screen keyboard. There is no Reset to defaults and no other setting.

## Owner Statement: flavor text when a district is selected (2026-12-29, verbatim)

The owner, after describing the districts (batch 4, last sentences; the leading space is the owner's):

> " I think that's it. Each district should get this flavor text shown when you select it."

So every district has flavor text that is shown when the district is selected. **Chosen, owner may change:** a district's flavor text is the owner's in-world description with designer asides removed (the owner's own words; one change, Ironhold; Oerwall flagged and left as written). The text of all 35 districts and the list of changes are in [districts.md](districts.md). Districts the owner has not described (North Gate, Main Gate, South Gate, Docks, Artisans District, Smiths, Potters' Rise) have "No owner description yet" and no text is invented. Same statement in [city-map.md](city-map.md).

**Built (card "Coastal city map rendering and district flavor text", 2026-12-29). Chosen, owner may change:**

- The action pane shows the flavor text **under the district name and type tag** (before the headquarters line, control bar and missions), as a wrapped label in an italic stone-themed style (`FlavorLabel` theme variation in `StoneTheme`: a slanted copy of the default font, muted parchment colour, 13 pt). The pane is a `ScrollContainer`, so a long text scrolls with the pane.
- A district with **empty flavor** (the four the owner has not described: North Gate, Main Gate, South Gate, Potters' Rise) shows **nothing extra**: no label and no "No owner description yet" line.
- **Flavor is shown whatever the intel level.** An Unknown district (no intel) shows its flavor text; the pane still says "Unknown: need intel" for the owner and control. Reason: the text is lore, not hidden information. The owner has not said; chosen, owner may change.
- Tested by `tests/integration/coastal_map.gd` (CST-06, CST-07).

## Owner Statements: water, walls and the river (2026-12-29, verbatim)

With the hand-drawn map sketch the owner wrote (the full statement is in [city-map.md](city-map.md)):

> "I like water and walls."

> "River doesn't really effect gameplay, but makes the map more immersive."

Honoured by the map look (built, see [city-map.md](city-map.md) "How the map is drawn"): sea beyond the coast with a soft shoreline, a wide wavy river with a darker edge from the north to the sea, a bridge, cliffs on the west and south coast, a lighthouse, and thick city walls with towers and the three gates. All of it is decoration: it never takes a tap and has no gameplay effect.

## Owner Statement: export and import the city (2026-12-29, verbatim)

> "The information for the city should be able to be exported and imported. I want to have a file with all the districts in it so I can edit or create new ones and add them to the game easily."

Built as city files ([../city-files.md](../city-files.md), [city-map.md](city-map.md)). UI (chosen, owner may change): the New Game settings screen is the only place that exists for it, so its Map section lists the custom cities found in the user maps folder labelled "(Custom)" (a file that fails validation is greyed, not selectable, with its first problem under it), prints the real path of that folder, and has a small **Export maps** button that writes the built-in map(s) to `user://maps/exports/<id>.json` and shows the full path in the message, so the file can be copied off the device.

## Owner Report: time buttons cut off (2027-01-01, verbatim)

Owner report of 2027-01-01, with a phone screenshot (portrait), recorded verbatim:

> "Time buttons are cut off at the top. See screenshot"

Consequences (no new design, a fix of the 2026-12-28 and 2026-12-29 time controls, see "Time controls" below):

- **Cause (two defects, both found with a real render of the scene at 360 x 740, 390 x 844 and 412 x 915, not guessed).** (1) `TimeGlyph` (the drawn Pause, Play and 2x) was created while its button was still 0 x 0 and used `SetAnchorsPreset(FullRect)`, which keeps the current offsets, so every glyph control stayed 0 x 0. The glyph is drawn centred in its own size, so it was drawn centred on the top left corner of its 48 px button, not in the middle: the upper half was cut off by the map area's clip (the map area clips its content and the controls were only 6 px below its top edge). (2) The map renderer adds its five drawing layers as children of the map area when it first draws, after `TimeControls`; a later sibling paints over an earlier one, so the map painted over the controls. The phone screenshot shows the first defect (the lower part of the glyphs visible, the upper part missing); a render before the fix shows the map over the controls too. Not the safe area (the notch pushes the status bar and the map down together), not a control between status bar and map (there is none).
- **Fix.** The glyph and its row now use `SetAnchorsAndOffsetsPreset(FullRect)`, so a glyph fills its 48 px button and is centred in it. `MapView` moves `TimeControls` back to the last child, the top-most, after every draw (also after the flat or coastal renderer is swapped). The controls sit 8 px (was 6) from the top and right edge of the map (chosen, owner may change; the hit areas and the glyph drawing are unchanged: 48 x 48 px, 144 x 48 in all, no boxes, floating at the top right, stopping touches only inside their own area).
- **Other clipping at the top, checked.** Status bar, the map's top wall border and the legend strip are fully visible in the screenshot and in renders at the three sizes; nothing else was changed. The hint "MOCK map" (bottom right of the map area, a child before the renderer layers) is covered by the map layers for the same reason (defect 2) and is still covered: it is not part of this report, so it was left as it was (backlog finding, see the integration test record).
- **Not tested on a device.** Headless checks and a desktop render only; the owner is asked to check the time buttons on the phone.

## Owner Statement: auto pause on popups (2027-01-01, verbatim)

> "It should auto pause when your missions finish until you clear the pop up notification"

Consequences (one sentence stated; the rest is chosen, owner may change; full rules in [game-clock.md](game-clock.md) "Auto pause"): while a result card (mission finished), a month-end card or a loss card for the player's own losses waits, the game clock is Paused and the Pause glyph is selected. When the last such card is dismissed the clock returns to the speed it had (Play or 2x; Paused stays Paused). Pressing Play or 2x with a card up is honoured and the card stays. Rival notices (toasts, Events log) do not pause ("Don't pause for rivals"). A pending level-up is not a popup.

## Owner Statement: tapping a rival notice (2027-01-01, verbatim)

> "Don't pause for rivals but when you tap a notification about a rival operation it should pause and select the district"

Consequences (one sentence stated; the rest is chosen, owner may change; full rules in [game-clock.md](game-clock.md) "Notice tap"): rival operation toasts and Events entries never pause by themselves. Tapping a toast (now tappable; it still shows 3 seconds and a tap dismisses it at once) or an Events entry pauses the clock (a manual pause: the Pause glyph is selected and the speed does not come back by itself), shows the Map tab, selects the district and centres the map on it. Only the toast's own rectangle takes the tap. Loss notices do the same when tapped (their cards are unchanged). Nothing happens when the game is over or a popover shows.

## Owner Statement: touch scrolling (2026-12-31, verbatim)

> "On the new game setup screen it has a scroll bar on the right but you have to tap that bar specifically and it won't scroll just swiping up on the main content. This seems to be the case elsewhere too. Want it to be more fluid and usable"

Built (2027-01-01; headless tested with synthetic touch events, **feel not tested on a device**). Every scrolling area (New Game settings, Guild, Hires, Holdings, Events, level-up list, mission dialog character list, month-end result card reward box, running missions list, map action pane) uses one component, `StoneScroll` (`game/scripts/ui/StoneScroll.cs`). Behaviour, all chosen, owner may change: drag anywhere on the content to scroll (not only on the bar); a press that moves 12 px or less is a tap and presses a button as before; a press that moves more is a drag, scrolls the list and cancels the press of the button under the finger; after release the list keeps gliding (speed over the last 100 ms, friction until it is slow) and stops at once when touched again (that touch presses nothing); the list never goes past its ends; the scroll bar is 6 px wide, semi-transparent, shows only while the list moves and fades out about a second after it stops, and can be dragged while it shows. Start, Back, Cancel and Save stay pinned outside the scroll areas. The map's own pan and pinch are untouched. Cause, evidence and rules: [../design/mobile.md](../design/mobile.md) "Touch scrolling".

## Requirements Satisfied

REQ-023 (the New Game settings list); otherwise TBD (no other requirements defined yet)

## Behaviour

Map screen (implemented with MOCK data, card 3 of 5; choices are chosen, owner may change; see [frontend.md](../design/frontend.md) "City Map Screen"):

- Built (owner statement 2026-12-28, see Owner Statements): one-finger drag pans, two-finger pinch zooms about the pinch centre, a tap selects. The city is a much larger MOCK map (35 districts since 2026-12-29) (the owner asked for at least 20), bigger than the screen at zoom 1. Chosen, owner may change: a press that moves 10 pixels or less is a tap, further is a drag and a drag or pinch never selects; pan is clamped so the map never leaves the screen; zoom is clamped (limits in [frontend.md](../design/frontend.md)); district names are hidden when they do not fit their district or would overlap, so zooming in shows more of them. Desktop testing aid: mouse drag pans, mouse wheel zooms. **Not tested on a device**, only in headless Godot with pushed input events. Tapping a district selects it (gold ring) and fills the action pane; other behaviour is TBD.
- Fill by owner state: yours in the player colour, more saturated with higher control, with a border that is solid at or above a mock threshold and dashed below it; other guilds in their colour with hatching and a "last known: M<n>" age label; districts with no information dark and hatched.
- Action pane for a selected district: name, type tag, control bar with a threshold tick, intel pips, the bonus for controlling it, and the mission list. Missions that are not available are greyed with the reason shown.
- A legend strip sits under the map.
- Everything shown (control levels, threshold, intel, missions, bonuses, rival names and colours, ages) is a placeholder from the mockups, kept in one MOCK file. None of it is a rule.

Mission dialog (built on the Core mission logic with MOCK data; layout first per `mockups/mission.png`, chosen, owner may change; see [frontend.md](../design/frontend.md) "Mission Dialog"):

- Tapping an unlocked mission in the action pane opens a modal dialog (locked missions do nothing). Top to bottom: mission title, the district and the mission's duration in game days (MOCK), a team-size line ("1 agent required.", "2 to 4 agents. Extra agents may improve success or yield."), the **requirement checklist**, a scrollable list of characters and the footer with Cancel and Start.
- **Requirement checklist** (owner statement 2026-12-28, verbatim in [missions.md](missions.md); layout chosen, owner may change): one line per skill requirement of the mission, for example "Lockpicking 2": a stone check box (ticked when covered), the requirement text and, at the right, the name of the character covering it ("not covered" in the warning colour otherwise; when several selected characters qualify all names are listed). A requirement is covered when one selected character holds the skill at that level or more; levels are never added across characters. A small hint line says so. A mission with no requirement shows "No skill requirements". The checklist follows the selection live.
- **Character rows.** Busy, Wounded and Imprisoned characters are greyed and not selectable, with the reason on a dark band across the row (owner 2026-12-26, "putting the reason for ineligibility over the row"). **Changed 2027-01-01 (same kind of defect as the level-up report above; found in a real render, the band had covered the character's name):** the band now sits directly under the name, in the same column, replacing the detail and location lines of that row; the name stays on the first line, fully legible in `StoneTheme.DimText` (at least 4.5:1), and only the portrait is faded. Reasons: "Busy: Burglary in Pearl", "Wounded, 24 days left", "Imprisoned, 50 days left". Available characters are selectable. Each row shows the skills of that character that count for this mission at the character's own level ("Lockpicking 3, Intimidation 1"); a character with none shows no such line (the role that used to be shown there was removed 2027-01-01) but can still be picked (an extra pair of hands, the number of characters is limited only by the mission's team size). Single-agent missions move the selection to the last tapped row; otherwise rows tick up to the team maximum and a further tap is ignored.
- **Start** is enabled only when the Core check `MissionCoverage` says the mission can start: every requirement covered and the team size within the mission's limits (district type is checked too, MOCK). While it cannot start the button is disabled and **shows what is missing**, for example "Needs at least 2 agents · Missing Lockpicking 2, Intimidation 1". Start calls the Core `MissionRunner` through `MissionPlay`; the dialog closes, the characters become Busy. Team sizes, durations and requirements are MOCK data (`Data/mock_missions.json`). Cancel closes with no change.
- **Running missions** (placement chosen, owner may change): a collapsed row at the bottom of the map's action pane, "Missions in progress (N) · tap to show". Opened, it lists each running mission: name and district, the team, a progress bar and "N days left" (game days, from the Core clock; the bar also fills between whole days). While the clock is Paused nothing moves.
- **Results** (chosen, owner may change): when a mission finishes a stone **result card** appears at the bottom of the screen on any tab and stays until Dismiss (not modal, so the clock and the other screens stay usable). It shows "Mission: success" or "failure", the district and date, the reward in gold on success, on failure the consequence (who is wounded or imprisoned and until when, or control lost in the district) and "<name> can level up (Guild screen)" for any level-up that became pending. Gold in the status bar rises with rewards. Several results stack. **The card pauses the clock** until it is dismissed (owner statement 2027-01-01 above; the month-end and loss cards do too, rival toasts do not; [game-clock.md](game-clock.md) "Auto pause").
- **Guild screen status**: "Idle", "Busy: Burglary in Pearl", "Wounded, 30 days left", "Imprisoned, 50 days left"; it follows the clock while the tab is open. The green level-up arrow appears as before when a level-up is pending. A district's control after a failed mission (MOCK values minus control lost) shows in its panel and on the map.
- MOCK start of a new game: Sela is already on Burglary in Pearl and Jory is wounded for 24 days (stand-ins for the earlier "Away" and "Injured" mockup rows).

Mission rules in the UI (2026-12-30, card "Mission rules in the UI: chance breakdown, outcomes, holdings"; rules in [mission-resolution.md](mission-resolution.md), layout chosen, owner may change; built, headless tested in `tests/integration/mission_rules_ui.gd`, **not tested on a device**):

- **Mission dialog, optional skills.** A second checklist headed **Optional**, one line per optional skill of the mission (MOCK data): a check box, the skill, and who covers it (every assigned character with that skill at level 1 or more) or "not covered". None is needed to start. It sits at the top of the scrolling list (the pinned part above the list stays short so the rows keep room on a phone).
- **Extra characters.** The line "Extra characters N of 3" counts the assigned characters beyond the mission's team size (`teamMin`). The list takes up to `teamMin` + 3 picks: a further tap on a row is ignored. Character rows keep their height (72 px with the portrait; the card text said 44 px, which is the minimum touch height of the other buttons).
- **Success chance line**, pinned above the buttons and updated at once when a character is ticked or unticked. Format (chosen): `Success chance 85%: base 50, Lockpicking level +20, optional Disguise +20, extras +15`; only terms that add something are listed (a stealthy mission also lists `Infamy -6 (infamy 3)` and `Intel +8 (level 2)` while each is not 0, after the extras and before the perks; owner 2027-01-02, [mission-resolution.md](mission-resolution.md)); when the sum differs from the capped value, ` -> capped at 100` follows (for example `Success chance 100%: base 50, Thievery level +40, optional Stealth +20 -> capped at 100`). The terms come from Core `MissionChance.SuccessChance` (no rule in the UI).
- **Cost.** A mission with a cost (the two Establish missions, 50 gold) shows "costs 50 gold" in the dialog header and "50 gold" at the right of its row in the district's mission list; Start is disabled with "Not enough gold (need 50)" when the guild has less (joined with any other missing reason by " · "). An Establish mission whose holding exists is greyed "Already established" in the list.
- **Result card.** Success: the reward, "Intel +1 in <district>" for Gather Intel, "<Holding> established in <district>" for an Establish mission, control and level-up lines as before. Failure: the outcome name in the owner's words in the heading size (**Clean Getaway, Close Call, Fight Broke Out, Character Captured, Character Wounded, Character Killed**), "Failure score: N" (the score after the Safehouse bonus), "Safehouse bonus +20" only when the bonus applied, "Infamy +1" for every outcome except Clean Getaway ("Infamy stays at the maximum" when infamy was already at the cap of 10; chosen), and, for Captured, Wounded or Killed, the affected character with the portrait and what happened ("<name> was killed" or "<name> is imprisoned, back in N days"). The status bar infamy pips follow at once. A killed character is gone from the Guild screen; if that empties the roster the dissolved popover follows once the result card is dismissed.
- **Action pane.** The district's mission list shows only the missions the district allows (rules in Core: Scry in the Academy and Temple only, Establish Storehouse in Warehouse, Docks, Marina, Smugglers' Shore and Off Market, Establish Safehouse everywhere except Citadel, Ironhold and Old Guard). Under the name and the Headquarters line it lists "Your holdings here" with the player's Storehouse and Safehouse in that district.
- **Map marks** (chosen): next to the Headquarters star above the district label, a small tan crate for a Storehouse and a small house for a Safehouse, drawn by both renderers; they take label space like the star.
- **Holdings screen.** The Headquarters, then every Storehouse and Safehouse: a 36 px icon per kind drawn in code in the stone style (keep with battlements, crate, house with a door), the name, a kind tag and the district name. The Headquarters row opens nothing. A Storehouse row opens its inventory view in place of the list: a Back button, the holding's name and district, the heading "Inventory" with the capacity line ("12 of 40") and the items: name, kind tag, "N gold each", quantity and value (quantity x base value), or "Empty" (built 2027-01-02, card 5 of 7; see [guild-assets.md](guild-assets.md)). A "Contacts" section at the bottom of the list shows the supplier contacts (district, item kinds), or "No supplier contacts yet". In debug builds a DEBUG block at the end of the Holdings list adds a test item and a supplier contact (REMOVE when missions produce them). A Safehouse row opens an info card: "Adds 20 to the failure score of missions in this district: a safer outcome when a mission fails." with a Back button.
- **Month-end card income lines** (card "Rival debug view", chosen, owner may change): the district income lines ("Market: +25 gold", one per district the player holds) sit in a scroll box four lines high under the gold line, so the card stays compact on a 360 px phone however many districts are held. Line height on a device not verified.
- **DEBUG rival view (debug builds only, marked `DEBUG-ONLY (REMOVE)`).** In the map's DEBUG panel, below the roll controls: each rival with goal, gold, characters, districts held and current missions; a days box and a button that fast-forwards N days at the top clock speed; a Rivals ON/OFF toggle (default ON); and two helper buttons that give the selected district to a rival or to you. The rival goal appears nowhere else. See [rival-ai.md](rival-ai.md).
- **DEBUG (debug builds only, marked `DEBUG-ONLY`, remove later).** In the map's DEBUG panel: Chance 0, Chance 100 and Chance auto set the success chance of the next mission to resolve; a number box with Force score and Score auto sets the failure score it rolls (before the Safehouse bonus); "Give Storehouse here" and "Give Safehouse here" add a holding to the selected district without the Establish mission (the MOCK roster has nobody with Streetwise, which Establish Safehouse needs). The forced values last for one mission. Backed by `MissionRunner.DebugForcedChance` and `DebugForcedScore` in Core.

Events, intel panes and character locations (2026-12-30, card "Events screen, intel panes by level, character locations in the UI"; rules in [intel-levels.md](intel-levels.md), the five levels and the location rule are the owner's statements verbatim there; every layout detail below is chosen, owner may change; built, headless tested in `tests/integration/events_and_intel_ui.gd`, **not tested on a device**):

- **Tab bar.** Five tabs: Map, Guild, Hires, Holdings, **Events**. No label was changed. At 360 px wide each tab is 59 to 84 px wide (Holdings is the widest label, 68 px of text) and at 390 px 68 to 84 px; every label fits, checked by `main_ui_layout.gd` MUI-18.
- **Events tab badge.** A small orange rounded badge at the top right of the tab with the number of log entries not yet seen ("99+" above 99); gone when the Events screen is shown.
- **Events screen.** Heading "Events"; one stone row per log entry, newest first: the game date (small) and the text (loss notices in the warning colour, failure messages gold). Tapping an entry about a district pauses the clock (manual pause), shows the map with that district selected and centred (owner statement 2027-01-01 above). Empty: "Nothing to report yet. Notices of rival operations and your losses appear here."
- **Toast.** A small stone panel at the top of the content area, 3 real seconds per entry, queued one after another, for every log entry. Tappable (2027-01-01): a tap dismisses it at once, pauses the clock, shows the Map tab and selects and centres its district; only the panel takes the tap, the rest of the screen keeps its gestures; ignored when the game is over or a popover shows.
- **District action pane by intel level.** Level 0 "Unknown: you need intel here to see who controls it"; level 1 the controlling guild and control; levels 2 to 5 add "Operation notices: level N (...)"; level 5 adds the "Rivals here" section (holdings with owner colour, kind and owner; characters with portrait, name and guild; running rival missions). Under the five intel pips a small text tells what the next level reveals. Missions locked by intel say "Need intel 5 here".
- **Guild screen and mission dialog.** "In <district>" (and the mission while on one) on each Guild row; "In <district>" under each character in the mission dialog (rows are 84 px high instead of 72).
- **DEBUG.** Buttons 0 to 5 in the map's DEBUG panel set the player's intel in the selected district (marked for removal with the panel).

List screens (implemented with MOCK data, card 5 of 5; layout per the mockups, chosen, owner may change; see [frontend.md](../design/frontend.md) "List Screens"):

- Guild: a plain scrolling list of all characters: portrait, name, status, monthly wage, the six D&D stats (STR DEX CON INT WIS CHA), level with missions attempted and succeeded, and skills as chips. A list only, no detail screen (owner statement; a detail view stays an open question). Owner 2026-12-28: a character who earned a level also shows a green upward arrow button on the row, opening the level-up screen (built 2026-12-28, headless tested only; chosen: a stone button, arrow drawn in code). **Changed 2026-12-29 (owner statement above):** the button sits **under the portrait** in the left column, as wide as the portrait (56 px) and 48 px high, so the text column is exactly as wide in every row with or without it and nothing is reserved on the right. Debug builds also show a DEBUG control on each row (temporary, see [character-progression.md](character-progression.md)).
- Hires: this month's candidates, each with portrait, name, source, stats, skills, fee, wage and a Hire button that hires through `GuildState.TryHire` (fee deducted, character joins the roster; greyed with "Not enough gold (need N)" above it when gold is below the fee; the header shows "Your gold: N"; 2026-12-29, [guild-finances.md](guild-finances.md) "UI"). The status bar gold is live and the bracket beside it, "(-380)", is the total monthly wages due ("(-0)" with an empty roster). On the first day of a month a stone month-end result card shows the wages paid, any dropped characters and the gold before and after (same style as the mission result card, queued behind it). Owner statement: changes every month, base is 3 randomized candidates, possibly more from areas under your control. The generator is plain Core logic with a seeded `Random` (same seed, same candidates; always 3 base; extras are a parameter). All names, stat ranges, wages, fees, the seed and the one extra candidate "from a controlled slum" are MOCK. Not implemented: the monthly refresh itself, how many extras an area yields.
- Holdings: the list of the player's holdings. Since 2026-12-29 (owner statement above) it starts with only the **Headquarters**, in the player's starting district; since 2026-12-30 it also lists every Storehouse and Safehouse the player has established, with the Storehouse inventory view and the Safehouse info card (see "Mission rules in the UI" above). The map shows districts the player has no intel on as unknown (dark hatched, "no information"), and the action pane shows "Unknown: need intel" for the owner and control ([city-map.md](city-map.md), [new-game.md](new-game.md)). The New Game button wiring (fresh random seed), the DEBUG seed display and the final visuals of these screens are a separate card.
- Portraits are the owner's art (54 square images, see [characters.md](characters.md)), drawn in a square 56 px frame with a gold border (chosen; the mockups showed a 6:7 silhouette). Names and portraits are random per character, and the first name matches the portrait's gender (2027-01-01, [characters.md](characters.md)); the MOCK name lists are in `game/data/mock_character_names.json`, the portrait genders in `game/data/portrait_gender.json`.

Level-up screen (owner statement 2026-12-28, verbatim in [character-progression.md](character-progression.md); built 2026-12-28, headless tested only, not on a device; layout details chosen, owner may change, described in [character-progression.md](character-progression.md) "Built UI"):

- Opened from the green upward arrow button on a character's row in the Guild screen. Shows the Guild listing information for that character at the top and all skills below, each with three circles (filled dark blue for levels held). Clicking a skill name levels it up.
- **Save and Cancel are pinned to the bottom of the screen** (owner-stated): they stay in view while the skill list scrolls.
- Skills that cannot be taken are greyed and show the reason (chosen). **Owner report, 2027-01-01, verbatim:** "In the level up screen, you can't read the skill name if there is a stat problem keeping you from taking that skill. I still want to be able to see what skill it is. See screenshot." **Chosen layout (owner may change):** the first line of every row is the skill name and its stat (`Disguise (Cha)`), dimmed but at least 4.5:1 contrast when the row cannot be taken; the reason (`Needs Wis 10 (has 7)`) is on a second line under it in the warning colour; the three circles stay on the right; rows are 68 px high (at least the 44 px touch height); a tap on a blocked row does nothing. Details and the cause: [character-progression.md](character-progression.md) "Built UI". Headless tested (`tests/integration/name_visibility.gd`) and checked in a real render (Godot with the OpenGL driver on the host desktop, screenshots read with the vision tool); **not tested on a device**.
- Chosen: the screen replaces the Guild list (not a modal), the status bar and tab bar stay, the footer sits above the tab bar inside the safe area margins.

Guild screen layout fixes (owner statement 2026-12-29; chosen details, owner may change; headless tested at 360x740 and 390x844, **not tested on a device**):

- Level-up arrow under the portrait (see above); the left column is the portrait width in every row.
- Header ("N agents, M gold per month") **wraps onto a second line** when it does not fit next to the title (right-aligned); it is not shortened. The same header frame is used by Hires and Holdings.
- Wage text is always the full "NNg/mo" and never cut; the name line shrinks (trimmed with an ellipsis) instead. The status line wraps instead of being cut.
- The six stat boxes use a 2 px inner margin so they fit inside the row padding with a margin on both sides at 360 and 390 px wide.
- DEBUG control (debug builds only): the label, then the two buttons **stacked** one under the other at full width, so their text is never cut.
- A 64 px empty pad (about the tab bar height) ends the list so the last row scrolls clear of result cards that float over the bottom of the screen. The tab bar itself is outside the scroll area.

Time controls (owner statements 2026-12-28, see Owner Statements; built with the choices below, chosen, owner may change; see [frontend.md](../design/frontend.md) "Time Controls"). **Not tested on a device**, only in headless Godot with pushed input events:

- **Changed 2026-12-29 (owner statement above): no visible boxes.** Only the glyphs, Pause, Play and 2x, float at the top right of the map, over it (not in the status bar, which shows the date, gold, wages due and infamy). No backing, border or button background; the buttons are invisible hit areas with empty styles in every state. Glyphs (pause bars, one triangle, two triangles) are chosen.
- Clickable and mutually exclusive. Chosen, owner may change: the selected speed is its glyph in gold with a small gold underline bar; unselected glyphs are pale stone; every glyph has a faint dark shadow so it stays readable over any district colour. Pressed feedback is a brief glyph enlargement and brightening, no box. Default Pause (chosen). Pressing the selected one again changes nothing.
- They set a `TimeSpeed` value (Paused, Play, Double) in `TimeState` in Core, which the game clock reads at once (see below). The pressed look follows the real speed, also when it is set from code.
- Size (chosen): three invisible 48 x 48 px hit areas side by side with no gap (evenly spaced, one line, same height), 144 x 48 px in all, 8 px from the top and right edges of the map (6 px until 2027-01-01, see the owner report above; the map hint keeps its 6 px inset). That is about 5% of the map area at 390 x 844 and 7% at 360 x 640. The map hint "MOCK map" is at the bottom right and is not covered. The hit areas can cover the top right of the city; the map can be panned and zoomed so any district can still be reached.
- A touch on the buttons does not pan, zoom or select a district underneath, and a finger resting on a button does not take part in a pinch.
- Visible on the map screen only (chosen: the other screens have no map).

Game clock and date display (owner statement 2026-12-28 above; built, headless tested, **not tested on a device**; details and chosen values in [game-clock.md](game-clock.md)):

- The date is the first item at the left of the status bar, formatted like "20 January 1312", and changes when the day changes. It starts at 1 January 1312 (only the year was stated; day and month chosen, owner may change). It **replaces the old "MONTH 4" item**: that counter was a MOCK constant with no source, and the date supersedes it.
- The clock runs at 1 game day per real second at 1x (owner-stated), 2 days per second at 2x (chosen), and stands still on Pause (default). It runs only after New Game and on every tab.
- Status bar fit (chosen, needed so the date fits a 390 px portrait phone without clipping; checked down to 360 px wide): the wages text is now "(-380)" instead of "(-380 due)" (the colour still marks it as wages due), the gap between items is 3 px instead of 5, and the infamy pips (ten since the owner's cap of 10, 2026-12-30) are 4 px wide with no gap between them (they were six pips, 8 px wide and then 6 px wide with a 1 px gap): ten pips take 40 px, the six old ones took 41. Gold, wages and infamy are kept. The bar stays one thin row.

Title screen (owner statement 2026-12-28; built with the choices below, chosen, owner may change; see [frontend.md](../design/frontend.md) "Title Screen"):

- The game launches on the title: the text "Underhanded Empire" large (46 px) on a carved stone plaque in the engraved heading style of the theme (procedural, no art), a New Game button and a Continue Game button.
- New Game opens the New Game settings screen (below); its Start builds the world from the settings and the seed shown and switches to the map view (the main screen, Map tab selected), centred on the player's starting territory ([new-game.md](new-game.md)). Debug builds also have a DEBUG panel on the map screen (seed, new game with a seed, set intel to 1; marked for removal).
- Continue Game does nothing. It is shown looking disabled (dimmed) but can still be pressed, with no effect (chosen).
- The app display name (`project.godot`, so the window title) and the Android export preset label are "Underhanded Empire". The Android package id (`com.markab3.adventurersguild`), namespaces, solution and folder names are unchanged (item 1d in [open-questions.md](../notes/open-questions.md)).
- The only way back to the title is OK on the game-over popover (below). No menu button or Android back path exists (open question below).

Game-over popover (owner statement 2026-12-29, verbatim; built, headless tested, **not tested on a device**; rules in [victory-and-rivals.md](victory-and-rivals.md)):

> "Add the lose condition for the situation where you run out of characters. If you hit that point it should show a popover thing that says, "You no longer have any more characters and your guild is dissolved." Have an OK button and when you press it it goes back to the main menu"

- "Main menu" is the Underhanded Empire title screen, the only menu that exists.
- When the guild has no characters left, a modal popover (`DissolvedPopover.cs`) shows centred over everything: a stone panel with the exact text `You no longer have any more characters and your guild is dissolved.` and one OK button (56 px high), behind a dark scrim (72% black) that stops every touch, so the map, tabs and time controls cannot be used. The panel is 290 px wide so it fits 360 px phones (chosen).
- It appears after any result card has been dismissed; if the month-end card that dropped the last character is showing, the popover comes immediately after it is dismissed (chosen, owner may change).
- The game clock is forced to Paused and the time buttons do nothing while the game is over.
- OK returns to the title (New Game, Continue Game). Continue Game stays a no-op. New Game starts a fresh game: gold 160 (the default; was 1,240 until 2027-01-01), the two generated starting characters (the default; was four) (a fresh seed each time), three fresh hire candidates, 1 January 1312, clock paused, no running results.
- The Android back button does nothing while the popover shows (chosen).
- DEBUG (debug builds, marked for removal): `Keep one` and `Empty roster` buttons at the end of the Hires list.

Victory and no-holdings popovers, loss cards, target picker and rival DEBUG controls (card 4 of 4, 2026-12-30; built, headless tested, **not tested on a device**; every text, size and layout here is chosen, owner may change; details and the interpretations in [victory-and-rivals.md](victory-and-rivals.md) and [missions.md](missions.md)). Owner statement (2026-12-30), verbatim:

> "Rivals get wages and infamy and should not know the whole map."
>
> "Add the win condition for only 1 guild standing."
>
> "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out"

- **Popovers.** The same stone panel, scrim and one OK button as the dissolved popover, three node names: `DissolvedPopover` (no characters, the owner's sentence), `NoHoldingsPopover` ("You no longer have any holdings and your guild is dissolved."), `VictoryPopover` ("Every rival guild has fallen. Tor-Caelis is yours."). OK returns to the title; New Game is fresh. They appear after any month-end, mission result or loss card showing at the time.
- **Loss card.** Stone card with a Dismiss button, in the result card stack: "Your Safehouse in Docks was destroyed" / "Mara was killed by Crimson Hand", with the date. The owner has not asked for it.
- **Mission dialog.** Root Out Enemy Holding and Call in Hit show a target list above the optional checklist (rows 56 px high, guild colour swatch); Start says "Choose a target" until one is chosen.
- **DEBUG panel (marked for removal).** Rival list with goal, gold, infamy, characters, holdings, intel count, districts held, missions; buttons: eliminate the chosen rival, force a win, force the no-holdings loss, fast-forward N days, plus the earlier controls.

Everything else: TBD.

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Screen contents beyond the owner statements above (mockups show placeholders)
- Flavor text on selecting a district: built as chosen above (under the name and type tag, italic, nothing for a district without text, shown whatever the intel); the owner may change where, how, and whether Unknown districts show it, and the text for districts with no owner description (owner: "Each district should get this flavor text shown when you select it."; [districts.md](districts.md))
- The New Game settings screen: the built layout, controls and look are chosen (owner stated only the list of settings and that the seed to be used is visible); whether settings are remembered between games (chosen: not)
- Orientation is resolved as portrait (chosen, owner may change): the owner's notes put the map on top and the action pane at the bottom. Landscape is not designed
- Character detail view (the owner asked only for a list of characters)
- What happens after a mission is sent
- Control saturation scale (how control level maps to colour saturation)
- How stale information about rival-controlled zones is aged
- Fantasy city map art direction (owner remark: medieval fantasy city map look; see [../mockups/README.md](../mockups/README.md))
- Behaviour on small phone screens (see [mobile.md](../design/mobile.md))
- Resolved by the owner (2026-12-28): map navigation is pinch to zoom and tap and drag to pan (built, not tested on a device)
- Zoom limits (minimum and maximum zoom, whether panning is clamped to the map edge): chosen and built (min = whole city fits, max = 2.5 pixels per map unit, pan clamped to the map; see [frontend.md](../design/frontend.md)); owner may change
- How big the final city is (the owner said at least 20 zones for now; the MOCK map has 28)
- Game clock: built; month rollover, pay timing, calendar details (leap years), behaviour while the app is in the background and auto-pause on further events (rival notices, level-up) are open; auto pause on the player's own result, month-end and loss cards is built ([game-clock.md](game-clock.md)); the 2x factor is chosen
- Save and continue behaviour: what Continue Game loads, what New Game does to an existing save, and what Continue does when there is no save
- Title screen art and music
- Level-up screen: full screen or modal, and whether the tab bar stays visible (the owner stated only that Save and Cancel are pinned to the bottom)
- Whether the player can return to the title screen from the game other than by losing (e.g. a menu button or the Android back button); none exists (the Android back button does nothing on the game-over popover, chosen)
- Whether the time controls stay visible when a mission dialog or other modal is open, on other screens, or hide, and what Pause means for the UI (only the clock is paused; dialogs and screens stay usable)
- Where the time controls go if the status bar is meant to hold them after all (owner moved them over the map on 2026-12-28)
- Package id, app name and repository rename for the new title (item 1d in [open-questions.md](../notes/open-questions.md))
