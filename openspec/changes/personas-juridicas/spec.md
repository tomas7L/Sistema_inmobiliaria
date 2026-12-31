# Spec: personas-juridicas (companies as parties to a contract)

**Approved by Tomás on 2026-12-31.**

Single-file specification for the `personas-juridicas` change. No capability is **NEW**. One is **MODIFIED**: **`party-registry`**.

Vocabulary, glossed once: a **party** is anyone recorded in Personas; its **kind** is person (*persona*) or company (*persona
jurídica*); the **business name** is a company's *razón social*; the **shown name** is the text a screen, notice or receipt uses for a
party.

The proposal is `openspec/changes/personas-juridicas/proposal.md`, approved by Tomás on 2026-12-31. "gestion Decision N" means the
decisions of `openspec/changes/archive/2026-12-01-gestion-de-alquileres/spec.md`. Living rules are cited, not restated.

**What this spec does not do.** It states what must be true, observably. Class names, the database columns, XAML and the exact Spanish
wording are design's.

## What to read (Tomás)

| Read | Why |
|---|---|
| **Decisions** table, rows 7 to 13 | The calls this spec made beyond the proposal. The medium ones are where you can change my mind |
| **Findings** box right after the table | What the code does that the proposal had not seen |
| Requirements 1, 2 and 3 | What the form asks, what it refuses and what it warns about |

**Skip** the Tests section and "Parameters Left to Design". **Skim** the rest.

## Decisions

**CONFIRMED BY USER** = Tomás said so. **SPEC CALL** = this spec had to decide. Strength: **strong**, **medium**, **weak**.

| # | Decision | Source | Strength |
|---|---|---|---|
| E1 | **The form asks "Persona" or "Persona jurídica"** and shows only the fields of the one chosen. "Persona" is the default. | CONFIRMED BY USER, 2026-12-31 | Strong |
| E2 | **A company requires business name and CUIT**, and has no DNI. | Proposal §4, approved | Medium on requiring the CUIT |
| E3 | **A company can hold any role**: lessor, tenant or codeudor. | Proposal §4, approved | Medium |
| E4 | **The business name accepts letters, digits and symbols**, except as row 8 says. | Proposal §4, approved | Strong |
| E5 | **Phone and email work as for a person**: at least one. | Proposal §4, approved | Strong |
| E6 | **The CUIT must match the kind.** The kind can be corrected (row 12). | Proposal §4; the second part changed on 2026-12-31 after Tomás pointed out the dead end | Strong |
| 7 | **Only the opposite kind's known prefixes are refused.** A person's CUIL or CUIT may not start with 30, 33 or 34; a company's may not start with 20, 23, 24 or 27. Any other prefix passes for both. This amends gestion Decision 45, which checked no prefix. | SPEC CALL. That decision cites Resolution 286/2021, which lets new prefixes be added; a closed list would one day refuse a real person | Strong |
| 8 | **The business name has 1 to 120 characters, at least one letter, and no semicolon or line break.** | SPEC CALL. 120 is what two names of 60 allow today. The semicolon: Finding F2 | Strong on the semicolon; medium on 120 |
| 9 | **A company is shown by its business name exactly as typed, everywhere**, and sorts among the persons by it. Persons keep both formats they have today, "Surname, Name" and "Name Surname". | SPEC CALL, from proposal §3 | Strong |
| 10 | **A person whose name ends in "SA", "SRL" or "SAS", with or without dots, warns** that it looks like a company, and is saved if the operator confirms. | SPEC CALL. Tomás expected the name to stop this mistake. It catches what E6 cannot, a company typed as a person without CUIT. It warns and does not refuse because "Sa" can be a real surname | Medium |
| 11 | **Changing the choice while loading keeps the CUIT, phone, email and domicile typed**, and saves only the chosen kind's fields. | SPEC CALL. The operator who notices the mistake halfway should not type everything again | Medium |
| 12 | **The kind can be changed when correcting**, with a confirmation, and only if the party then meets every rule of the new kind. It stays the same party, so its contracts keep it. | Tomás asked on 2026-12-31 how to get out of a wrong kind. A party cannot be deleted (Finding F3), so forbidding the change would leave no way out | **Strong** |
| 13 | **Personas stays one list, with no filter by kind.** The role filter stays. | SPEC CALL. Few companies are expected; one is found by name or CUIT | Medium |

### Findings (what the code does today)

