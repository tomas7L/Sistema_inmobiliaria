# Lease Contract Specification

## Purpose

`Contract` records a signed lease: its lifecycle state and dates, its total rent (**canon**), its
honorarios (agency fee) rate, its party roles with their multiplicity, and — for multi-unit
leases — the per-unit rent split. Rent index adjustment math and collection are out of scope;
canon and honorarios are stored values only.

## Requirements

### Requirement: Party Role Multiplicity

The system MUST support 1..N Lessors (**locadores**), exactly 1 Tenant (**locatario**), and 0..N
Co-debtors (**codeudores**, solidarily liable for the whole debt) per contract, via role
assignments with no hardcoded upper bound.

#### Scenario: Condominio — two lessors

- GIVEN a contract is being recorded for a jointly owned unit
- WHEN two lessors are assigned to it (e.g. "VICO LESLIE" and "VICO ALEJANDRA")
- THEN both assignments MUST be accepted

#### Scenario: Exactly one tenant enforced

- GIVEN a contract already has one Tenant assigned
- WHEN a second Tenant assignment is attempted on the same contract
- THEN the system MUST reject it

#### Scenario: Zero or many codebtors

- GIVEN a contract with no codebtors
- WHEN it is saved
- THEN it MUST be accepted
- AND a contract with two codebtors MUST also be accepted with no upper bound enforced

### Requirement: Role-Scoped Uniqueness

The uniqueness key for a party assignment MUST include Role, so one `Party` MAY hold two
different roles on the same contract, but the same Party+Role pair MUST NOT repeat.

#### Scenario: Same party as lessor and codebtor

- GIVEN a Party is already a Lessor on a contract
- WHEN the same Party is also assigned as Codebtor on that same contract
- THEN both assignments MUST be accepted

#### Scenario: Duplicate Party+Role rejected

- GIVEN a Party is already assigned as Codebtor on a contract
- WHEN the same Party is assigned as Codebtor again on that same contract
- THEN the system MUST reject the duplicate

### Requirement: Codebtor Terminology

The system MUST use "Codebtor" (**codeudor**) for the solidary co-debtor role. "Garante"
(guarantor — a distinct liability regime) MUST NOT appear in role names, enum values, or
generated artifacts.

#### Scenario: Role enum has no Garante value

- GIVEN the set of valid party roles
- WHEN it is inspected
- THEN it MUST contain only Lessor, Tenant, Codebtor
- AND MUST NOT contain any value named or derived from "Garante"

### Requirement: No Draft State

Contract lifecycle states MUST be limited to `Active`, `PendingTermination`, and `Ended` (with a
reason). There MUST NOT be a pre-signature/Draft state, since the lease is signed on paper and
recorded afterward.

#### Scenario: New contract recorded directly as Active

- GIVEN a lease has already been signed
- WHEN it is recorded in the system
- THEN it MUST be created in `Active` state, never in a Draft state

#### Scenario: Future start date still Active

