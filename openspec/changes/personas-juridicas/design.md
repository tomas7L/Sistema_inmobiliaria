# Design: personas-juridicas (companies as parties to a contract)

Technical design for the `personas-juridicas` change, from `spec.md` in this folder (Requirements 1 to 7, Decisions E1 to E6 and 7 to
13, Tests 1 to 15, approved by Tomás on 2026-12-31). Nothing here edits the spec. New things are marked **(new)**. Paths use `Domain` =
`src/Inmobiliaria.Domain/`, `Infra` = `src/Inmobiliaria.Infrastructure/Persistence/`, `Pres` = `src/Inmobiliaria.Presentation/`, `Desk`
= `src/Inmobiliaria.Desktop/`.

**How complete the audit was.** Read in full: `Party.cs`, `PartyDraft.cs`, `PartyIdentifiers.cs`, `IPartyRegistry.cs`,
`PartyRegistry.cs`, `PartyConfiguration.cs`, `PartiesViewModel.cs`. Every other use of a first or last name was found by searching
`src`, and read around the match. **Not run:** no build and no test.

## What to read (Tomás)

| Read | Why |
|---|---|
| **Decisions** D6 to D10 | What the operator sees. The **medium** ones are where you can change my mind |
| **§6 Findings** | What the code does that the spec did not say |
| **§7 Slices** | Two PRs, and what each needs |

**Skip** D1 to D5 and §1 to §5: they are for whoever implements and for the second inspection.

---

## Decisions

| # | Decision | Strength |
|---|---|---|
| D1 | **One table, two new columns.** `parties` gains `kind` (`Person` or `Company`, stored as text like the other enums) and `business_name`; `first_name` and `last_name` become nullable. A check constraint **(new)** `ck_parties_kind` allows exactly each kind's fields. A second table would make contracts and receipts know the kind | Strong |
| D2 | **Existing rows become `Person` through the column's default, and the default stays in the database.** The previous version of the program can then still insert persons, which is what the proposal's rollback promises | Medium on keeping the default |
| D3 | **The CUIT prefix is checked in the domain, not in the database.** Stored rows may break it (spec Requirement 2), and a constraint would refuse them on migrating | Strong |
| D4 | **One type builds both formats of a name: `PartyName` (new, `Domain/Parties/PartyName.cs`).** `Party` and `PartyListing` expose `ListName` ("Surname, Name") and `FullName` ("Name Surname") from it, and for a company both are the business name. No other file joins the parts | Strong |
| D5 | **`Party` keeps its constructor for persons and gains `Party.Company(...)` (new).** 37 places build a person today; none changes | Strong |
| D6 | **The choice is a two-option switch, "Persona" and "Persona jurídica", at the top of the Identidad card**, with the look of the role filter on the same screen. It is there both when creating and when correcting | Medium |
| D7 | **For a company the card shows "Razón social" and "CUIT", both required.** For a person it stays as it is | Strong |
| D8 | **A person who looks like a company and has neither DNI nor CUIL gets one warning with both sentences.** Today the missing-identifier warning comes from the registry after the form's own, so the operator would press "Guardarla igual" twice; the spec asks for one confirmation | Strong |
| D9 | **Correcting the kind shows a "Tipo" row in the confirmation table that already exists**, followed by the name fields that appear and disappear, as "(sin dato)" | Strong |
| D10 | **Texts that only fit a person change**: the list's column reads "NOMBRE O RAZÓN SOCIAL" and the search box "Buscar por nombre, DNI, CUIL o CUIT". The screen stays "Personas" and the button "Nueva persona" | Medium |

## Table of Contents

1. Technical approach
2. Domain
3. Infrastructure
4. Presentation and desktop
5. Testing strategy
6. Findings
7. Slices, sizes and test mapping
8. Threats and rollback
9. Questions

## 1. Technical approach

Contracts, accounts and receipts point at a party by id and only ever show its name. So the change has two halves: the party learns its
kind (D1, D5), and every place that builds a name asks `PartyName` instead (D4). Nothing in `Domain/Leasing`, `Domain/Accounts` or
`Domain/Collection` changes.

