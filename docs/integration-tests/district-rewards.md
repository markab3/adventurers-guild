# Integration tests: district rewards, perks, items and contacts

Feature: [district-rewards.md](../features/district-rewards.md). Requirements: REQ-063 (Bribe Officials lowers infamy, needs control), REQ-064 (stealthy missions, infamy and intel), and the kept REQ-024 (Slums 2 recruits), REQ-025 (Docks 30 gold), REQ-053 (Headquarters 80 gold).

**Status: card 1 of 7 (payout by district) run by the implementer 2027-01-02; the rest NOT RUN (specified only).** DR-01 and DR-03 are built and checked in Core xUnit (`PayoutScaleTests`, `DefaultRewardTests`, `DistrictIncomeTests`: 1,224 tests pass) and, for the month-end card, in the headless scripts `monthly_cycle_flow.gd` (MC-01: 40 seeds, gold change = Headquarters 80 + Docks 30 when the start is the Docks - wages, the card lists no other income line; MC-11 the Hearth pays intel only), `district_rewards.gd` (DR-01..DR-06 of that script) and `district_rewards_flow.gd`, `travellers_hearth_flow.gd` (TH-06: a gate start pays nothing) and `rivals_flow.gd` RV-09 (two income lines, box two lines high, card within 348 x 320). DR-02 (recruits, intel) is unchanged and still passes. Not run on a device. DR-04 to DR-10 are not built: this file lists the checks for those build cards. Only the results named here are results.

**Card 2 of 7 (Perk engine A, 2027-01-02), run by the implementer.** Built and checked: DR-04 (held only, threshold and tie, perk stops when control is lost, also for a mission already running), DR-05 for the kinds built (chance adds, payout and XP scales multiply, chance clamped 0 to 100, failure score capped at 100), DR-06 for the perks built (the 16 entries of `district_perks.json` against the shipped map and the mission catalogue; Washer District has no perk) and DR-09 (rivals get the same perks; nothing about item or contact missions was built). All in Core xUnit `DistrictPerkTests` (61 tests) and, for the mission dialog's chance line, the headless `tests/integration/perk_ui.gd` PK-01..PK-05 (`Perk: Artisans District +10` at control 50 and 60, absent at 49). The recovery-time scale part of DR-05 and the cost, recruit and notice perks are not built (next card). DR-07, DR-08 and DR-10 are not built. **Not run on a device.**

## Planned checks (chosen; every number MOCK)

| Id | Check |
|---|---|
| DR-01 | Month end: a guild holding no district earns only the Headquarters 80; holding the Docks adds 30; no other district pays gold (the table and the default 20 are gone) |
| DR-02 | Slums held: 2 extra hire candidates at the next month; Hearth held: +1 intel in one random district below 5 |
| DR-03 | Payout: a mission with `rewardGold` 40 earned in Pearl pays 80, in the Slums 20, in the Market 40; odd results round down |
| DR-04 | Perk applies only while held: control at exactly the threshold and highest applies; one below, or a tie, does not; a perk stops the moment control is lost |
| DR-05 | Stacking: two +10 chance perks add; two 0.5 recovery scales give 0.25 of the days; the chance total never leaves 0 to 100 |
| DR-06 | Each of the 35 district rows of the table in district-rewards.md exists in the perk data against the shipped map (Washer District has the mission Launder the Evidence and no perk) |
| DR-07 | Bribe Officials: listed only in Citadel and Old Guard, and Launder the Evidence (20 gold) only in the Washer District, same checks; with control, success lowers infamy by 1 (3 to 2, 0 stays 0) and 40 gold is charged at start; without control it is locked "Need control of this district" and nothing is charged |
| DR-08 | Stealthy modifier: infamy 5, intel 3 on a stealthy mission is -10 + 12 = +2 chance; a non-stealthy mission is unchanged. BUILT 2027-01-02, checked by `StealthyMissionTests` (xUnit) and `stealthy_ui.gd` ST-01..ST-06 (headless); record [infamy.md](infamy.md) IN-08, IN-13 |
| DR-09 | Rivals get the same perks and multipliers; the planner does not start item or contact missions |
| DR-10 | Items and contacts: Smuggle is locked until a supplier contact exists; its success puts an item in a Storehouse; Fence Items turns an item into gold |

Not executable on this host: anything on a phone, iOS.
