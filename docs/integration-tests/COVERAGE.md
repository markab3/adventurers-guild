# Integration Test Coverage

One row per feature that has been integration tested. Each row links to that feature's record file in this directory (`<feature>.md`, named after the file in `docs/features/`). See `docs/testing.md` for the layout and rules.

## Tested features

| Feature | Record | Last tested | Result | Not executed (blocked by environment) |
|---|---|---|---|---|
| main-ui | [main-ui.md](main-ui.md) | 2026-12-25 (pass #1, PR into `hermes`) | Passed: map left / panel right, no overlap, on screen at design size and two other sizes; no findings | Real phone layout, touch, rendering and performance: no device, emulator or Xvfb. iOS: impossible on this host |

## All features and status

Derived from `docs/features/README.md`, `docs/spec/overview.md` and the project scene. `docs/spec/requirements.md` defines no REQ entries yet, and the feature files other than main-ui hold owner statements without rules, so most features have **nothing testable defined** at this point. A feature becomes testable when the owner defines rules (REQ entries or Behaviour sections).

| Feature | Status | Note |
|---|---|---|
| main-ui | Covered 2026-12-25, no findings open | Only the left map / right panel statement is specified |
| guild-roster | Not covered | Spec TBD: no rules to test; no roster code yet |
| characters | Not covered | Spec TBD (stats, skills, portraits) |
| city-map | Not covered | Spec TBD (control threshold, shading); the scene has placeholder polygons only |
| section-types-and-yields | Not covered | Spec TBD (month-end yields per type) |
| missions | Not covered | Spec TBD (only an example: Pickpocketing level 1+ can be assigned to the market); no mission code yet |
| guild-assets | Not covered | Spec TBD (HQ, storehouses) |
| monthly-cycle | Not covered | Spec TBD (income, pay) |

Open findings: none.
