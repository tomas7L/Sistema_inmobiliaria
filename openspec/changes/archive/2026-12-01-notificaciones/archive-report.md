# Archive Report: notificaciones

**Change**: `notificaciones` (debt notices emailed to tenants from the application, and the Avisos screen)
**Archived to**: `openspec/changes/archive/2026-12-01-notificaciones/`
**Archive Date**: 2026-12-01
**Status**: CLOSED. Spec merged; implementation and the live checks are recorded in `tasks.md` (32 of 32 tasks complete).

**Merge method**: scripted, with no model transcription of the added requirements, as in `2026-11-30-mora`. Requirement
headings lose their number (`### Requirement N:` becomes `### Requirement:`); everything else is carried byte for byte.

## Verification Before Archive

| Check | Result |
|---|---|
| Phases 1 to 3 | `tasks.md` 1.9, 3.5 and 3.7: guardrails green at each handover; the first real send from a test Gmail account on 2026-11-13 |
| Screen (Phase 4) | `tasks.md` 4.2: layout built 2026-11-30; Quitar, Actualizar and Enviar seen live by Tomás on PRUEBA on 2026-12-01, the email received with the screen's figures |
| Full suite | `tasks.md` 4.3: on 2026-12-01 at #185, with Docker, 2739 passed (Domain 867, Presentation 907, Infrastructure 965), 0 failed, 0 skipped; build 0 warnings; `has-pending-model-changes` clean |

## Main Specs Updated

| Spec | Action | Requirements |
|------|--------|--------------|
| `openspec/specs/tenant-notices/spec.md` | NEW | The change's Requirements 1 to 6, under a comment naming this change. Its `## Purpose` is written for the living spec, from the change's "Capabilities covered" row and vocabulary |
| `openspec/specs/access-control/spec.md` | 1 ADDED | The change's Requirement 7 added before `## Tests`, under the same comment |
| `openspec/specs/desktop-shell/spec.md` | 1 ADDED | The change's Requirement 8 added before `## Tests`, under the same comment |

The delta's opening vocabulary, `What to read`, `Decisions`, `Findings`, `Table of Contents`, `Capabilities covered`,
`Out of Scope`, `Parameters Left to Design`, `Questions for Tomás` and `Preconditions` sections were not carried. They stay
in the archived `spec.md`.

## Tests Placement

| Change test | Living number |
|---|---|
| 1 to 13 | `tenant-notices` 1 to 13 |
| 17 | `tenant-notices` 14 |
| 14, 15 | `access-control` 45, 46 |
| 16, 18 | `desktop-shell` 15, 16 |

The `## Tests` introduction and the closing "Verification, beyond the tests" paragraph are carried into `tenant-notices`.

## Not Placed Cleanly

- **In-text numbers and R# tags.** Requirement, Decision and Finding numbers inside the added requirements, and the `R#`
  tags on the added tests, refer to the change's numbering; the comment above the requirements says where to find it.
- **The vocabulary** ("notice", "sending day", "notice month", "sent record", "loaded contract", "desk figure") is defined in
  the archived spec's opening, not in `tenant-notices`. The added requirements use those words as defined there.
- **"Tests 1 and 9 are presence assertions"** in the carried introduction keeps the change's numbering, which is also the
  living numbering for those two.

## Follow-ups Carried Over

- **The test Gmail app password** (credential `SistemaInmobiliaria/Gmail` on Tomás's PC): Tomás revokes it in his Google
  account when it is no longer needed (`docs/ESTADO.md`).
- **How the agency words its messages**, optionally asked of Nicolás (`lectura-reunion-nicolas.md`, B).