| # | Finding | Consequence |
|---|---|---|
| F1 | **The name rule lets a company through as a person.** It accepts letters, spaces and dots (`PartyDraft.cs`, `NameCharacters`), so "NORTE" / "S.A." passes. | E6 and Decision 10 |
| F2 | **A receipt stores its lessors as one text joined with "; "** and splits it when read back (`ReciboRows.cs:18`, `:54`, `:93`). A business name with a semicolon would come back as two lessors. | Decision 8 refuses it |
| F3 | **A party cannot be deleted**: the registry only searches, creates and corrects (`IPartyRegistry.cs`). A company loaded as a person would stay listed for good. | Decision 12 lets the kind be corrected in place. Deleting is out of scope |
| F4 | **The shown name is built in ten files**, one of them XAML, twice (`ContractFormView.xaml:254`, `:404`), not the four the proposal named. | Requirement 4; design lists every one |
| F5 | **A person already stored with a CUIT starting with 30, 33 or 34 could not be corrected as a person.** Only test data exists today. | It stays listed (Requirement 2) and is fixed by changing its kind (Decision 12); no data is migrated |

## Table of Contents

- Capabilities covered
- Capability: party-registry (MODIFIED)
  - Requirement 1: A Party Is a Person or a Company
  - Requirement 2: The CUIT Matches the Kind
  - Requirement 3: A Person Who Looks Like a Company Warns
  - Requirement 4: A Company Is Shown by Its Business Name Everywhere
  - Requirement 5: A Company Is Found and Used Like Any Party
  - Requirement 6: A Company, and Any Party's Kind, Is Corrected
  - Requirement 7: Persons Stay as They Are
- Out of Scope
- Parameters Left to Design
- Preconditions
- Tests

## Capabilities covered

| Capability | Status | What changes |
|---|---|---|
| `party-registry` | MODIFIED | "One identity record per natural person" becomes one per person or company. Creating, correcting and searching gain the second kind |
| `receipt`, `cash-desk`, `tenant-notices`, `lease-contract` | **Not modified** | They show a party's name and do not need to know its kind. Requirement 4 binds what they show |

---

## Capability: party-registry (MODIFIED)

### Requirement 1: A Party Is a Person or a Company

Every party MUST be either a person or a company. The form MUST ask which one when creating, with "Persona" chosen by default, and
MUST show only that kind's fields.

A company MUST have a business name (Decision 8) and a valid CUIT, checked by the same check-digit rule as a person's, and MUST have at
least one of phone and email. It MUST NOT have a first name, a last name or a DNI. Domicile is optional. A person's fields and rules do
not change, except as Requirements 2 and 3 say.

The existing rule stands for both kinds: every error is shown at once, each beside its field, and nothing is written while any remains.
The storage itself MUST refuse a party that mixes the two kinds' fields or lacks its own.

#### Scenario: A company is created

- GIVEN "Persona jurídica" is chosen
- WHEN it is saved with the business name "3 Hermanos S.R.L.", a valid CUIT starting with 30 and a phone
- THEN it MUST be written with the name exactly as typed
- AND the form MUST NOT have asked for a DNI

#### Scenario: A company without a CUIT is refused

- GIVEN a company with a business name and a phone, and no CUIT
- WHEN it is saved
- THEN it MUST be refused beside the CUIT, and nothing MUST be written

#### Scenario: A semicolon in the business name is refused

- GIVEN the business name "Ríos; Hijos S.A."
- WHEN it is saved
- THEN it MUST be refused beside the business name

#### Scenario: The choice is changed halfway

- GIVEN a person being loaded with a CUIT and a phone already typed
- WHEN the operator changes the choice to "Persona jurídica"
- THEN the CUIT and the phone MUST still be there
- AND saving MUST NOT keep any first name, last name or DNI typed before

### Requirement 2: The CUIT Matches the Kind

A person's CUIL or CUIT starting with 30, 33 or 34 MUST be refused, and so MUST a company's CUIT starting with 20, 23, 24 or 27. The
message MUST say that the number belongs to the other kind. Any other prefix MUST be accepted for both, if its check digit is right.

A CUIT MUST be unique across both kinds: one held by a person cannot be given to a company, and the refusal MUST name who holds it.

A person stored before this rule who breaks it MUST still be listed and found, and is asked to fix it only when corrected.

#### Scenario: A company's CUIT on a person

