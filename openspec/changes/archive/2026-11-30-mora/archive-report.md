# Archive Report: mora

**Change**: `mora` (the overdue-accounts worklist and its screen)
**Archived to**: `openspec/changes/archive/2026-11-30-mora/`
**Archive Date**: 2026-11-30
**Status**: CLOSED. Spec merged; implementation and the live check are recorded in `tasks.md` (19 of 19 tasks complete).

**Merge method**: scripted, with no model transcription of the added requirements, as in
`2026-11-30-busqueda-de-cobros-por-inquilino`.

## Verification Before Archive

| Check | Result |
|---|---|
| Worklist slice (M1) | `tasks.md` 1.10: build 0 warnings; 2129 passed (Domain 723, Presentation 528, Infrastructure 878), 0 failed, 0 skipped. 1.11: independent verifier with no blockers, and the gentle-ai review |
| Screen slice (M2), PR #174 | `tasks.md` 2.4 and 2.5: checked live by Tomás on PRUEBA on 2026-11-20; build 0 warnings; Domain 867 and Presentation 828, 0 failed, 0 skipped |
| Code since | Not rerun for this archive: nothing under `src/` or `tests/` changes here. The latest full suite with Docker, on 2026-11-30 at PR #181, passed 2721 with 0 failed and 0 skipped (`archive/2026-11-30-busqueda-de-cobros-por-inquilino/tasks.md` 1.5) |

## Main Specs Updated

| Spec | Action | Requirements |
|------|--------|--------------|
| `openspec/specs/contract-account/spec.md` | 1 MODIFIED, 4 ADDED | "Accounts in Mora Are Queryable, and the List Is Reminder-Ready" gains one sentence pointing to the four added; its scenarios stand unchanged. The change's Requirements 1 to 4 added before `## Tests`, under a comment naming this change |
| `openspec/specs/desktop-shell/spec.md` | 3 ADDED | The change's Requirements 5 to 7 added before `## Tests`, under the same comment |

The delta's `Decisions`, `Findings`, `Table of Contents`, `Capabilities covered`, `What to read`, `Out of Scope`,
`Parameters Left to Design`, `Questions for Tomás` and `Preconditions` sections were not carried. They stay in the archived
`spec.md`.

## Tests Placement

| Change test | Living number |
|---|---|
| 1 to 6, 8 | `contract-account` 37 to 43 |
| 7 | not carried: it is the existing worklist tests passing unchanged, already living in `contract-account` |
| 9 to 14 | `desktop-shell` 9 to 14 |

## Not Placed Cleanly

- **In-text numbers and R# tags.** Requirement, Decision and Finding numbers inside the added requirements, and the `R#`
  tags on the added tests, refer to the change's numbering; the comment above the requirements says where to find it.
- **Test 13's "unless design drops Requirement 7"** is carried verbatim. Design kept Requirement 7 and it was built (a row
  opens the cash desk on its account, `tasks.md` 2.4), so the condition no longer applies.

## Follow-ups Carried Over

- None open. `notificaciones` consumes the worklist and is still active; its own tasks track what it needs.
