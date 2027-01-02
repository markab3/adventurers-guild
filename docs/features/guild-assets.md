# Guild Assets

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25, 2026-12-29 and 2026-12-30); everything else is TBD or chosen (marked).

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

## Owner Statement: Storehouse and Safehouse (2026-12-30, verbatim)

Quoted exactly as written. The full 2026-12-30 statement (chance, failure outcomes, Scry) is in [missions.md](missions.md) and [mission-resolution.md](mission-resolution.md).

> "Having a Safehouse in the district of the mission adds 20% to your score when determining negative effects."

> "Add "Establish Storehouse" mission to warehouse, docks, Marina, smugglers' Shore, and off market. This costs 50 gold and on success puts a Storehouse holding on the district."

> "Add "Establish Safehouse" mission to all districts except citadel, ironhold and old guard. This costs 50 gold and on success puts a Safehouse holding in the district."

Facts (a summary of the quotes, not extra rules): a Storehouse and a Safehouse are holdings that stand in a district. A Storehouse is put on the district by a successful Establish Storehouse mission (Warehouse, Docks, Marina, Smugglers' Shore, Off Market; 50 gold). A Safehouse is put in the district by a successful Establish Safehouse mission (every district except Citadel, Ironhold and Old Guard; 50 gold). A Safehouse in a mission's district adds 20% to the score that decides negative effects when a mission fails. This agrees with the earlier owner statement "can have Storehouses to hold items".

Interpretations, all **chosen, owner may change** (docs ahead of code, not built):

- Both become holdings of the guild, each tied to a district, and are shown on the Holdings screen with name, kind and district. The Headquarters stays as it is.
- At most one Storehouse and one Safehouse per district. Once one exists the mission is listed in that district greyed "Already established".
- The 50 gold is charged when the Establish mission is started, not refunded on failure; Start is disabled with "Not enough gold (need 50)" when the gold is below 50.
- Owner, 2026-12-30: "You must have control over a district to be able to establish Storehouse or Safehouse". An Establish mission needs the acting guild to hold the district (control at or above the threshold and the highest there); otherwise it is listed locked "Need control of this district". This replaces the earlier chosen "allowed whoever controls it". A holding already built stays when control is lost later (chosen, owner may change); a destroyed holding can be rebuilt only with control. See [mission-resolution.md](mission-resolution.md), REQ-055.
- The Storehouse inventory is BUILT since 2027-01-02 (card 5 of 7, see "Items, contacts and Storehouse inventory" below): its drill-down lists the items and the capacity; the earlier line "No inventory system yet" is gone.
- A Safehouse has no other effect than the failure-score bonus (20 points added to the score, capped at 100; see [mission-resolution.md](mission-resolution.md)).
- Holdings also count toward the future "no holdings" lose condition ([victory-and-rivals.md](victory-and-rivals.md); built as Core logic 2026-12-30, a guild with no holdings is eliminated).
- MOCK requirements: Establish Storehouse needs Persuasion 1, Establish Safehouse needs Streetwise 1, team 1, duration 20 days.

## Holdings can be destroyed (2026-12-30, later; chosen, owner may change; BUILT as Core logic 2026-12-30, card 2 of 4: `WorldState.DestroyHolding`, see [mission-resolution.md](mission-resolution.md) "Targets and elimination effects"; the Holdings screen simply lists what the record holds)

Owner statements: Root Out Enemy Holding, "Attempt to remove an enemy's holding from a district." ([missions.md](missions.md)); "Lose when you have no characters OR no holdings (buildings)" ([victory-and-rivals.md](victory-and-rivals.md)); and, 2026-12-30, verbatim: "Rivals get wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out". Interpretations, **chosen, owner may change**:

- A holding can be destroyed by a successful Root Out Enemy Holding mission of another guild: it is removed from its guild. This applies to every holding kind, the Headquarters included, and to the player's holdings and the rivals'.
- Every guild's holdings count toward standing: a guild with no holdings is eliminated (its remaining characters are disbanded, its control zeroed); the Headquarters, Storehouses and Safehouses all count. Rivals have holdings of the same kinds; they start with a Headquarters and do not build others in this card.
- Whether enemies can see where holdings are: open (chosen: a guild knows the holdings in a district only while its intel there is 1 or more).

## Owner Statement: Headquarters income (2026-12-30, verbatim)

> "New rule - HQ grants 80 gold/month. Characters cost 20 gold/month plus 5 / month per level past 1."

Facts (a summary of the quote, not extra rules): the Headquarters grants 80 gold a month. Interpretations, **chosen, owner may change** (built in Core 2026-12-30; full text in [guild-finances.md](guild-finances.md) interpretation 13):

- Every guild that owns a Headquarters earns the 80, the rivals too (they start with a Headquarters, [new-game.md](new-game.md)).
- It is credited at month end with the district income, before the wages, and shows on the month-end card as `Headquarters: +80 gold`.
- It stacks with district income: a Headquarters in the Docks (30) held by its guild earns 30 + 80; the two sources are counted once each.
- A destroyed Headquarters stops it (the holding is removed, see "Holdings can be destroyed" above).
- The amount is data (`Data/holding_income.json`, holding kind to gold per month): only the Headquarters has an entry. Storehouses and Safehouses earn nothing and cost nothing (no statement; open question).
- Whether the income changes if the Headquarters is relocated is not decided (nothing relocates it).

## Items, contacts and Storehouse inventory (owner 2027-01-02: "Go ahead with all, Including items and contacts"; BUILT 2027-01-02 as a system, card 5 of 7: Core, data and the Holdings screen; NO mission produces or uses items or contacts yet (card 6 of 7); design chosen, owner may change; every number MOCK)

Owner statements that apply: Storehouses hold items (2026-12-25, above); the Docks run Contact Supplier (a supplier contact for certain types of items) then Smuggle (on completion you get an item from a contact; contact first); Fence Items sells items discreetly; Purchase Contraband exchanges money for contraband items; Burglary gives a larger amount of money AND items; Heist gives a significant item (2026-12-25 and 2026-12-29, [missions.md](missions.md), [district-rewards.md](district-rewards.md)).

### As built (card 5 of 7; all chosen, owner may change)

- **Items.** `Data/mock_items.json` (MOCK): 14 items with `id`, `name`, `kind`, base `value` in gold and a `description`. Kinds: Contraband (Smuggled Spirits 30, Fine Silks 45, Forbidden Tomes 60, Poppy Tar 40, Rare Spices 35, Unstamped Coin 25), Loot (Silver Candlesticks, Jewelled Goblet, Merchant's Ledger, Gilded Snuffbox), Curio (Museum Curio, Saint's Relic: the "significant items"), Tool (Custom Lockpicks, Forged Seals). Items stack by id: a stack is an id and a quantity, and each unit takes one unit of capacity.
- **Storehouse inventory.** A Storehouse holds 40 item units (`storehouseCapacity` in the same file, MOCK). The guild holds items per Storehouse (`WorldState.Inventory`). The Headquarters and Safehouses hold no items. A stack goes whole into one Storehouse: the guild's Storehouse in the wanted district (the mission's district) when it has room, else the first Storehouse with room, else the add is refused and nothing changes; a stack is never split. A mission that would yield items cannot START when no Storehouse has room: the Start button is disabled with "No storehouse space" (`StorehouseInventory.StartBlock`; built and tested in Core, used by missions on the next card). A destroyed Storehouse loses its items, also when its guild is eliminated. Moving items between Storehouses is NOT built. Core API: `InventoryOf`, `ItemsIn`, `Add`, `AddTo`, `Remove`, `RemoveFrom`, `Used`, `Free`, `CountOf`, `FindSpace` ([data-model.md](../design/data-model.md)).
- **Contacts.** A `SupplierContact` is `{id, guildId, districtId, itemKinds, createdDate}`: it belongs to the guild that made it (owner 2026-12-29: "a supplier contact for certain types of items"), `itemKinds` are 1 or 2 Contraband item ids chosen at creation from the district's stock list (`game/data/district_stock.json`, MOCK: Docks, Smugglers' Shore, Marina, North Lighthouse, North Gate, Main Gate, South Gate, Off Market) with the seeded `Random`. A guild may hold several contacts, at most one per district: a second success in the same district adds no contact and no item kind and the result says "Already known". A district with no stock list has no supplier ("No supplier here"). `SupplierContacts.MakeContact` is the API the Make Contact with Supplier mission will call.
- **Holdings screen.** The Storehouse drill-down shows the capacity line "12 of 40" and the items (name, kind tag, "N gold each", quantity, value = quantity x base value; "Empty" when none), with the same Back button. A "Contacts" section at the bottom of the Holdings list shows each contact's district and item kinds, or "No supplier contacts yet". The Guild screen is unchanged. The lists use the touch scroll component. In debug builds the Holdings list ends with a DEBUG block ("Add a test item", "Add a supplier contact"), marked for removal: no mission yet makes either.