- GIVEN "Persona" is chosen and a valid CUIT starting with 30 is typed
- WHEN it is saved
- THEN it MUST be refused beside the CUIT, saying it belongs to a persona jurídica
- AND nothing MUST be written

#### Scenario: A person's CUIT on a company

- GIVEN "Persona jurídica" is chosen and a valid CUIT starting with 20 is typed
- WHEN it is saved
- THEN it MUST be refused beside the CUIT, saying it belongs to a persona

#### Scenario: A prefix of neither list

- GIVEN a CUIL with a right check digit and a prefix in neither list
- WHEN a person is saved with it
- THEN the prefix MUST NOT be a reason to refuse it

### Requirement 3: A Person Who Looks Like a Company Warns

When a person's last name, or first name, is or ends in the word "SA", "SRL" or "SAS", ignoring case, accents and dots, the form MUST
warn that it looks like a persona jurídica and write nothing yet. The warning MUST offer two ways out: a button that saves it anyway,
which is how the operator says it is a real person ("Guardarla igual", the button today's warnings already have), and going back to the
form to change the choice or the name. It MUST appear together with any other warning, as one confirmation.

Once saved, the person MUST NOT be warned about again when correcting other data; only changing the name can bring the warning back.

#### Scenario: A company typed as a person, without a CUIT

- GIVEN "Persona" is chosen, first name "NORTE", last name "S.A.", a phone and no CUIT
- WHEN it is saved
- THEN the form MUST warn that it looks like a persona jurídica, and nothing MUST be written

#### Scenario: A real surname

- GIVEN a person named "María" "Sá", with a DNI and its CUIL
- WHEN it is saved and the operator presses "Guardarla igual"
- THEN the person MUST be written as typed
- AND correcting her phone later MUST NOT show this warning

#### Scenario: A name that only contains the letters

- GIVEN a person whose last name is "Sasso"
- WHEN it is saved
- THEN this warning MUST NOT appear

### Requirement 4: A Company Is Shown by Its Business Name Everywhere

Wherever a party's name appears, a company MUST be shown by its business name exactly as typed, with no comma added and no empty part.
This covers the Personas list, the contract form and its searches, contracts, properties, the cash desk, Mora, adjustments, indices, the
go-live screen, warnings, notices and receipts.

A receipt with a company among its lessors MUST show the same names when it is reprinted.

#### Scenario: A receipt of a company's property

- GIVEN a contract whose lessors are "NORTE S.A." and "Ríos, Ana"
- WHEN a collection is confirmed and its receipt is reprinted
- THEN both MUST show exactly those two lessors

#### Scenario: A company as tenant

- GIVEN a contract whose tenant is "3 Hermanos S.R.L."
- WHEN the cash desk, Mora, the notice and the properties list name that tenant
- THEN each MUST read "3 Hermanos S.R.L."

### Requirement 5: A Company Is Found and Used Like Any Party

A search MUST find a company by any part of its business name, ignoring case and accents, and by its CUIT, ignoring dots and dashes. The
list MUST place it alphabetically by its business name. A company MUST be accepted as lessor, tenant or codeudor of a contract, and the
role filter MUST count it.

#### Scenario: Found by name and by CUIT

- GIVEN the company "Construcción Ñandú S.A."
- WHEN an operator searches "nandu", or its CUIT with dashes
- THEN the company MUST be found both times

### Requirement 6: A Company, and Any Party's Kind, Is Corrected

Business name, CUIT and contact data MUST be correctable by both roles. Changing the business name or the CUIT MUST show old and new
values and ask for confirmation, as for a person. An issued receipt MUST keep the name it printed.

The kind of any party MUST be correctable, both ways, by both roles. The form MUST then show the new kind's fields, keeping what
Decision 11 keeps, and MUST apply every rule of the new kind. The confirmation MUST show the old and new kind and name. The party MUST
remain the same one: its contracts, roles and accounts MUST NOT change, and no second party is created.

#### Scenario: A corrected business name leaves an issued receipt alone

- GIVEN a company with an issued receipt reading "Norte SA"
- WHEN its name is corrected to "NORTE S.A."
- THEN its contracts MUST show the new name
- AND the issued receipt MUST still read "Norte SA"

#### Scenario: A company loaded as a person is fixed

- GIVEN "NORTE" "S.A.", loaded by mistake as a person without a CUIT and lessor of a contract
- WHEN its kind is corrected to persona jurídica, with the business name "NORTE S.A." and a valid CUIT starting with 30, and confirmed
- THEN the contract MUST show "NORTE S.A." as its lessor
- AND Personas MUST list it once

#### Scenario: The kind cannot be changed against the CUIT

- GIVEN a person whose CUIL starts with 20
- WHEN its kind is changed to persona jurídica keeping that number
- THEN it MUST be refused beside the CUIT, and nothing MUST be written

### Requirement 7: Persons Stay as They Are

Every party stored before this change MUST become a person, with its data unchanged. Every name shown for a person MUST read exactly as
before, in every place Requirement 4 lists.

#### Scenario: An existing person after the update

- GIVEN "Pérez, Juan", loaded before this change and tenant of a contract
- WHEN the database is updated
- THEN he MUST be a person
- AND every screen, notice and receipt MUST name him as before

---

## Out of Scope

- The company's representative or contact person.
- Deleting a party, or merging two.
- Deciding VAT from the kind: `iva-en-el-recibo`.
- Checking a CUIT against ARCA.
- Lessors' bank accounts.

## Parameters Left to Design

- How the kind and the business name are stored, and the constraint that keeps the kinds apart.
- The one place that builds each format of the name, and the full list of places that use it.
- How the choice looks on the form, and every Spanish text.
- Where the screen's title and texts say "persona" and a company needs its own.
- Whether it ships in one PR or two. The model change and its migration go together.

## Preconditions

| Phase | Docker | Supabase |
|---|---|---|
| This spec, design, tasks | No | No |
| Implementation and verify | **Yes**, for `Inmobiliaria.Infrastructure.Tests` | No |
| Live check | No | **PRUEBA restored**; Tomás runs the migration |

**Risk: item 1 (persisted format change)** for the PR with the migration.

## Tests

Each names the requirement it proves and the project it lives in. Infrastructure tests run against `postgres:17.6` through
Testcontainers; a skipped one is an unrun test.

1. A company with business name, CUIT and phone has no problems; without a name, without a CUIT, or without phone and email, each problem
   names its field, and all are returned together. R1 *(Domain.Tests)*
2. A business name of 120 characters passes and of 121 does not; digits, dots, "&" and parentheses pass; a semicolon, a line break and a
   name with no letter are refused. R1 *(Domain.Tests)*
3. The database refuses a company with a DNI, a first or a last name, one without a business name or a CUIT, and a person with a business
   name or without a first or last name. R1 *(Infrastructure.Tests)*
4. Changing the choice keeps CUIT, phone, email and domicile, and the draft sent holds only the chosen kind's fields. R1
   *(Presentation.Tests)*
5. For a person, 30, 33 and 34 are refused and 20, 23, 24 and 27 pass; for a company, the reverse; a prefix in neither list passes for
   both. Every number used has a right check digit. R2 *(Domain.Tests)*
6. A CUIT held by a person is refused for a company, naming the holder, and the reverse. R2 *(Infrastructure.Tests)*
7. A stored person with a CUIT starting with 30 is listed and found. R2 *(Infrastructure.Tests)*
8. "S.A.", "SA", "s.r.l." and "SAS" as last name warn, and so does "Norte SA" in either field; "Sasso" and "Rosa" do not. Confirming
   writes the person as typed; correcting only the phone afterwards does not warn. R3 *(Domain.Tests, Presentation.Tests)*
9. A receipt with a company and a person as lessors reads back exactly those two names. R4 *(Infrastructure.Tests)*
10. For a contract with a company as tenant and lessor, every query that names a party returns the business name as typed. R4
    *(Infrastructure.Tests)*
11. A company is found by part of its name without accents and by its CUIT with dashes, and is listed in its alphabetical place. R5
    *(Infrastructure.Tests)*
12. A contract is created with a company in each of the three roles, and the role filter returns it. R5 *(Infrastructure.Tests)*
13. Correcting a business name asks for confirmation with old and new values, and leaves an issued receipt's name
    alone. Changing the kind, each way, keeps the same party on its contract, clears the old kind's fields, and is refused when the CUIT
    does not match. R6 *(Infrastructure.Tests, Presentation.Tests)*
14. The migration, run over a database holding persons, leaves each one a person with every value unchanged. R7 *(Infrastructure.Tests)*
15. The existing tests on names, search, receipts and notices pass with their expected texts unchanged. R7 *(all, existing)*
