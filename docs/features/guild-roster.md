# Guild Roster

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

- The guild has a roster of characters of the typical fantasy thieves guild variety: Pickpockets, Burglars, Strong-arms etc.
- Screens (owner, 2026-12-26, see [main-ui.md](main-ui.md)): "a screen that just lists out all your characters; a screen listing available hires (this changes every month - base is 3 randomized candidates with possibly more from areas under your control)".

## Requirements Satisfied

TBD (no requirements defined yet)

## Behaviour

- Every character in the roster and every hire candidate has a random name and portrait given at creation (owner, 2026-12-28, see [characters.md](characters.md)). The starting MOCK roster and the monthly hire candidates both use the Core `CharacterGenerator`. Candidate portraits (and names) avoid those of the current roster and of each other while unused ones remain (chosen, owner may change). Hiring keeps the candidate's name and portrait.
- Everything else: TBD.

## Data

TBD (see [data-model.md](../design/data-model.md))

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Number of characters (cap, starting roster)
- How characters are recruited (recruitment opportunities come from slum sections; mechanism TBD)
- Character removal, death or departure
