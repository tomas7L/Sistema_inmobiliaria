# Archive Report: gestion-de-alquileres

**Change**: `gestion-de-alquileres` (persons, units, contracts, indices and adjustments managed from the application, and every
screen redrawn to the designer's canvas)
**Archived to**: `openspec/changes/archive/2026-12-01-gestion-de-alquileres/`
**Archive Date**: 2026-12-01
**Status**: CLOSED. Spec merged; implementation, the live checks and the guardrails are recorded in `tasks.md`.

**Merge method**: scripted, with no model transcription of the added requirements, as in `2026-11-30-mora` and
`2026-12-01-notificaciones`. Requirement headings lose their number (`### Requirement N:` becomes `### Requirement:`);
everything else is carried byte for byte. No line of the living specs was changed or removed: 1181 lines added, 0 deleted.

## Verification Before Archive

| Check | Result |
|---|---|
| Screens | `tasks.md` 12.3 and 12.3d: the theme and every screen built and checked live by Tomás on PRUEBA; the last, "Guardar cambios" off while nothing changed, merged in #187 |
| Validation | `tasks.md` 12.3e: every form shows all its errors at once |
| Full suite | `tasks.md` 12.6: at #187, with Docker, 2743 passed (Domain 867, Presentation 911, Infrastructure 965), 0 failed, 0 skipped; build 0 warnings; `has-pending-model-changes` clean |

## Main Specs Updated

| Spec | Added requirements (change's numbers) | Notes added to living requirements |
|------|------|------|
| `party-registry` | 1, 2, 3, 26 | "Natural Key Uniqueness": its note on an absent DNI or CUIL is settled by Requirement 2 |
| `unit-registry` | 4, 5, 28 | none: Requirement 4 implements "Availability Is Derived, Never Stored" without changing it |
| `lease-contract` | 6, 7, 8, 9, 10, 23, 24, 29 | none |
| `economic-index` | 11, 12, 25, 30 | none |
| `rent-adjustment` | 13 to 18 | "A Late Adjustment Is Not Charged Retroactively": amended by Requirement 16 |
| `contract-account` | 19 | "A Period Accrues at the Canon in Force, and Never Re-Prices" and "The Balance Names What It Covers": amended by Requirement 19 |
| `receipt` | 20 | "The Propietario Recibo Carries the Honorarios de Administración": the parenthesis in its scenario "A later change of rate leaves an issued recibo alone" no longer holds, since Requirement 9 adds a rate change |
| `access-control` | 21 | "The Cutover Date Is Admin-Only, Enforced by the Database": its named limit is closed by Requirement 21 |
| `desktop-shell` | 22, 27 | none |

Each added block sits before `## Tests` (or at the end, followed by a new `## Tests`, for `party-registry` and `unit-registry`,
which had none), under a comment naming this change. Each note is one quoted line at the top of the living requirement it
amends, naming the requirement that amends it; the amended text itself is left as it was.

The delta's opening, `What to read`, `Decisions`, `Findings`, `Table of Contents`, `Capabilities covered`, `Out of Scope`,
`Parameters Left to Design`, `Questions` and `Preconditions` sections, and the test group subheadings, were not carried. They
stay in the archived `spec.md`.

## Tests Placement

Each test goes with the capability of the first requirement its tag names, numbered after that spec's last test.

| Spec | Change tests (in order) | Living numbers |
|---|---|---|
| `party-registry` | 1 to 7, 93, 96 to 105 | 1 to 18 |
| `unit-registry` | 8, 9, 111, 112, 119 | 1 to 5 |
| `lease-contract` | 10 to 29, 72 to 81, 89, 90, 113 to 117 | 7 to 43 |
| `economic-index` | 30 to 34, 82 to 88, 94, 95, 118 | 6 to 20 |
| `rent-adjustment` | 35 to 60, 91 | 35 to 61 |
| `contract-account` | 61 to 64, 92 | 44 to 48 |
| `receipt` | 65 to 67 | 53 to 55 |
| `access-control` | 68, 69 | 47, 48 |
| `desktop-shell` | 70, 71, 106 to 110 | 17 to 23 |

## Not Placed Cleanly

- **In-text numbers and R# tags.** Requirement, Decision, Finding and Test numbers inside the added requirements, and the `R#`
  tags on the added tests, refer to the change's numbering; the comment above the requirements says where to find it.
- **Requirement 20 spans three capabilities.** It went to `receipt`, which owns the line kinds; what it says about the cash
  desk's preview and the total payment applies to `cash-desk` too, which received nothing.
- **Requirement 27 applies to every form.** It went to `desktop-shell`; Requirements 26, 28, 29 and 30, each one form's own
  rules, went to that form's capability.
- **Test 81** is tagged only "(Decision 39)". Requirement 10 states that decision, so it went to `lease-contract`.
- **Tests on several requirements** (for example "(R1, R5)") went with their first tag.
- **The amended living texts** still read as before, under their note. Rewriting them would be a model transcription; the
  note says which added requirement wins.

## Follow-ups Carried Over

- **Dark mode**, decided 2026-12-01 as its own change: the palette is read through `DynamicResource` and the canvas has all 40
  screens dark; how each user picks it is undecided (proposal Decision 11).
- **Postal code against its city**: not checked, no free official list (Decision 49).