- GIVEN a lease signed today has a `StartDate` next month
- WHEN it is recorded
- THEN its state MUST be `Active` (the future `StartDate` alone represents "signed, not yet
  started")

### Requirement: Past Nominal End Date Is Not Ended

A contract whose `NominalEndDate` has passed MUST remain `Active` unless a party has actively
initiated termination. Continuation past `NominalEndDate` MUST NOT auto-transition the contract
to `Ended` (no **tácita reconducción** — the lease continues on the same terms, not via automatic
renewal).

#### Scenario: Contract past nominal end date without termination

- GIVEN a contract's `NominalEndDate` is in the past
- AND no `NoticeGivenDate` or termination has been recorded
- WHEN its state is evaluated
- THEN it MUST remain `Active`
- AND it MUST be reported as the governing contract of its unit

#### Scenario: Termination initiated after nominal end date

- GIVEN a contract's `NominalEndDate` is in the past and it is still `Active`
- WHEN a party serves notice, setting `NoticeGivenDate` and `PlannedMoveOutDate`
- THEN the contract MUST transition to `PendingTermination`

### Requirement: Lifecycle Dates

`Contract` MUST store `StartDate`, `NominalEndDate`, `NoticeGivenDate` (nullable until notice is
given), `PlannedMoveOutDate` (nullable until notice is given), and `ActualEndDate` (nullable
until ended).

#### Scenario: Contract created with only start and nominal end dates

- GIVEN a new contract is recorded
- WHEN only `StartDate` and `NominalEndDate` are provided
- THEN `NoticeGivenDate`, `PlannedMoveOutDate`, `ActualEndDate` MUST be null

### Requirement: Ended Requires a Reason

A contract transitioning to `Ended` MUST record an end reason (expiry, early termination by
tenant, termination for cause, or mutual agreement).

#### Scenario: Ending without a reason rejected

- GIVEN an Active or PendingTermination contract
- WHEN it is set to `Ended` without a reason
- THEN the system MUST reject the transition

### Requirement: Multi-Unit Coverage With a Single Stored Canon

A `Contract` MUST support 1..N units via `ContractUnit`. A single-unit contract is the N=1 case
at 100% share — there is no separate "multi-unit mode". The total rent (**canon**) MUST be stored
once, on `Contract`.

#### Scenario: Single-unit contract is implicitly 100%

- GIVEN a contract covers exactly one unit
- WHEN it is saved
- THEN it MUST have one `ContractUnit` row with `SharePercentage = 100%`

#### Scenario: Multi-unit contract splits shares

- GIVEN a contract covers two units
- WHEN shares are assigned
- THEN two `ContractUnit` rows MUST exist, one per unit

### Requirement: Shares Must Sum to Exactly 100%

The sum of `SharePercentage` across all `ContractUnit` rows of a contract MUST equal exactly
100%. A split that does not sum to 100% MUST be rejected.

#### Scenario: Valid split accepted

- GIVEN a two-unit contract
- WHEN shares of 60% and 40% are assigned
- THEN the split MUST be accepted

#### Scenario: Invalid split rejected

- GIVEN a two-unit contract
- WHEN shares of 60% and 30% are assigned
- THEN the system MUST reject the split

### Requirement: A Unit Appears at Most Once in a Split

A unit MUST NOT appear more than once in a contract's rent split. This MUST be checked before the
100% sum rule, because two 50% rows for the same unit total exactly 100% and would otherwise pass.

The composite primary key on `contract_units` rejects this case as well, but only at save time and
with an opaque database error. The domain check exists so the caller learns which rule it broke
while it can still correct the input.

#### Scenario: Same unit listed twice rejected

- GIVEN a contract and a single unit
- WHEN shares of 50% and 50% are assigned, both to that same unit
- THEN the system MUST reject the split, even though the percentages total 100%

### Requirement: A Contract Covers at Least One Unit From Creation

A `Contract` MUST NOT exist without at least one unit. The rent split MUST be supplied when the
contract is constructed, so a lease that leases nothing cannot be represented even in memory.

The database cannot enforce this rule. The rent-split constraint trigger is row-level and never
fires for a contract with no `contract_units` rows at all, so a contract with zero units is
database-legal. The domain is therefore the only place this rule can live, and it MUST actually
enforce it rather than merely be documented as doing so.

#### Scenario: Contract constructed without units rejected

- GIVEN a request to create a contract
- WHEN no unit shares are supplied
- THEN construction MUST be rejected

#### Scenario: Contract constructed with a valid split accepted

- GIVEN a request to create a contract covering one unit at 100%
- WHEN it is constructed
- THEN the contract MUST be created Active with one `ContractUnit` row

### Requirement: Contract May Reference an Adjustment Clause

A `Contract` MUST support an optional reference to a single `AdjustmentClause` describing how its canon is adjusted. A contract with no clause is a valid fixed-price lease.

#### Scenario: Contract with a clause

- GIVEN a contract whose lease states a semiannual IPC/RIPTE average adjustment
- WHEN the contract is recorded with its `AdjustmentClause`
- THEN the contract MUST expose that clause for due-date derivation and coefficient computation

#### Scenario: Contract without a clause

- GIVEN a contract whose lease has no adjustment language
- WHEN the contract is recorded with no `AdjustmentClause`
- THEN the contract MUST be valid and MUST be treated as fixed-price

### Requirement: Share Stored as Percentage, Never Amount

`SharePercentage` MUST be stored as a percentage, never as a fixed monetary amount, so it survives a change to the total canon (adjusted semiannually by IPC/RIPTE) without recalculation. This requirement applies specifically to canon changes that originate from a confirmed `RentAdjustment`, not only to an arbitrary manual `ChangeMonthlyRent` call, because a confirmed adjustment is the mechanism that actually reaches this code path in production.

#### Scenario: Canon change leaves percentages untouched

- GIVEN a two-unit contract with shares 50% and 50%, and canon $100,000
- WHEN the contract's total canon is changed to $150,000
- THEN the stored shares MUST remain 50% and 50%
- AND MUST still sum to exactly 100%

#### Scenario: Confirmed adjustment leaves percentages untouched

- GIVEN a two-unit contract with shares 60% and 40%, and canon $450,000
- WHEN a `RentAdjustment` is confirmed raising the canon to $517,500
- THEN the stored shares MUST remain 60% and 40%
- AND MUST still sum to exactly 100%, with no recalculation triggered by the adjustment

### Requirement: Deterministic Residue on Equal Split

When units are split equally and the total does not divide evenly, the residue MUST be assigned
deterministically: the largest resulting share absorbs the residue; when shares are tied, the
lowest unit id receives it. All share values MUST use `decimal` arithmetic, never floating point.

#### Scenario: Equal three-way split with residue

- GIVEN a contract covers three units with an equal-split request
- WHEN 100% is divided by 3
- THEN the unit with the lowest unit id among the tied shares MUST receive the residual hundredth
- AND the three shares MUST still sum to exactly 100%

### Requirement: Split Persisted, Not Re-Derived Monthly

The stored `SharePercentage` values MUST persist unchanged across billing cycles. They MUST NOT
be recalculated automatically each month; only an explicit change to the contract's units or
total canon reopens the split for edit.

#### Scenario: Split reused across months

- GIVEN a contract has a saved split
- WHEN two consecutive monthly liquidations reference that contract
- THEN both MUST read the same stored split, unchanged

#### Scenario: Adding a unit reopens the split

- GIVEN a contract has a saved split for two units
- WHEN a third unit is added to the contract
- THEN the split MUST be re-opened for an explicit edit before it is valid again

### Requirement: Honorarios Percentage Is Stored, Nullable

`Contract` MUST store a nullable honorarios (agency management fee) percentage rate. This
capability stores the value only; it does not compute fees.

> **"Honorarios" names TWO different things in this agency. This requirement is about the first.**
>
> 1. **Honorarios de administración** — a **PERCENTAGE** of the rent (8%, 6%, it varies by owner),
>    paid by the **owner**, **every month** for the life of the contract, printed on the owner's
>    part of the receipt. This requirement, and every other use of "honorarios" written before
>    2026-09-23, means this one.
> 2. **Honorarios contractuales** — a fixed **AMOUNT** for handling the contract, paid by the
>    **tenant**, **once**, in **1 to 6 fixed instalments** that never adjust. Paying in full is
>    simply one instalment, not a separate case. It is printed on the tenant's part of the monthly
>    receipt, never the owner's. Confirmed 2026-09-23. **Modelled** by the requirement "A Contract Carries a Honorarios Contractuales Plan"; the administration rate above is now read by `receipt` to compute the propietario recibo's line.
>
> The contrast that matters: the owner's is a **rate** that rides the rent upward as it adjusts;
> the tenant's is an **amount** fixed at signing that never moves. Storing either one the other
> way round would be wrong.
>
> Anything added later MUST disambiguate which of the two it means. See
> `openspec/domain/respuestas-del-dueno.md`.
>
> **OPEN — where the administration rate belongs.** It is stored here, on `Contract`, because the
> administration mandate is cláusula DÉCIMA SEXTA *of the lease itself* rather than a separate
> agreement. But the rate is negotiated with the **owner**, so an owner holding several contracts
> carries the same rate copied into each one with nothing binding the copies together. The team is
> reviewing this. It is recorded as an open question, not a settled decision, and may change.

#### Scenario: Honorarios unassigned

- GIVEN a contract is recorded without a known honorarios rate
- WHEN it is saved
- THEN the honorarios field MUST be storable as null

#### Scenario: Honorarios rate recorded

- GIVEN a contract with an agreed honorarios rate of 8%
- WHEN it is saved
- THEN the stored value MUST be 8%

### Requirement: A Contract Carries Its Own Due Day

`Contract` MUST store the day of the month its rent falls due, defaulting to **10**. Mora, and
therefore recargo, MUST be counted from that day.

The agency applies the 10th to everyone today. The owner MAY set another day for a particular
tenant, and the model must not prevent him: this is the same pattern the project already follows for
the adjustment clause, the honorarios percentage and the rent split — what the paper says, the
record carries.

> **Why this requirement exists at all.** Earlier drafts of this change asserted repeatedly that
> "the 10 is the contract's due day, not a constant". That was **false**: `Contract` stored no such
> field. Every calculation in `contract-account` — when a period falls due, how many days of mora
> have passed, what recargo is owed — depends on it, and none of them could have been implemented.
> It is recorded here rather than quietly added, because a false claim repeated across three
> documents is worth leaving a mark.

#### Scenario: A contract defaults to the 10th

- GIVEN a contract created without a due day specified
- WHEN its due day is read
- THEN it MUST be 10

#### Scenario: A contract can carry a different due day

- GIVEN a contract created with a due day of 5
- WHEN its due day is read
- THEN it MUST be 5
- AND mora on its periods MUST be counted from the 5th

#### Scenario: An impossible due day is refused

- GIVEN a contract being created
- WHEN a due day of 0, or of 32, is supplied
- THEN it MUST be refused

#### Scenario: Existing contracts keep working

- GIVEN contracts that existed before this change
- WHEN the migration adding the column runs
- THEN every one of them MUST carry a due day of 10
- AND no existing contract row MUST be otherwise altered

---

### Requirement: A Contract Carries a Honorarios Contractuales Plan
`Contract` MUST be able to store a honorarios contractuales plan: a **fixed amount** and an
**instalment count from 1 to 6**. Amount and count MUST be stored together or both absent. Paying in
full is simply a count of 1, not a separate case. The amount is a fixed sum, **never a percentage**,
and MUST NOT change when the rent adjusts. A contract with no plan MUST be storable (most have none).

The amount MUST be a positive whole peso and the count MUST be a whole number from 1 to 6. A plan MUST
NOT be changed after any of its instalments has been written to the account (Decision 32).

> **Not to be confused with the administration percentage.** The existing requirement "Honorarios
> Percentage Is Stored, Nullable" is the owner's monthly percentage. This one is the tenant's one-off
> fee. Every future mention MUST say which.

#### Scenario: A plan is stored

- GIVEN a contract being created with a plan of 3 instalments of 30,000
- WHEN it is saved
- THEN the stored amount MUST be 30,000 and the count 3

#### Scenario: A contract with no plan is valid

- GIVEN a contract created without a plan
- WHEN it is saved
- THEN it MUST be accepted

#### Scenario: A count outside 1 to 6 is refused

- GIVEN a plan with a count of 0, or of 7
- WHEN it is supplied
- THEN it MUST be refused

#### Scenario: An amount that is not positive is refused

- GIVEN a plan with an amount of 0 or a negative number
- WHEN it is supplied
- THEN it MUST be refused

#### Scenario: An amount without a count is refused

- GIVEN a plan with an amount and no count, or a count and no amount
- WHEN it is supplied
- THEN it MUST be refused

#### Scenario: The plan does not follow the rent

- GIVEN a contract with a plan of 30,000 whose rent is adjusted by 12%
- WHEN the plan is read
- THEN the amount MUST still be 30,000

#### Scenario: Existing contracts keep working

- GIVEN contracts that existed before this change
- WHEN the migration adding the plan runs
- THEN every one of them MUST carry no plan
- AND no existing contract row MUST be otherwise altered

#### Scenario: A plan cannot be changed once an instalment is written

- GIVEN a contract with an instalment already written
- WHEN a change of its plan is attempted
- THEN it MUST be refused

<!-- Added from gestion-de-alquileres (archived 2026-12-01). Decision, Requirement and Finding numbers, Test numbers and the R# tags
     inside these requirements refer to that change's spec: openspec/changes/archive/2026-12-01-gestion-de-alquileres/spec.md -->

### Requirement: Contracts Are Listed and Read

Both roles MUST be able to list contracts by tenant, lessor, unit and state, and to open a detail showing its dates, state, parties,
units and shares, canon, due day, honorarios rate, fee plan, clause and adjustment history. A contract past its nominal end date
MUST read as `Active` (`lease-contract/spec.md:88`), and the list MUST flag it as past its end date.

#### Scenario: A contract past its end is flagged, not ended

- GIVEN an `Active` contract whose nominal end date has passed
- WHEN the list is read
- THEN it MUST show `Active` and a past-end flag

### Requirement: A Contract and Its Account Are Created in One Operation

Creating a contract MUST write the contract, its parties, its unit shares, its optional clause and its empty account in one
transaction. Any refusal or failure MUST leave nothing written. The form MUST refuse:

- no tenant, or no lessor (Decision 34), or no unit;
- a start date not on the 1st (Decision P14), or one before the current month with no cutover date (Decision 31);
- a nominal end date before the start date;
- a canon that is not a positive whole peso;
- shares that do not total 100%;
- a unit already under an `Active` contract (Decision 30).

An amount typed for a unit's share MUST be converted to a percentage, with the residue rule at `lease-contract/spec.md:238`. The due
day MUST default to 10. The word "garante" MUST NOT appear.

The honorarios rate MUST be optional. Choosing a lessor MUST suggest the rate of that person's most recent contract carrying one, if
any. Left empty, a warning MUST say the desk will refuse collection until it is entered (`AccountDirectory.cs:83`), and the operator
MUST be able to proceed. Empty and 0% MUST remain different.

#### Scenario: A complete contract reaches the desk

- GIVEN an Empleado, a tenant, a lessor, a unit and a rate of 8%
- WHEN a contract is created with a start date of next month's 1st
- THEN it MUST be `Active`, with its parties, a 100% share and an empty account
- AND it MUST be findable at the cash desk

#### Scenario: Missing parties write nothing

- GIVEN a form with a lessor and no tenant
- WHEN it is submitted
- THEN it MUST be refused naming the tenant
- AND no contract, party, share or account row MUST exist

#### Scenario: A failed step rolls back everything

- GIVEN a contract whose account creation fails
- WHEN the operation runs
- THEN no contract row MUST remain

#### Scenario: The second tenant is refused by the database

- GIVEN a contract with a tenant
- WHEN a raw SQL insert adds a second tenant, as either role
- THEN PostgreSQL MUST refuse it

#### Scenario: A start date on the 15th is refused

- GIVEN a start date of the 15th
- WHEN the form is submitted
- THEN it MUST be refused, saying a contract takes effect on the 1st

#### Scenario: A contract signed a few days into its month is accepted

- GIVEN today is 5 November and a contract starting 1 November with due day 10
- WHEN an Empleado creates it
- THEN it MUST be accepted, with no warning

#### Scenario: A first due date already passed warns

- GIVEN today is 15 November and a contract starting 1 November with due day 10
- WHEN it is created
- THEN a warning MUST say November is already overdue
- AND the operator MUST be able to proceed

#### Scenario: A unit under an active contract is refused

- GIVEN a unit under an `Active` contract
- WHEN a new contract names it
- THEN it MUST be refused, naming the current tenant

#### Scenario: A unit being vacated warns

- GIVEN a unit under a `PendingTermination` contract with a move-out date
- WHEN a new contract names it
- THEN a warning MUST show that date
- AND the operator MUST be able to proceed

#### Scenario: The rate is suggested from the owner's last contract

- GIVEN a lessor whose last contract carries 6%
- WHEN that lessor is chosen on a new contract
- THEN 6% MUST be suggested and MUST remain editable

### Requirement: A Pre-Existing Contract Is Created by an Admin

The cutover date MUST be available on the form to an Admin only, and MUST be written in the same transaction as the contract. Its
bounds are those at `contract-account/spec.md:557`. An Empleado entering a start date before the current month MUST be stopped, with a
message saying an Admin has to load it. The account of a contract created this way MUST NOT hold a movement for any period due on or
before its cutover date, however it is read (`contract-account/spec.md:564`).

#### Scenario: An Admin loads a contract signed two years ago

- GIVEN an Admin, a start date two years back and a cutover date of today
- WHEN the contract is created and its account read
- THEN no accrual MUST exist for any period due on or before today

#### Scenario: An Empleado is stopped by the form

- GIVEN an Empleado and a start date two months back
- WHEN the form is submitted
- THEN it MUST be refused, saying an Admin has to load it

### Requirement: A Contract Is Corrected Until Its First Movement

Until its account holds a movement, a contract's dates, canon, due day, fee plan, shares, tenant and lessors MUST be correctable, and a
unit MUST be replaceable, under the same checks as creation. Adding a unit stays out of scope (`proposal.md` §2). After that, each of those MUST be refused
naming why, and saying that a contract wrong in those data is cancelled and created again (Requirement 23). The honorarios rate MUST stay
editable at any time, with a value from 0 to 100; entering one MUST be possible when none exists, and it MUST NOT alter an issued
recibo (`receipt/spec.md:229`). Decisions 32 and 33 govern the clause and the codeudores.

Correcting MUST go through a replacing operation, since neither role can delete a row (Finding F7).

#### Scenario: A missing rate is entered after movements exist

- GIVEN a contract with no rate and a movement on its account
- WHEN a rate of 8% is entered
- THEN it MUST be stored, and the desk MUST allow collection

#### Scenario: A canon cannot change after a movement

- GIVEN a contract with a movement on its account
- WHEN its canon is corrected through this form
- THEN it MUST be refused, and the canon MUST be unchanged

#### Scenario: A correction before any movement re-reads as the new figure

- GIVEN a contract with no movement and a canon typed as 50,000
- WHEN it is corrected to 500,000
- THEN its first period MUST accrue 500,000

#### Scenario: A codeudor is replaced after movements exist

- GIVEN a contract with movements and a codeudor
- WHEN that codeudor is replaced by another person
- THEN the contract MUST name the new codeudor

### Requirement: Notice and End Are Recorded

Both roles MUST be able to record notice, with a notice date not after today and a move-out date not before it, moving an `Active`
contract to `PendingTermination`. Both MUST be able to end an `Active` or `PendingTermination` contract with a reason and an end date
not after today and not before its start. The reason "Cargado por error" MUST NOT be offered here: only Requirement 23 uses it. A summary
MUST precede each, and ending MUST show the amount owed. **Debt MUST NOT block
ending** (`respuestas-del-dueno.md:292`). A mistaken one is undone by Requirement 24.

Periods with a due date after the end date MUST NOT accrue (`AccrualSchedule.cs:31`). A period already written stays on the ledger,
and the summary MUST say so when an end date falls before one. When the end date falls before the due date of its own month, the summary
MUST name that month and say the contract will not charge it (Decision 39).

#### Scenario: Ending before the month's due date names the month left uncharged

- GIVEN a contract due on the 10th
- WHEN its end summary is asked for the 5th
- THEN it MUST name that month and say the contract will not charge it

#### Scenario: A contract with debt can be ended

- GIVEN a contract owing 500,000
- WHEN it is ended with a reason
- THEN the summary MUST show 500,000 owed
- AND it MUST end, and the debt MUST still be collectable

#### Scenario: Ending with no reason is refused

- GIVEN an `Active` contract
- WHEN an end is submitted with no reason
- THEN it MUST be refused

#### Scenario: A move-out before notice is refused

- GIVEN a notice date of 10 October
- WHEN a move-out date of 1 October is entered
- THEN it MUST be refused

### Requirement: A Contract Loaded by Mistake Is Cancelled

Both roles MUST be able to cancel a contract at any time, however many days have passed, whether or not its account holds movements, and
even when it has already ended under another reason, which the cancellation replaces (Decision 35). Cancelling MUST require a written reason, where only spaces count as empty and no minimum length applies, and MUST be preceded by a summary naming the tenant, the units and the exact amount
that stops being owed. It MUST record who did it and when.

One transaction MUST:

- end the contract with the reason "Cargado por error", keeping the written reason;
- append a `Correction` naming each movement still owed, leaving the ledger balance at zero, with no recargo projected;
- leave every earlier movement unchanged, since nothing is deleted.

Afterward the contract MUST NOT accrue any period, **including periods before the cancellation that were never written**. Its unit MUST read
as available. It MUST NOT appear on the adjustment worklist or be offered for collection. It MUST stay readable, marked as cancelled, with its
reason. Persons and units it used MUST remain. Cancelling MUST be final (Decision 37), and the right data is loaded as a new contract.

A payment that can still be voided MUST block the cancellation, with a message naming the recibos to void first and, when only an Admin can
void them, saying so. A payment past the voiding
window MUST NOT block it: it stays with its recibos, and the summary MUST say that money is returned by hand (Decision 36).

#### Scenario: A contract with unpaid months is cancelled

- GIVEN a contract loaded for the wrong tenant, owing two months, nothing paid, 40 days later
- WHEN it is cancelled with a reason
- THEN its balance MUST be zero and the tenant MUST owe nothing
- AND every accrual already on the ledger MUST still be there, each with its `Correction`
- AND a month not yet written MUST stay unwritten, while the summary still counts it in the amount that stops being owed

#### Scenario: A contract already ended can still be cancelled

- GIVEN a contract ended as "Expiry", owing one month, later found to be a mistake
- WHEN it is cancelled with a reason
- THEN its reason MUST become "Cargado por error", and its balance MUST be zero

#### Scenario: Nothing accrues afterward

- GIVEN a cancelled contract with months never written
- WHEN its account is read a month later
- THEN no movement MUST be written

#### Scenario: The unit is freed

- GIVEN a unit under the cancelled contract
- WHEN a new contract names it
- THEN it MUST be accepted

#### Scenario: No reason, no cancellation

- GIVEN a contract with movements
- WHEN it is cancelled with an empty reason, or one made only of spaces
- THEN it MUST be refused, and nothing MUST be written

#### Scenario: A voidable payment blocks it

- GIVEN a contract with a payment made 3 days ago
- WHEN it is cancelled
- THEN it MUST be refused, naming the recibos to void

#### Scenario: A payment past the voiding window stays

- GIVEN a contract with a payment made 40 days ago and one unpaid month
- WHEN it is cancelled
- THEN the unpaid month MUST be reversed
- AND the payment and its recibos MUST be unchanged
- AND the summary MUST say the money is returned by hand

### Requirement: A Mistaken Notice or End Is Undone

Both roles MUST be able to undo a notice, returning the contract to `Active` with both notice dates empty, and undo an end, returning it to
the state it would otherwise hold, with its end date and reason empty. Each MUST ask for a written reason, kept with who did it and when, and
MUST be preceded by a summary.

Undoing an end MUST be refused when another `Active` or `PendingTermination` contract now covers one of its units, naming that contract, and
when it was cancelled by Requirement 23. Periods falling between the end and the undo MUST accrue as usual, with the summary naming them.

#### Scenario: A notice on the wrong contract is undone

- GIVEN a `PendingTermination` contract whose notice was a mistake
- WHEN it is undone with a reason
- THEN it MUST be `Active`, and both dates empty

#### Scenario: A mistaken end resumes charging

- GIVEN a contract ended by mistake on 5 October, undone on 20 November, due day 10
- WHEN its account is read
- THEN October and November MUST accrue

#### Scenario: A unit already let again blocks the undo

- GIVEN an ended contract whose unit now has another `Active` contract
- WHEN the end is undone
- THEN it MUST be refused, naming that contract

### Requirement: A Contract's Parties and Dates Hold Together

A contract MUST follow Decision 51.

#### Scenario: The tenant cannot guarantee their own contract

- GIVEN "Juan Pérez" as tenant
- WHEN he is also added as codeudor of the same contract
- THEN it MUST be refused beside the codeudores

#### Scenario: An end equal to the start is refused

- GIVEN a start and an end on 1 July 2026
- WHEN the contract is saved
- THEN it MUST be refused beside the end date

#### Scenario: An end past the legal ceiling is refused

- GIVEN a start on 1 July 2026 and an end on 1 July 2077
- WHEN the contract is saved
- THEN it MUST be refused, naming the 50-year ceiling

#### Scenario: A notice dated before the start is refused

- GIVEN a contract starting on 1 July 2026
- WHEN a notice dated 15 June 2026 is recorded
- THEN it MUST be refused

#### Scenario: A tenant with no email warns

- GIVEN a tenant whose person has a phone and no email
- WHEN the contract is saved
- THEN the form MUST warn that notices will not reach them, and write the contract once the operator confirms

## Tests

1. **Shares survive an adjustment.** A two-unit contract at 60/40 keeps those percentages after a confirmed adjustment, still summing to exactly 100%. This is the existing lease-contract invariant, and the rent-adjustment change is the first thing that exercises it for real.

2. **A contract defaults to a due day of 10.** Created without one specified, it reads 10.

   *(test 34 of the cuenta-corriente change.)*

3. **A contract can carry a different due day**, and mora on its periods is counted from that day
    rather than from the 10th.

   *(test 35 of the cuenta-corriente change.)*

4. **An impossible due day is refused.** Zero and 32 are both rejected.

   *(test 36 of the cuenta-corriente change.)*

5. **Existing contracts keep working.** After the migration adding the column, every pre-existing
    contract carries a due day of 10 and no other column on those rows changed.

   *(test 37 of the cuenta-corriente change.)*

6. **Two contracts with different due days produce different mora.** Equally overdue periods on a
    contract due the 5th and one due the 10th yield different day counts — the same proof as test
    18, now that the due day actually exists to differ.

   *(test 38 of the cuenta-corriente change.)*
7. Past-end contracts read `Active` and are flagged. (R6)
8. A complete creation writes contract, parties, share and empty account, and it appears at the desk, as an Empleado. (R7)
9. No tenant, no lessor or no unit: each refused, with no row left. (R7)
10. A forced failure in account creation leaves no contract row. (R7)
11. A second tenant is refused by raw SQL, as each role. (R7)
12. A start date not on the 1st is refused by the port; the domain still tolerates one for existing rules. (R7, F9)
13. A start in the current month is accepted, warning only once the first due date has passed. (R7)
14. A non-whole or non-positive canon is refused; shares not totalling 100% are refused; a typed amount converts with the residue rule. (R7)
15. A unit under `Active` is refused; under `PendingTermination` it warns with the date. (R7)
16. The rate suggestion comes from the lessor's most recent contract carrying one; empty warns; empty and 0% stay different. (R7)
17. An Admin creates a pre-existing contract, and reading its account writes nothing on or before the cutover. (R8)
18. The cutover's bounds are refused in the form as in the domain. (R8)
19. An Empleado with a start before the current month is stopped, and the form does not offer the cutover. (R8)
20. Each locked field is correctable before the first movement and refused after. (R9)
21. A corrected canon before any movement is what accrues. (R9)
22. The rate can be entered after movements, the desk then allows collection, and an issued recibo is unchanged. (R9)
23. A codeudor can be replaced after movements; the tenant cannot. (R9, Decision 33)
24. Notice moves to `PendingTermination`; a future notice date and a move-out before notice are refused. (R10)
25. Ending needs a reason and valid dates, is allowed with debt, shows the owed amount, and that debt stays collectable. (R10)
26. Nothing accrues after an end date. (R10)
27. Cancelling leaves balance zero, every movement unchanged with its `Correction`, the reason, who and when, at any age, with or without movements, as each role. Must prove nothing is deleted by raw SQL reads. (R23)
28. A cancelled contract accrues nothing afterward, including unwritten earlier periods. Must fail if the end date alone governs accrual. (R23)
29. A cancelled contract frees its unit, leaves the worklist, is not offered for collection, stays readable, and cannot be undone. (R23)
30. An empty reason is refused; the "Cargado por error" reason is accepted by the database CHECK. (R23)
31. A voidable payment blocks cancelling, naming its recibos; one past the window does not, and stays with its recibos. (R23)
32. A cancelled tenant's other contract is unaffected. (R23)
33. Undoing a notice returns to `Active` with both dates empty. (R24)
34. Undoing an end resumes accrual for the months between; refused when a unit is covered by another contract or when it was cancelled. (R24)
35. A codeudor can be removed, leaving a trace, and neither role holds DELETE afterward. (R9, Decision 33)
36. **An agreed new deal goes through.** A contract ended by "MutualAgreement" with debt, and a new one on the same unit from the first 1st the old one did not charge: the old debt stays collectable, no period is charged twice or skipped, and the old adjustment leaves the worklist. Ended before the month's due date, the new one starts on the 1st of that same month, and the end summary names the month. (Decision 39)
37. "Cargado por error" is not offered when ending a contract normally. (R10)
38. A contract already ended can be cancelled, its reason replaced and its balance zero. A blocked cancellation says when only an Admin can void. (R23)
39. A tenant added as codeudor of the same contract is refused; a lessor who is also the tenant is not. (R29, Decision 51)
40. An end equal to the start and an end past 50 years are refused; 50 years exactly passes. (R29)
41. A notice dated before the start is refused; on the start date it passes. (R29)
42. A fee plan amount with cents is refused. (R29, `lease-contract/spec.md:359`)
43. A tenant with no email warns and writes the contract on confirming. (R29)
