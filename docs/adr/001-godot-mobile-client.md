# ADR-001: Godot Mobile Client for Android and iOS

Status: Accepted

## Context

The owner stated that Adventurer's Guild is a mobile app built with Godot, targeting Android and iOS. No other technical decisions have been made.

## Decision

- The game client is built with Godot 4.
- Target platforms are Android and iOS.

The scripting language is C# (project rules; chosen, owner may change).

## Consequences

- Platform versions, iOS build path, backend, persistence and online/offline model are undecided; see `docs/notes/open-questions.md`.
- Mobile concerns (touch input, screen sizes, lifecycle, store release) are tracked in `docs/design/mobile.md`.
- The development host is Linux; iOS builds and signing cannot be run on it. How iOS builds are produced is an open question.

## Alternatives considered

None recorded. The owner did not state alternatives.