## 2. Domain

### 2.1 `PartyKind` and `PartyName` **(new)**

`PartyKind { Person, Company }`. `PartyName` takes kind, first name, last name and business name and gives `Listed` and `Full`.

### 2.2 `Party` (modified)

- `Kind`, `BusinessName`; `FirstName` and `LastName` become nullable; `ListName` and `FullName`, computed and not stored.
- `Party.Company(id, businessName, cuit, email, phoneNumber, domicile)`.
- A private parameterless constructor for EF (Finding F6), as `Contract.cs:112` and `ContractAccount.cs:54` have.
- `CorrectIdentity` keeps its signature, sets `Kind` to `Person` and clears the business name. `CorrectAsCompany(businessName, cuit)`
  **(new)** sets `Company` and clears first name, last name and DNI. The id never changes, so contracts follow (spec Decision 12).

### 2.3 `PartyDraft` and its rules (modified)

- `PartyDraft` gains `Kind` (default `Person`) and `BusinessName`, last and optional, so today's calls compile unchanged.
- `Normalized()` drops the fields of the kind not chosen. That one line is how spec Decision 11 keeps what was typed on screen and never
  saves it.
- `PartyIdentifiers.KindOf(cuil)` **(new)**: 20, 23, 24, 27 give `Person`; 30, 33, 34 give `Company`; anything else gives null.
- `Problems`: for a company, business name (missing, too long, or not allowed), CUIT (missing, wrong length, wrong check digit), and the
  contact rules. For both kinds, once the CUIT is valid, its prefix (`KindOf` gives the other kind).
- `Warnings(draft, stored)`: `stored` **(new, optional)** is the party being corrected. `LooksLikeCompany` **(new)** is given for a
  person whose first or last name, folded with `TextFold.Fold` and without dots, is or ends in the word "sa", "srl" or "sas", also when
  typed with spaces ("S. A."). It is not given when `stored` is a person with those same two names. The method today returns early
  without a DNI; it now collects.
- `PartyField.BusinessName` **(new)**. `PartyRefusal` gains one value for each new problem, each with its own Spanish text.

### 2.4 `PartyListing` (modified)

Gains `Kind` and `BusinessName` as init properties, and both enter `Equals` and `GetHashCode`, which are written by hand
(`IPartyRegistry.cs:38-50`): left out, a change of kind would read as no change.

## 3. Infrastructure

### 3.1 Migration **(new)** `AddPartyKind`

Adds `kind` (text, 16, not null, default `'Person'`) and `business_name` (text, null), makes both names nullable, and adds:

```sql
CONSTRAINT ck_parties_kind CHECK (
  (kind = 'Person' AND first_name IS NOT NULL AND last_name IS NOT NULL AND business_name IS NULL)
  OR (kind = 'Company' AND business_name IS NOT NULL AND cuil IS NOT NULL
      AND first_name IS NULL AND last_name IS NULL AND dni IS NULL))
```

The program's role already holds INSERT and UPDATE on the whole table (`20260924202549_AddUsersAndRoles.cs:157`), so no grant changes.
`Down` refuses to run while a company exists, with a message, instead of inventing names for it.

### 3.2 `PartyRegistry` (modified)

`CreateAsync` and `CorrectAsync` choose by the draft's kind. `SearchFields` and `SortKey` use the business name for a company. The unique
index on `cuil` already covers both kinds, and its refusal already names the holder.

### 3.3 Every place that builds a name

| Place | Today | After |
|---|---|---|
| `Infra/CollectionDesk.cs:419` `DescribeParty` (also used by `AccountListings`, `ContractRegistry`, `GoLiveSetup`) | "Surname, Name" | `party.ListName` |
| `Infra/PartyRegistry.cs:125-132` | search and order | §3.2 |
| `Infra/ContractRegistry.cs:329` | "Name Surname" | `tenant.FullName` |
| `Infra/AdjustmentDesk.cs:465` | joined inside the query | read the party, then `FullName` |
| `Infra/IndexRegistry.cs:172`, `:182` | parts read, joined after | read the party, then `FullName` |
| `Infra/UnitRegistry.cs:46`, `:60` | parts read, joined after | read the party, then `FullName` |
| `Domain/Parties/IPartyRegistry.cs:52` | "Name Surname" | from `PartyName` |
| `Pres/Parties/PartiesViewModel.cs:596` | "Surname, Name" | `Listing.ListName` |
| `Pres/Contracts/ContractFormViewModel.cs:1059-1063` | "Surname, Name" and search text | `person.ListName`, plus `FullName` for the search |
| `Desk/Views/ContractFormView.xaml:254`, `:404` | three `Run`s with a comma | one binding to `ListName` |

