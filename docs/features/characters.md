# Characters

**Status:** Draft

## Summary

Skeleton. Contains only owner-stated facts (2026-12-25); everything else is TBD.

## Owner Statements

- Each character gets a portrait, stats and skills.
- Stats are the typical fantasy/D&D stats.
- Skills are like Pickpocketing, Lock picking, etc.
- Characters must be paid at the end of each month (see [monthly-cycle.md](monthly-cycle.md)).
- Screen (owner, 2026-12-26, see [main-ui.md](main-ui.md)): "a screen that just lists out all your characters". A character detail view was not requested (open question in main-ui.md).

- Portraits and names (owner, 2026-12-28), verbatim: "I've attached several sets of portraits. They should each have 9 512px by 512px portraits. Slice them up into individual portraits and add them to the game. Each character will get a random portrait and name when created."
- Provenance of the portraits (owner, 2026-12-28), verbatim: "These were generated on chatgpt and Gemini". The owner also said (verbatim): "All female portraits and all sets of 9 where someone is holding a dagger came from Gemini (this is 4 sets). The rest (all male - 2 sets) were from chatgpt". The concierge mapped this to set numbers (Gemini = sets 1, 2, 3, 5; ChatGPT = sets 4, 6; see `game/assets/portraits/SOURCE.md`); the owner did not name set numbers. See [open-questions.md](../notes/open-questions.md) item 1e.

## Requirements Satisfied

TBD (no requirements defined yet)

## Behaviour

Implemented with MOCK data (2026-12-28); everything marked chosen may be changed by the owner.

- **Portraits.** The owner's six sheets of 3x3 portraits were sliced into 54 square PNGs, `game/assets/portraits/portrait_01.png` to `portrait_54.png` (mapping in `SOURCE.md` there). The owner expected 512 px portraits; the sheets were 1024 or 1254 px wide, so the portraits are 322 to 400 px. They are kept at native size, not upscaled, and the engine scales them when drawn (linear filtering with mipmaps).
- **Display (chosen).** Wherever a character is shown (Guild rows, hire cards, mission dialog rows) the portrait fills a square 56 px frame with a thin gold border. The frame is square because the art is square (the mockups used 6:7); nothing is cropped. The greyed-out look of ineligible rows in the mission dialog is unchanged.
- **Creation.** A new character gets a random name and a random portrait. The generator is plain logic in `src/AdventurersGuild.Core` (`CharacterGenerator`): given a seeded `Random` it returns a name and a portrait id; the same seed and inputs give the same result.
- **Names (MOCK).** A name is a first name plus a surname or epithet ("Pip" + "the Quiet"), drawn from two MOCK lists in `game/data/mock_character_names.json`. The owner has not supplied names; replace the file freely.
- **Portrait choice (chosen).** Random from the 54, with no repeats among the characters currently in the roster or the hire list while unused portraits remain. Once all 54 are in use, repeats are allowed. Names are also kept different where possible.
- **Where it is used.** The starting MOCK roster and the monthly hire candidates. Hiring keeps the candidate's name and portrait. The starting roster's names changed from the mockup names to random ones; roles, stats and skills are unchanged.
- **Identity is data (chosen).** A character carries `Name` and `PortraitId` (1 to 54), so a later save can store them. Nothing is saved yet.

## Data

Name and portrait id are character fields, see [data-model.md](../design/data-model.md). Other fields: TBD.

## Edge Cases

TBD

## Open Questions

Not decided by the owner; do not invent answers:

- Exact stat list and value ranges
- Full skill list and skill level range
- How skills and stats change over time
- Final art, licence and store disclosure for the AI-generated portraits (open-questions.md item 1e)
- Final name lists (the current ones are MOCK)
