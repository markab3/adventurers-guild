# Requirements

Each requirement is numbered `REQ-xxx` and is followed by a testability criterion. Requirements that are design properties verifiable only by inspection are marked *Non-testable as stated*.

Requirements below come only from owner statements (2026-12-25). Values the owner did not give are TBD. Do not add requirements without owner input. Platform and engine choice: [ADR-001](../adr/001-godot-mobile-client.md).

## Format

```
REQ-001: <What the system must do.>
  *Testable when:* <observable pass/fail condition.>
```

## Functional Requirements

REQ-001: A character with Pickpocketing skill level 1 or more can be assigned to the Pickpocket mission in the market, and that mission requires no minimum control level (owner: "with no infiltration or control"). Whether "infiltration" means intel is TBD, so no intel minimum is asserted either way. See [missions.md](../features/missions.md).
  *Testable when:* with control at its lowest value in the market, a character with Pickpocketing level 1 can be assigned to Pickpocket there.

REQ-002: A Shakedown mission requires a high level of control in the district. The numeric value of "high" is TBD.
  *Testable when:* a Shakedown cannot be started below the control value defined as "high" and can be started at or above it (value TBD).

REQ-003: Higher control and higher intel in a district give a better chance of mission success; higher intel also gives a better chance to detect competitors' missions. Formulas and numbers are TBD.
  *Testable when:* with all else equal, success chance at higher control (or intel) is not lower than at lower control (or intel). Exact values TBD.

REQ-004: The player wins by destroying all other guilds or by having control over all districts. The player loses when they have no characters or no holdings (buildings); either alone loses. Control over the city government is deferred and is not a win condition. See [victory-and-rivals.md](../features/victory-and-rivals.md).
  *Testable when:* a win state is reached when the last other guild is destroyed or when all districts are controlled by the player's guild; a lose state is reached when the player has zero characters or zero holdings.

REQ-005: The guild has an infamy level that makes missions harder and directs authorities to the guild more often. Scale and effects are TBD. See [infamy.md](../features/infamy.md).
  *Testable when:* TBD (needs the owner's infamy scale and effect sizes).

REQ-006: Other guilds exist and are played by the computer. Their number and behaviour are TBD.
  *Testable when:* a new game contains at least one computer-controlled other guild (number TBD).

REQ-007: Characters who cannot be paid at the end of the month might leave. The chance, which characters and any warning are TBD. See [monthly-cycle.md](../features/monthly-cycle.md).
  *Testable when:* TBD (needs the owner's chance).

## Non-Functional Requirements

TBD

## Platform Requirements

TBD
