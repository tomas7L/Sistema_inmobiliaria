# Archive Report: busqueda-de-cobros-por-inquilino

**Change**: `busqueda-de-cobros-por-inquilino` (any payment is found by the tenant's printed name, not only among the 50 newest)
**Archived to**: `openspec/changes/archive/2026-11-30-busqueda-de-cobros-por-inquilino/`
**Archive Date**: 2026-11-30
**Status**: CLOSED. Spec merged; implementation and the live check are recorded in `tasks.md` (all tasks complete).

**Merge method**: scripted, with no model transcription of the added requirements, as in `2026-11-14-limite-de-intentos-de-login`.

## Verification Before Archive

| Check | Result |
|---|---|
| Reader slice, PR #181 (`dcdfa38`) | `tasks.md` 1.5: full suite with Docker, Domain 867, Presentation 889, Infrastructure 965, 0 failed, 0 skipped; build 0 warnings; no pending model changes |
| Screen slice, PR #182 (`45e384c`) | `tasks.md` 2.5: Domain 867, Presentation 895, 0 failed, 0 skipped; build 0 warnings. Infrastructure not rerun: S2 changed nothing under `src/Inmobiliaria.Infrastructure` or its tests |
| Live check on the test Supabase (`chygrzoqmcqpncogeiuz`) | `tasks.md` 2.6: Enter on "pru" titled the list "Cobros de "pru"" with four payments, three flagged annulled; one letter asked for two; "zzz" said no payment; the Personas confirmation carried the new clause |

## Main Specs Updated

| Spec | Action | Requirements |
|------|--------|--------------|
| `openspec/specs/cash-desk/spec.md` | 1 MODIFIED, 4 ADDED | Requirement 13 ("An Issued Recibo Is Found by Number or From the Recent Collections") gains one sentence pointing to the name search; the change's Requirements 1 to 4 added before `## Tests`, under a comment naming this change |
| `openspec/changes/gestion-de-alquileres/spec.md` | 1 MODIFIED | Its Requirement 3 ("A Person Is Corrected") gains this change's Requirement 5 in one sentence. That change is still active; when it archives, the sentence goes to `party-registry` with the rest |

The delta's `Decisions`, `Findings`, `Contents`, `What to read`, `Out of Scope` and `Parameters Left to Design` sections were
not carried. They stay in the archived `spec.md`.

## Tests Placement

| Change test | Living number |
|---|---|
| 1 to 9 | `cash-desk` 27 to 35 |
| 10 | not carried to `cash-desk`: it is Personas's; it lives in `PartiesViewModelTests.ACorrection_SaysWhichDataItChanged` and `CorrectingAName_ShowsOldAndNew_AndWritesOnlyAfterConfirming` |

## Not Placed Cleanly

- **In-text numbers.** Decision and Requirement numbers inside the added requirements refer to the change's numbering; the
  comment above them in `cash-desk` says where to find it.

## Follow-ups Carried Over

- **Spec correction during the change** (`tasks.md` 0.3): the first spec assumed a recibo could print two tenants; a contract
  has exactly one (`gestion-de-alquileres` Decision 34). Corrected before any code.
- **Volume** (design §9): the search reads every locatario recibo's printed name. Revisit with Postgres `unaccent` and an index
  only if payments reach the hundred thousands.