### Still the plan for the next card (not built)
- **Item sources:** Smuggle Contraband (from a contact), Burglary, Heist, Purchase Contraband, the district missions Raid a Shipment, Rob a Merchant Prince and Steal a Rare Tome, and the monthly drop held at Smugglers' Shore. **Sinks:** Fence Items and Broker a Stolen-Goods Auction turn an item into gold (its value, MOCK).
- **Contacts in missions.** Make Contact with Supplier creates one (`SupplierContacts.MakeContact`); Smuggle Contraband is locked "Needs a supplier contact" until the guild has one and then gives an item of a kind one of its contacts deals in.
- **Rivals** hold the same data but the rival planner does not run item or contact missions in this work; they become available to rivals later.
- **Perks** that touch assets: Warehouse halves the Establish Storehouse cost; Potters' Rise halves the Establish Safehouse cost; The Brambles make a Safehouse there give +30 instead of +20 ([district-rewards.md](district-rewards.md)). The Safehouse text "+20" above is the base value.

Not decided (open-questions.md item 1r): whether the catalogue, values and capacity are right, whether items are sold (Fence Items, the auction) at base value, what rivals do with items and contacts (they get the same Core objects; the planner runs no item or contact mission yet), what an item is used for, whether items can be stolen from a rival's Storehouse (Root Out Enemy Holding destroys the holding and its items are lost, chosen; stealing them is open), whether a full Storehouse should let a mission start and lose the items, moving items between Storehouses, and whether a contact can be lost or used up.

