# Main UI

**Status:** Draft

## Summary

Skeleton. Contains owner-stated facts (2026-12-25, 2026-12-26) and clearly marked mockup choices; everything else is TBD.

## Owner Statements

Owner statements of 2026-12-26 (verbatim), approved together with the UI mockups in [../mockups/README.md](../mockups/README.md):

> "Since this is an android app, the layout should probably be adjusted with action pane at the bottom and map on top, with a thin status bar showing budget and infamy at the top."

> "General style of UI elements should resemble Baldur's Gate 1 and 2 in look and feel. Don't match exactly, but it should look and feel like carved stone that you are physically pressing in like that."

> "Main screen will show the city map. Show control by saturating the area with your player color. Show colors for other zones controlled by other players but only show the last obtained information - which will diverge from reality. Click on an area to show what bonus it gives for controlling it and what missions are available at the bottom. When you select a mission, show a dialog with available characters, greying out ineligible characters and putting the reason for ineligibility over the row."

> "There needs to also be the following screens: a screen that just lists out all your characters; a screen listing available hires (this changes every month - base is 3 randomized candidates with possibly more from areas under your control); a screen listing your holdings (buildings) with drill down into storehouses for inventory."

**Superseded** (2026-12-25, changed by the owner for Android by the first statement above): "Main UI: overhead map view of the city on the left, a panel on the right for controls."

## Mockup choices (chosen, owner may change)

Chosen by the worker when building the mockups; these are not owner statements. The owner approved the mockups on 2026-12-26 and may change any of them. All values in the mockups are placeholders.

- Portrait orientation (follows from the owner's "map on top, action pane at the bottom").
- Status bar at the top showing budget and infamy.
- Bottom tab bar with four tabs: Map, Guild, Hires, Holdings.
- A legend strip on the map screen.
- Hatching marks stale rival information on the map.
- Districts the player has no information about show "no information".

## Requirements Satisfied

TBD (no requirements defined yet)

## Behaviour

Map screen (implemented with MOCK data, card 3 of 5; choices are chosen, owner may change; see [frontend.md](../design/frontend.md) "City Map Screen"):

- The map fits its area (no pan or zoom). Tapping a district selects it (gold ring) and fills the action pane; other behaviour is TBD.
- Fill by owner state: yours in the player colour, more saturated with higher control, with a border that is solid at or above a mock threshold and dashed below it; other guilds in their colour with hatching and a "last known: M<n>" age label; districts with no information dark and hatched.
- Action pane for a selected district: name, type tag, control bar with a threshold tick, intel pips, the bonus for controlling it, and the mission list. Missions that are not available are greyed with the reason shown.
- A legend strip sits under the map.
- Everything shown (control levels, threshold, intel, missions, bonuses, rival names and colours, ages) is a placeholder from the mockups, kept in one MOCK file. None of it is a rule.

Mission dialog (implemented with MOCK data, card 4 of 5; layout per `mockups/mission.png`, chosen, owner may change; see [frontend.md](../design/frontend.md) "Mission Dialog"):

- Tapping an unlocked mission in the action pane opens a modal dialog: mission title, district, a team-size line, a scrollable list of characters (portrait, name, role, the relevant skill, a selection tick), and Cancel and Send buttons. Locked missions do nothing.
- Ineligible characters are greyed out with the reason laid over the row. Real rules (owner-stated): a Pickpocket mission needs Pickpocketing skill level 1 or more; characters away on a mission or injured are ineligible. Everything else (which skills other missions use, injuries, who is away, names, roles) is MOCK.
- Team-size line comes from MOCK data. Only the owner statement is real: some missions are single agent, others need a team, extras may be added to some. Single-agent missions without extras move the selection to the last tapped row; where extras are allowed more rows can be ticked; Send is enabled once the required number is selected.
- Send closes the dialog and marks the selected characters Away in mock state (a later dialog shows them as away). Nothing is resolved: no success chance, outcome, duration or reward (undecided by the owner). Cancel closes with no change.

List screens (implemented with MOCK data, card 5 of 5; layout per the mockups, chosen, owner may change; see [frontend.md](../design/frontend.md) "List Screens"):

- Guild: a plain scrolling list of all characters: portrait, name, role, status, monthly wage, the six D&D stats (STR DEX CON INT WIS CHA) and skills as chips. A list only, no detail screen (owner statement; a detail view stays an open question).
- Hires: this month's candidates, each with portrait, name, source, role, stats, skills, fee, wage and a Hire button that moves the character into the MOCK roster. Owner statement: changes every month, base is 3 randomized candidates, possibly more from areas under your control. The generator is plain Core logic with a seeded `Random` (same seed, same candidates; always 3 base; extras are a parameter). All names, stat ranges, wages, fees, the seed and the one extra candidate "from a controlled slum" are MOCK. Not implemented: the monthly refresh itself, fee payment, how many extras an area yields.
- Holdings: list of buildings (headquarters, storehouses); tapping a storehouse shows its inventory with a Back button. Buildings, slot counts and items are MOCK.
- Portraits are the generic procedural silhouette; no art was produced.

Everything else: TBD.

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Screen contents beyond the owner statements above (mockups show placeholders)
- Orientation is resolved as portrait (chosen, owner may change): the owner's notes put the map on top and the action pane at the bottom. Landscape is not designed
- Character detail view (the owner asked only for a list of characters)
- What happens after a mission is sent
- Control saturation scale (how control level maps to colour saturation)
- How stale information about rival-controlled zones is aged
- Fantasy city map art direction (owner remark: medieval fantasy city map look; see [../mockups/README.md](../mockups/README.md))
- Behaviour on small phone screens (see [mobile.md](../design/mobile.md))
- Map navigation: pan and zoom (not built; selecting a district is by tap, chosen)
