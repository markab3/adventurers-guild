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

TBD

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
- Map navigation (pan, zoom, select section)
