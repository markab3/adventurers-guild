# Underhanded Empire

Mobile management sim for a small Thieves Guild in a medieval fantasy city. Godot 4 (C#) app for Android and iOS. The game's display title became "Underhanded Empire" on 2026-12-28 (owner statement, see `docs/features/main-ui.md`); the repository, solution, namespaces, Android package id and folders keep the name Adventurer's Guild until the owner decides otherwise (`docs/notes/open-questions.md` item 1d). The owner premise is recorded verbatim in `docs/spec/overview.md`; game design beyond it is not yet decided.

## Tech Stack

| Layer | Technology |
|---|---|
| Client | Godot 4 (C#), mobile app for Android and iOS (ADR-001) |
| Backend | TBD (see docs/notes/open-questions.md) |
| Persistence | TBD (see docs/notes/open-questions.md) |
| Real-time / networking | TBD (see docs/notes/open-questions.md) |

## Key Decisions

- **Godot mobile client for Android and iOS.** (ADR-001) This is the only recorded architectural decision. Everything else is undecided; do not invent a backend, persistence model or game rule. Unknowns live in `docs/notes/open-questions.md`.
- **Spec-first.** Docs lead the code. Content not stated by the owner is marked TBD, and anything chosen by a worker is marked "chosen, owner may change".
- **iOS builds cannot be produced or verified on the Linux dev host.**

## ADR Rules

ADR files in `docs/adr/` are **append-only**. Never delete or edit existing body content.

- **To amend:** append a `## Amendment — YYYY-MM-DD` section at the bottom of the existing file.
- **To supersede:** create a new ADR with the next number; update the old file's `Status:` line to `Superseded by ADR-XXX`. The `Status:` line is the only in-place edit permitted.
- **New decisions:** create a new file (`002-`, `003-`, etc.) and add it to the index in `docs/adr/README.md`.

## Authority Hierarchy

When sources conflict, this is the order of authority:

1. `docs/spec/requirements.md` — the contract; defines what the system must do
2. `docs/features/<name>.md` — defines how each feature behaves
3. `docs/design/` — defines how it is built
4. `docs/notes/` — background context only; never authoritative

## Workflow

At the start of any session, check `docs/spec/status.md` (active work) and `docs/spec/status-completed.md` (archive) to confirm the current milestone and what work is in scope.

Before implementing any feature, read the relevant `docs/features/` file and the REQ entries it satisfies in `docs/spec/requirements.md`.

Before changing any existing feature, update the `docs/features/` file first. The spec is always ahead of or equal to the code.

When completing a Foundation item or Milestone task, mark it done in `docs/spec/status.md`, then move completed items to `docs/spec/status-completed.md`.

When making a significant architectural decision, create a new ADR in `docs/adr/`. See ADR Rules above.

## Documentation Map

```
docs/
├── adr/
│   ├── README.md                       # Index and append-only rules
│   └── 001-godot-mobile-client.md
├── spec/
│   ├── overview.md                     # Owner premise, platforms
│   ├── requirements.md                 # REQ-xxx with testability criteria
│   ├── status.md                       # Active work
│   └── status-completed.md             # Archive
├── design/
│   ├── architecture.md
│   ├── data-model.md
│   ├── frontend.md                     # Godot client architecture
│   └── mobile.md                       # Touch input, screen sizes, lifecycle, store release
├── features/                           # One file per game system (skeletons)
│   ├── README.md
│   ├── _template.md
│   ├── guild-roster.md
│   ├── characters.md
│   ├── character-progression.md        # Levels, skill levels, level-up screen
│   ├── city-map.md
│   ├── intel-levels.md                 # Intel levels 1 to 5, notices of rival operations, character location (docs only)
│   ├── districts.md                    # The 35 districts: owner descriptions, flavor text
│   ├── section-types-and-yields.md
│   ├── district-rewards.md             # Accepted district rewards: perks, district missions, Bribe Officials, items and contacts, stealthy missions (cards 1 to 5 of 7 built 2027-01-02; items and contacts built as a system, no mission uses them yet)
│   ├── missions.md                     # Requirements, assignment, timer, outcomes
│   ├── mission-resolution.md           # Success chance, failure outcomes and bands, Establish missions
│   ├── game-clock.md                   # Game days, date, clock speed
│   ├── guild-assets.md
│   ├── monthly-cycle.md
│   ├── guild-finances.md               # Gold, hiring cost, month-end wages, dropping
│   ├── infamy.md
│   ├── constabulary.md                 # Owner statement: works like a rival guild, no territory (docs only)
│   ├── new-game.md                     # Random start, headquarters, intel visibility
│   ├── rival-ai.md                     # Rival goals, Income strategy, rival gold and income; Domination default, wages, infamy, knowledge (docs only)
│   ├── victory-and-rivals.md
│   └── main-ui.md
├── city-files.md                       # City file format, export, validate, preview, import, create/edit steps
├── city-file.schema.json               # JSON Schema of a city file
├── mockups/                            # Owner-approved UI mockups (placeholder values)
│   ├── README.md                       # Purpose, how to open, routes
│   ├── index.html                      # Mockup pages (hash routes)
│   ├── template.html
│   ├── gen.py                          # Generates map.svg.html
│   ├── map.svg.html
│   ├── city-map-sketch.jpg             # Owner's hand-drawn map sketch (map content only)
│   └── *.png                           # Screenshots per route and two contact sheets
├── notes/
│   ├── open-questions.md               # Undecided items; not authoritative
│   ├── district-proposals.md           # Concierge PROPOSAL of districts, rewards, missions; not owner decided
│   ├── map-districts-provisional.md    # Old district list from the owner's sketch; SUPERSEDED by features/districts.md
│   ├── tooling-gaps.md                 # Dev host audit for Godot mobile builds
│   └── terms-and-store-rules.md        # Sourced quotes: AI image terms, Play and App Store rules; not legal advice
└── CHANGELOG.md
```

## Where to Look

| Task | Start here |
|---|---|
| Current milestone and work in scope | `docs/spec/status.md` (archive: `status-completed.md`) |
| Understanding a game system | `docs/features/<system>.md` |
| Understanding the tech shape | `docs/design/architecture.md` |
| Understanding why a decision was made | `docs/adr/` |
| What is and isn't required | `docs/spec/requirements.md` |
| What the owner has not decided | `docs/notes/open-questions.md` |
| Suggested districts, rewards and missions (a proposal, not decided) | `docs/notes/district-proposals.md` |
| District rewards, perks, payout multipliers, Bribe Officials, items and contacts (owner accepted 2027-01-02; cards 1 to 5 of 7 built; items and contacts exist as a system, no mission uses them yet) | `docs/features/district-rewards.md` |
| What the AI image terms and store rules say (quotes with sources, not legal advice) | `docs/notes/terms-and-store-rules.md` |
| How missions and the game clock work | `docs/features/missions.md`, `docs/features/mission-resolution.md`, `docs/features/game-clock.md` |
| How rivals choose goals and play (Income built; Domination default, rival wages, infamy, knowledge, elimination and the win condition specified, docs only) | `docs/features/rival-ai.md`, `docs/features/victory-and-rivals.md` |
| How gold, hiring cost and month-end pay work | `docs/features/guild-finances.md`, `docs/features/monthly-cycle.md` |
| How a New Game starts and what the player may see of a district | `docs/features/new-game.md`, `docs/features/city-map.md` |
| The owner's map statements, layout, map sketch and the 35 districts with their descriptions | `docs/features/city-map.md`, `docs/features/districts.md`, `docs/mockups/city-map-sketch.jpg` (old list, superseded: `docs/notes/map-districts-provisional.md`) |
| Exporting, editing, validating, previewing and importing a city | `docs/city-files.md`, `docs/city-file.schema.json`, `game/data/maps/_template.json`, `tools/CityFile`, `docs/mockups/city_preview.py` |
| How intel levels 1 to 5, rival operation notices and character locations work (owner statements, docs only) | `docs/features/intel-levels.md`, `docs/features/city-map.md`, `docs/features/missions.md` |
| What the UI should look like | `docs/mockups/README.md`, `docs/features/main-ui.md` |