## Requirements Satisfied

REQ-021, REQ-037, REQ-038, REQ-053, REQ-065, REQ-066 (see [requirements.md](../spec/requirements.md))

## Behaviour

- The player starts with ONE holding, called the **Headquarters** (owner 2026-12-29: "a single holding ... called your headquarters"), located in the player's random starting territory. Rival guilds start the same way (a headquarters in their territory). Built 2026-12-29, REQ-021.
- The Holdings screen lists the holdings: the Headquarters (not tappable) and every Storehouse and Safehouse the player has established (built 2026-12-30; chosen, owner may change): each row has a small icon per kind in the stone style (keep, crate, house; drawn in code), the name, a kind tag and the district name. Tapping a **Storehouse** opens its inventory view with a Back button, the capacity line (for example "12 of 40") and its items (see "Items, contacts and Storehouse inventory" below; before 2027-01-02 it showed "No inventory system yet"). Tapping a **Safehouse** shows a short info card: "Adds 20 to the failure score of missions in this district: a safer outcome when a mission fails." with a Back button. The earlier MOCK storehouses with slots and items stay removed.
- Selecting a district on the map lists the player's Storehouse and Safehouse there in the action pane ("Your holdings here"), and the map draws a small crate (Storehouse) and a small house (Safehouse) beside the Headquarters star above the district label (chosen). The name of an established holding is its kind ("Storehouse", "Safehouse"); the district tells them apart.
- DEBUG (debug builds only, remove later): "Give Storehouse here" and "Give Safehouse here" in the map's DEBUG panel add a holding without the mission, so the Safehouse bonus can be tried on a phone.
- The headquarters is no longer a named district: the district formerly called "Thieves' Warren" is now the ordinary district "The Warrens" ([new-game.md](new-game.md)).
- Everything else: TBD.

## Data

Holdings with a district: see [data-model.md](../design/data-model.md) "Mission resolution data" (a `Holding` has a kind and a `DistrictId`; kinds Headquarters, Storehouse, Safehouse). Everything else TBD.

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Whether rival guilds have holdings other than a headquarters (chosen: not at the start; they do not build any in this card)
- Whether holdings are visible to enemies (chosen 2026-12-30: with intel 1 or more in the district) **Superseded 2026-12-30 (docs only): holdings are visible only at intel 5, see [intel-levels.md](intel-levels.md).**
- Other building types
- Storehouse capacity, and what a Storehouse holds (the 50 gold cost is owner-stated, 2026-12-30; chosen and built 2027-01-02: items, 40 units, MOCK)
- Whether more than one Storehouse or Safehouse per district may exist (chosen: one of each); whether a Safehouse has effects besides the failure bonus (chosen: none)
- Whether Establish may be run in a district a rival controls (chosen: allowed); when the 50 gold is charged (chosen: at Start)
- Item catalogue (chosen, MOCK, built 2027-01-02) and item use (open)
- HQ upgrades, if any
- Whether other holdings (Storehouse, Safehouse) produce income or cost upkeep (none now); whether the Headquarters income changes if the Headquarters is relocated
