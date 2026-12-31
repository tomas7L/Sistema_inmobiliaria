# Tasks: personas-juridicas (companies as parties to a contract)

Turns `design.md` §7 (two PRs) into ordered, checkable work. Where applying exposes a gap, it is listed under **Issues found**.

**What to read (Tomás):** Issues found and Deviations. Skip the rest.

| Field | Value |
|---|---|
| Estimated changed lines | PR 1 about 450, PR 2 about 300, tests included |
| Delivery | One PR per phase, both from `ramatomy` |

## Issues found

None yet.

## Deviations

- **The tests were written after the code, not RED first** (2026-12-31). Compensated: in a separate copy, eight rules were broken on
  purpose (three old name joins, the semicolon, the prefix check, the already-saved name, the listing's equality and the search order) and
  each made its tests fail.
- **1.4, the column's default is declared in the model** (`HasDefaultValue`), so design D2 is visible to the next migration.
- **The form hides the `LooksLikeCompany` warning in PR 1** (2026-12-31). The independent verifier found that the existing form already
  showed it, even when only the phone of a saved "María Sá" changed. It told the operator to choose a kind the form does not offer.
- **PR 1 is not to be installed at the agency without PR 2**: a person with a company's CUIT is already refused, and the way to load the
  company arrives with the form.
- **2.4 stays open for the live check only** (2026-12-31). The full suite passed (2,975, none skipped) and the screen was rendered to images
  with a fake registry, light and dark. Tomás does the check in PRUEBA later, after running the migration there.
- **The avatar's initials are left as they are**: a company with a comma in its name gets the letters a "Surname, Name" would. Only
  the avatar is affected; the name beside it is right.

## Phase 1: the base (PR 1). Needs Docker

- [x] 1.1 `PartyKind`, `PartyName`, `Party.Company`, `CorrectAsCompany` (design §2.1, §2.2)
- [x] 1.2 The draft's kind, its problems and warnings (design §2.3). Spec Tests 1, 2, 5, and the rules of 8
- [x] 1.3 `PartyListing` with its kind (design §2.4)
- [x] 1.4 Migration `AddPartyKind`, its constraint and its refusal to roll back (design §3.1). Spec Tests 3 and 14
- [x] 1.5 `PartyRegistry` for both kinds (design §3.2). Spec Tests 6, 7, 11, 12, and the storage half of 13
- [x] 1.6 Every place that builds a name (design §3.3). Spec Tests 9 and 10, shown failing with an old join put back
- [x] 1.7 Full suite, no pending model changes, and the independent verification its risk asks for. Spec Test 15

## Phase 2: the form (PR 2). Needs PRUEBA restored for the live check

- [x] 2.1 The view-model: kind, business name, one warning, correction of the kind (design §4). Spec Tests 4, 8 and 13
- [x] 2.2 `PartiesView.xaml`: the switch and the two field groups
- [x] 2.3 Texts and `docs/guia-de-uso.md`
- [ ] 2.4 Full suite and the live check in PRUEBA, after Tomás runs the migration there
