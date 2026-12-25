# Features

One file per game system. Each file defines how that system behaves and is the authority below `docs/spec/requirements.md` and above `docs/design/`.

No game systems are defined yet. Do not create feature files for systems the owner has not specified.

## Conventions

- File name: lowercase, hyphenated, one system per file (e.g. `<system-name>.md`).
- Start from [`_template.md`](_template.md).
- Each file carries a `**Status:**` line (Draft, Agreed, Implemented).
- Each file lists the `REQ-xxx` entries it satisfies.
- Update the feature file before changing the code it describes.
