# Guild Assets

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

- Guild assets: buildings and items.
- You need an HQ, and can have Storehouses to hold items.
- Screen (owner, 2026-12-26, see [main-ui.md](main-ui.md)): "a screen listing your holdings (buildings) with drill down into storehouses for inventory".

See also [section-types-and-yields.md](section-types-and-yields.md) (contraband items come from the docks).

## Owner Statement: random New Game, headquarters, four characters, intel (2026-12-29, verbatim)

> "I also want to make the New Game button actually create random conditions. When you click on New Game it should start you out with a single territory and a single holding and that should be called your headquarters. I think right now it's labeled Thieves' Warren so change it to headquarters."
>
> "You should start out with four characters, each of them level 1, with random stats and random skills. The number of enemy guilds is fine but I also want to implement a system where you have to have a level of intel on a territory to know if it is controlled by a rival guild. Right now it just shows on the map."
>
> "For every guild every other guild should start the same way: four characters, one territory each, and that's it"

(Note: the owner's last sentence reads "For every guild every other guild should start the same way"; recorded as written. Meaning taken, chosen, owner may change: every guild, the player's and every rival, starts the same way.) How this is built and every interpretation: [new-game.md](new-game.md).

## Requirements Satisfied

REQ-021 (see [requirements.md](../spec/requirements.md))

## Behaviour

- The player starts with ONE holding, called the **Headquarters** (owner 2026-12-29: "a single holding ... called your headquarters"), located in the player's random starting territory. Rival guilds start the same way (a headquarters in their territory). Built 2026-12-29, REQ-021.
- The Holdings screen lists the holdings: today only the Headquarters, not tappable. The MOCK storehouses and their inventories (slots, items) are removed; the owner said storehouses exist ("can have Storehouses to hold items") but they are not built and no item data exists. Storehouses come in a later card.
- The headquarters is no longer a named district: the district formerly called "Thieves' Warren" is now the ordinary district "The Warrens" ([new-game.md](new-game.md)).
- Everything else: TBD.

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Whether rival guilds have holdings other than a headquarters (chosen: not at the start)
- Other building types
- Storehouse capacity and cost
- Item catalogue and item use
- HQ upgrades, if any
