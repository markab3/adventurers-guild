# Frontend

## Technology

Godot 4 with C# (ADR-001).

## Responsibilities

TBD

## Godot Client Architecture

TBD

### Scene Structure

TBD

### Autoloads / Singletons

TBD

## Display State

TBD

## UI and Navigation

Source: owner statements of 2026-12-26, recorded verbatim in [main-ui.md](../features/main-ui.md). Mockups: [../mockups/README.md](../mockups/README.md); all mockup values are placeholders.

Owner-stated:

- Android layout: map on top, action pane at the bottom, a thin status bar at the top showing budget and infamy.
- Style resembles Baldur's Gate 1 and 2 in look and feel (not an exact match): carved stone that is physically pressed in.
- Main screen shows the city map. Control is shown by saturating the area with the player colour. Zones controlled by other players are shown in their colours, but only with the last obtained information, which may diverge from reality.
- Selecting an area shows the bonus for controlling it and the available missions at the bottom. Selecting a mission opens a dialog listing available characters; ineligible characters are greyed out with the reason over the row.
- Further screens: a list of all characters; a list of available hires (changes every month, base 3 randomized candidates, possibly more from areas under the player's control); a list of holdings (buildings) with drill down into storehouses for inventory.

Mockup choices (chosen, owner may change): portrait orientation; status bar with budget and infamy; bottom tab bar Map / Guild / Hires / Holdings; legend strip; hatching for stale rival information; "no information" for unknown districts.

Open: character detail view, what happens after a mission is sent, control saturation scale, how stale information is aged, fantasy city map art direction (see [../notes/open-questions.md](../notes/open-questions.md) item 1c).

## Assets and Art Pipeline

TBD
