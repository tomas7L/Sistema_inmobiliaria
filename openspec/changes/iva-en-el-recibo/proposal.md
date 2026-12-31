# Proposal: iva-en-el-recibo (VAT on the rent, for the contracts that carry it)

**Approved by Tomás on 2026-12-31.** Written 2026-12-28, from `openspec/domain/respuestas-del-dueno.md` §18 (the owner's request and one real monthly email) and the
current code. No separate exploration: the findings are cited where they are used.

**What to read (Tomás):** §1 Intent, §2 Scope, §4 Decisions and §5 Settled questions. **Skip** the rest unless you want the detail.

## Contents

1. Intent
2. Scope
3. Approach
4. Decisions (with how strongly each is held)
5. Settled questions, and what the accountant confirms
6. Capabilities and affected areas
7. Risks
8. Rollback
9. Size and preconditions
10. Success criteria

## 1. Intent

Some contracts charge VAT on top of the rent. The system has no place for it, so today the tenant's debt and the receipt would both be
short by 21% of the rent. The operator could type it under "Otros Conceptos", but then the arrears list and the notices would still
show the wrong debt. This change lets a contract say it carries VAT, and the system charges it every month.

In the real email: VAT is 21% of the rent alone, it is added to the total, and the 8% administration fee is taken from the rent
without VAT.

## 2. Scope

### In scope

- A contract can carry a VAT rate. A contract without one behaves exactly as today.
- Each month's VAT is part of what the tenant owes: the cash desk, the arrears list and the notices include it.
- Both receipts show it on its own line.
- Setting the rate when creating or correcting a contract, for the months not yet charged.

### Out of scope

- Electronic invoices. The owner makes them himself (§10 of his answers), and the receipt does not replace one.
- VAT on the agency's own fees.
- Emailing the receipts, and stamp tax: each is its own change.
- Companies as lessors: `personas-juridicas`. Neither change needs the other.

## 3. Approach

**VAT is a charge in the account, not only a line on paper.** The receipt takes its rent and surcharge from the contract's account
(`ReciboBuilder.cs`, `ReciboLedgerFigures`). Adding VAT only when printing would leave the account, the arrears list and the notices
without it. So each month that charges rent also charges its VAT, as its own movement.

**The rate lives on the contract**, as the administration rate already does. The amount is stored when the month is charged and is
never recomputed, so changing the rate later does not alter a past month.

## 4. Decisions

| # | Decision | Strength |
|---|---|---|
| V1 | **Each contract says whether it carries VAT**, as a percentage; empty means none. The form has a "Lleva IVA" box, off by default, that proposes 21%. Not a setting for the whole system | Strong. The rents visible in his spreadsheet show no VAT |
| V2 | **VAT is owed like the rent**: it enters the account every month | Strong. Otherwise the debt shown is wrong |
| V3 | **It is calculated on the rent, not on tasa municipal, seguro or otros conceptos** | Strong. It is what the email does |
| V4 | **The administration fee does not include VAT in its base** | Strong. The email's figures match only that way |
| V5 | **On a contract with VAT, the late surcharge (2% a day) is calculated on the rent without VAT and carries VAT itself** | Medium. Article 10 of the VAT law counts interest for late payment as part of the taxed price. See Q2 |
| V6 | **A late adjustment's difference also carries VAT**, because it is rent | Medium |
| V7 | **Whole pesos, cents dropped**, like every other amount in the system. The email shows VAT with cents (,17) | Medium. The difference is under one peso a month |
| V8 | **Changing the rate only affects months not yet charged** | Strong. The account never rewrites a past month |
| V9 | **Both receipts show the VAT line** | Strong. In the email the lessor receives it |
| V10 | **Loading an old debt on a contract with VAT separates the VAT part.** The form proposes it from the total and the rate (total × 21 / 121 at 21%), and the operator can correct it | Medium. Without it the administration fee would be calculated on VAT too |

## 5. Settled questions, and what the accountant confirms

Nothing here waits on Tomás, and nothing stops the specification (2026-12-31).

- **Q1. Which contracts carry VAT?** Not a decision of the system: the operator ticks the box on each contract. General rule, from
  secondary sources: a home for the tenant and family is exempt; commercial premises pay 21% when the lessor is *responsable
  inscripto*; a *monotributista* lessor charges none.
- **Q2. Does the surcharge carry VAT?** Yes (V5), from article 10 of Law 23.349 as quoted by secondary sources; the official text
  could not be opened.
- **Q3. A contract loaded with an old debt.** Settled by V10.

**Before loading real contracts with VAT**, Nicolás's accountant confirms two things: which contracts carry it, and that the late
surcharge carries it too, calculated on the rent without VAT.

## 6. Capabilities and affected areas

Modified capabilities: `lease-contract` (the rate), `contract-account` (the monthly charge), `receipt` (the line), `cash-desk`
(the preview), `tenant-notices` (the detail of the debt). No new capability.

| Area | Change |
|---|---|
| `src/Inmobiliaria.Domain/Leasing/Contract.cs` | The rate |
| `src/Inmobiliaria.Domain/Accounts/` | The new movement, and the balance and coverage rules that must count it |
| `src/Inmobiliaria.Domain/Collection/` | The receipt line; charging, collecting, annulling and cancelling with VAT |
| `src/Inmobiliaria.Infrastructure/Persistence/` | Column, constraints, one migration, `AccountMaterialiser.cs` |
| `src/Inmobiliaria.Presentation/`, `src/Inmobiliaria.Desktop/` | The contract form, the cash desk preview, the printed row |

## 7. Risks

| Risk | Likelihood | Answer |
|---|---|---|
| A rule that lists the kinds of movement forgets VAT, and a balance is wrong | Medium | The kinds are named in several files; the design lists every one, and tests cover paying, annulling and cancelling |
| A contract without VAT changes behaviour | Low | Tests pin that its account and receipts stay identical |
| Someone reads the receipt as an invoice | Low | It is not one, and nothing in this change makes it look like one |

## 8. Rollback

Before any contract carries VAT, installing the previous version is enough and the new column stays unused. Afterwards, the previous
version would not understand the VAT movements, so going back means correcting the data.

## 9. Size and preconditions

About 700 to 1,000 lines with tests, so probably two or three PRs; the model change and its migration go together in one.
**Risk: item 1 (persisted format change)** for the PR with the migration.

**Docker** for the Infrastructure tests. **Supabase PRUEBA** restored for the live check; Tomás runs the migration there.

## 10. Success criteria

- [ ] A contract at 21% with a rent of 438,277 charges 92,038 of VAT, and its 8% fee is 35,062.
- [ ] The same debt appears in the cash desk, the arrears list and the notice.
- [ ] Both receipts show the VAT line.
- [ ] A contract without VAT gives the same account and receipts as before.
- [ ] Changing the rate leaves every month already charged as it was.
