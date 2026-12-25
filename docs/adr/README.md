# Architecture Decision Records

One file per significant architectural decision. Each records the context at the time, the decision made, the alternatives rejected, and the consequences.

## Append-only rules

ADR files are a permanent record. They are **append-only**.

| Situation | What to do |
|---|---|
| Clarification or consequence discovered | Append an `## Amendment — YYYY-MM-DD` section at the bottom. Leave all original content intact. |
| Decision partially revised | Append an `## Amendment — YYYY-MM-DD` section explaining what changed and why. |
| Decision fully superseded | Create a new ADR (`002-`, `003-`, etc.). Update the old file's `Status:` line to `Superseded by ADR-XXX`. |
| New decision | Create a new file with the next sequential number and add it to the index below. |

The **only** permitted in-place edit to an existing ADR is updating the `Status:` line.

## Index

| ADR | Title | Status |
|---|---|---|
| [001](001-godot-mobile-client.md) | Godot Mobile Client for Android and iOS | Accepted |