After it, searching `src` for `FirstName` finds only the party, its draft and listing, its configuration and registry, and the form.

## 4. Presentation and desktop

- `PartiesViewModel` gains `Kind` and `BusinessName`. Changing either withdraws a pending confirmation, as every field does; changing
  the kind also clears the errors on screen, which belong to the other kind's fields.
- `HasChanges` and `ChangesFrom` include both. "Tipo" reads "Persona" or "Persona jurídica" (D9).
- D8: when the draft looks like a company and has neither identifier, the form's warning carries both sentences and accepting it submits
  with `acceptNoIdentifier: true`. Every other case follows today's path.
- `ContractFormViewModel.cs:799` builds a stand-in for a party the list no longer offers. It becomes a listing that shows the contract's
  name as it is (Finding F8).
- `PartiesView.xaml`: the switch, and the two field groups shown by kind. The "CUIL o CUIT" box is the same one for both, with its label
  and required mark changing.
- `docs/guia-de-uso.md`, section Personas: how to load a persona jurídica, and how to correct the kind.

## 5. Testing strategy

Test first, by layer. The rules go in `Domain.Tests` with CUITs whose check digit is right, so a refusal can only come from the prefix.
The constraint, the migration, the search and the names go in `Infrastructure.Tests` against `postgres:17.6`.

Spec Test 10 is the guard for D4: it seeds one contract with a company as tenant and lessor and reads every query of §3.3. It is shown
failing by putting one old join back.

## 6. Findings

| # | Finding | Consequence |
|---|---|---|
| F6 | **`Party` has no constructor for EF**, so reading a row goes through the public one, which refuses an empty first name (`Party.cs:28-29`). Reading the first company would throw. | §2.2. Test 10 proves it, since it reads one back |
| F7 | **The missing-identifier warning comes from the registry, after the form's own** (`PartiesViewModel.cs`, `SubmitAsync`). | D8 |
| F8 | **A party the contract form can no longer find is shown today with a stray comma at the end** ("Pérez, Juan, "), because its whole name is put in the surname (`ContractFormViewModel.cs:799`). | The new stand-in removes it. It is the one text of a person that changes, and it is a defect |
| F9 | **The compiler does not warn when an absent name is joined into a text**; it would print as blank. | The list in §3.3 and Test 10 are the guard, not the compiler |

## 7. Slices, sizes and test mapping

| Slice | What | Tests | Size | Needs |
|---|---|---|---|---|
| **PR 1** | Domain, migration, registry and every name (§2, §3, and the two name rows of `Pres` and the one of `Desk`). Nothing new is visible | 1, 2, 3, 5, 6, 7, 9 to 12, 14, 15; the domain half of 8; the infrastructure half of 13 | about 450 lines | **Docker** |
| **PR 2** | The form: switch, fields, warning, correction of the kind, texts and guide (§4) | 4; the screen half of 8 and 13 | about 300 lines | Docker for the full suite; **PRUEBA restored** and its migration run by Tomás for the live check |

PR 1 has the migration: **Risk: item 1 (persisted format change)**, so it gets an independent verifier and the native review if enabled.

## 8. Threats and rollback

| Threat | Answer |
|---|---|
| A place that builds a name is missed | Test 10 and the search at the end of §3.3 |
| The migration alters a person | Test 14 compares every column before and after |
| The new program runs before the migration | It fails on reading parties. Tomás runs the migration first, as in every earlier change |
| Going back after companies exist | `Down` refuses. Going back means correcting them to persons first |

## 9. Questions

None.
