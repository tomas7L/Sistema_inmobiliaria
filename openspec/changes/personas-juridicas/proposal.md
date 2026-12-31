# Proposal: personas-juridicas (companies as parties to a contract)

**Approved by Tomás on 2026-12-31.** Written 2026-12-28, from `openspec/domain/respuestas-del-dueno.md` §24 and the current code. No separate exploration.

**What to read (Tomás):** §1 Intent, §2 Scope and §4 Decisions. **Skip** the rest unless you want the detail.

## Contents

1. Intent
2. Scope
3. Approach
4. Decisions (with how strongly each is held)
5. Capabilities and affected areas
6. Risks
7. Rollback
8. Size and preconditions
9. Success criteria

## 1. Intent

At least one lessor may be a company: the December email shows the lessor's share transferred to an S.A. That is an inference, not
something Nicolás said; the account could belong to a company while the lessor is a person. Tomás asked for the option anyway
(2026-12-31). The system only knows natural persons: it requires a first and a last name
and refuses digits in them (`PartyDraft.cs`, `party-registry` spec). A company could be forced in by splitting its name in two, and then
receipts and searches would show it wrong. This has to be ready before the real data is loaded, or those records must be redone.

## 2. Scope

### In scope

- Creating and correcting a company, with its business name (*razón social*) and CUIT.
- Using it on a contract like any other party.
- Showing its business name wherever a person's name appears: lists, search, contracts, cash desk, arrears, notices and receipts.

### Out of scope

- The company's representative or contact person.
- VAT: `iva-en-el-recibo`. A company does not automatically carry VAT, nor does a person automatically not.
- Changing the people already loaded.

## 3. Approach

**One registry, two kinds.** A party says whether it is a person or a company. Contracts, accounts and receipts keep pointing at a
party and do not need to know which kind it is.

**One place builds the name.** Today at least four files build it on their own (`CollectionDesk.cs`, `PartyRegistry.cs`,
`UnitRegistry.cs`, `AdjustmentDesk.cs`), some as "Name Surname" and others as "Surname, Name". With companies each would need its own
exception, so the rule moves to one place and both formats are kept for people.

## 4. Decisions

| # | Decision | Strength |
|---|---|---|
| E1 | **The form asks "Persona" or "Persona jurídica"**, and shows only the fields of the one chosen. "Persona" is the default | Strong |
| E2 | **A company requires business name and CUIT**, and has no DNI. The check digit rule already in the system applies to a CUIT too | Strong on the name; medium on requiring the CUIT |
| E3 | **A company can hold any role**: lessor, tenant or codeudor | Medium. Only one possible case has been seen, a lessor; forbidding the others would be a rule nobody asked for |
| E4 | **The business name accepts digits, dots and symbols** such as "S.A." or "3 Hermanos" | Strong |
| E5 | **Email and phone work as for a person**: at least one is required | Strong |
| E6 | **The CUIT must match the kind**: one starting with 30, 33 or 34 is refused for a person, and one starting with 20, 23, 24 or 27 is refused for a company. The kind can be corrected, with a confirmation, if every rule of the new kind is met (changed 2026-12-31; spec Decision 12) | Strong. The name alone cannot tell: "NORTE" / "S.A." passes today's name rule. The one gap is a company loaded as a person with no CUIT, which is fixed by correcting the kind |

## 5. Capabilities and affected areas

Modified capabilities: `party-registry` (the two kinds), `receipt` and `cash-desk` (the name shown). No new capability.

| Area | Change |
|---|---|
| `src/Inmobiliaria.Domain/Parties/` | The kind, its rules, and the one place that builds the name |
| `src/Inmobiliaria.Infrastructure/Persistence/` | Column, constraint, one migration, and the files in §3 |
| `src/Inmobiliaria.Presentation/Parties/`, `Contracts/` | The form and the contract's party search |
| `src/Inmobiliaria.Desktop/Views/PartiesView.xaml`, `ContractFormView.xaml` | The choice and the fields |

## 6. Risks

| Risk | Likelihood | Answer |
|---|---|---|
| A screen still shows an empty first name or a loose comma | Medium | One place builds the name, and the design lists every use |
| An issued receipt changes its name | Low | Receipts keep the name they printed (`party-registry` spec, Decision 29) |

## 7. Rollback

Before any company is loaded, installing the previous version is enough. Afterwards, companies would have to be reloaded as people.

## 8. Size and preconditions

About 400 to 600 lines with tests, in one or two PRs. **Risk: item 1 (persisted format change)** for the PR with the migration.

**Docker** for the Infrastructure tests. **Supabase PRUEBA** restored for the live check; Tomás runs the migration there.

## 9. Success criteria

- [ ] A company is created with business name and CUIT, without a DNI or a last name.
- [ ] It is found by name and by CUIT, and can be put on a contract.
- [ ] Its receipt, notice and lists show the business name exactly as typed.
- [ ] Every person already loaded looks the same as before.
