# Rent Adjustment Specification

## Purpose

`AdjustmentClause` records how a specific contract's canon is adjusted: which index or indices, how they combine, and at what interval. `RentAdjustment` is the append-only history of confirmed adjustments actually applied to a contract's canon. This capability computes and confirms; it does not bill, collect, or notify.

Domain vocabulary (Argentine terms): **canon** = the total monthly rent of a contract; **locador** = lessor/owner; **locatario** = tenant; **IPC** = Índice de Precios al Consumidor, INDEC's consumer price index (a dimensionless index number, currently in the thousands); **RIPTE** = Remuneración Imponible Promedio de los Trabajadores Estables, the average taxable wage published by the Ministry of Labour (an amount in pesos, currently over a million); **ICL** = Índice para Contratos de Locación, the BCRA lease index.

## Requirements

### Requirement: Per-Contract Adjustment Clause

Each `AdjustmentClause` MUST belong to exactly one contract and MUST hold 1..N index references, a combination rule (`Single` when there is exactly one index, `Average` when there are exactly two or more), an interval expressed in whole months, and a rounding rule. The interval MUST be read from the clause and MUST NOT be assumed to be six months for any contract that does not explicitly say so.

#### Scenario: IPC/RIPTE semiannual clause

- GIVEN a contract's lease states the canon is adjusted every six months by the average of IPC and RIPTE
- WHEN its `AdjustmentClause` is recorded
- THEN it MUST hold references to IPC and RIPTE, combination `Average`, and interval 6 months

#### Scenario: Single-index clause on another contract

- GIVEN a different contract's lease adjusts only by ICL, quarterly
- WHEN its `AdjustmentClause` is recorded
- THEN it MUST hold a reference to ICL alone, combination `Single`, and interval 3 months

### Requirement: Adjustment Clause Is Optional

A `Contract` MAY have no `AdjustmentClause` at all. A contract with no clause MUST be treated as a fixed-price lease: its canon MUST NOT be proposed for adjustment and MUST NOT appear on the due adjustment worklist.

#### Scenario: Fixed-price contract has no clause

- GIVEN a contract was signed at a fixed monthly rent with no adjustment language
- WHEN no `AdjustmentClause` is recorded for it
- THEN the contract MUST never appear on the due adjustment worklist
- AND its canon MUST only change through an explicit, manually recorded change

### Requirement: Coefficient Is the Average of Percentage Variations, Never of Raw Levels

For an `Average` clause, the coefficient MUST be computed as the average of the **percentage variations** of each referenced index over the adjustment period. The coefficient MUST NOT be computed by averaging the indices' raw published levels. IPC is a dimensionless index number and RIPTE is an amount in pesos; averaging their levels directly produces a value with no economic meaning, even though it does not raise an error.

#### Scenario: Semiannual IPC/RIPTE average, worked example

- GIVEN IPC rose 18% over the semester and RIPTE rose 12% over the same semester
- AND the contract's canon before the adjustment is $450,000
- WHEN the coefficient is computed for the clause's `Average` combination
- THEN the coefficient MUST equal the average of the two variations, 15%
- AND the proposed new canon MUST be $517,500

#### Scenario: Single-index clause needs no averaging

- GIVEN a clause references ICL alone with combination `Single`
- AND ICL rose 10% over the clause's interval
- WHEN the coefficient is computed
- THEN the coefficient MUST equal ICL's own variation, 10%, with no averaging step

### Requirement: Next Adjustment Date Is Derived

A contract's next adjustment due date MUST NOT be a free-standing stored field. It MUST be derived as the effective date of the contract's last confirmed `RentAdjustment` plus the clause's interval in months, or, when no adjustment has ever been confirmed, as the contract's `StartDate` plus the interval. Because rent is charged per whole month with no proration, a derived due date MUST fall on the first day of a monthly period.

#### Scenario: First due date before any adjustment

- GIVEN a contract started 2026-01-15 with a 6-month interval clause and no confirmed adjustments
- WHEN its next due date is derived
- THEN it MUST be 2026-07-01

#### Scenario: Due date after a confirmed adjustment

- GIVEN a contract's last confirmed adjustment took effect 2026-07-01 on a 6-month interval clause
- WHEN its next due date is derived
- THEN it MUST be 2027-01-01, independent of when the confirmation itself was recorded

### Requirement: Due Adjustment Worklist

The system MUST present a worklist of contracts whose derived next adjustment due date has arrived, each with its coefficient and proposed new canon pre-computed from currently available index values. A contract MUST leave the worklist only when its adjustment is confirmed, not merely because it was viewed.

#### Scenario: Contract appears once its due date arrives

- GIVEN a contract's next adjustment due date is today
- WHEN the worklist is opened
- THEN the contract MUST appear with its pre-computed coefficient and proposed canon

#### Scenario: Viewing does not resolve the worklist entry

- GIVEN a due contract appears on the worklist
- WHEN the operator opens and closes it without confirming
- THEN the contract MUST still appear on the worklist afterward

### Requirement: Missing Index Value Leaves the Adjustment Pending

When an adjustment falls due and a required index value is not yet available, the system MUST NOT invent a value, MUST NOT silently skip the period, and MUST NOT compute an average from a partial set of index values. The adjustment MUST stay due and pending, the contract's current canon MUST keep applying unchanged, and the contract MUST remain on the worklist.

#### Scenario: One of two indices missing blocks the average

- GIVEN a contract's clause averages IPC and RIPTE
- AND IPC's value for the due period has been published but RIPTE's has not
- WHEN the worklist is computed
- THEN the adjustment MUST remain pending with no proposed canon
- AND the contract's current canon MUST be unaffected

#### Scenario: Pending adjustment does not disappear

- GIVEN an adjustment is pending for a missing index value
- WHEN a following billing cycle runs before the value is entered
- THEN the contract MUST still be on the worklist and the previous canon MUST still apply

### Requirement: Operator Confirmation Preceded by a Summary

An adjustment MUST NOT change a contract's canon until an operator explicitly confirms it. Before confirmation, the system MUST present a summary showing the previous canon, the index values used and their periods, the computed coefficient, and the resulting new canon.

#### Scenario: Summary shown before confirmation

- GIVEN a due adjustment has a pre-computed coefficient of 15% and a proposed canon of $517,500 from a previous canon of $450,000
- WHEN the operator opens it to confirm
- THEN the system MUST display the previous canon, the IPC and RIPTE values and periods used, the 15% coefficient, and the $517,500 result before accepting confirmation

#### Scenario: No silent application

- GIVEN a due adjustment with a pre-computed proposal exists
- WHEN no operator has confirmed it
- THEN the contract's canon MUST remain unchanged

### Requirement: Whole-Peso Canon, Truncated, With No Commercial Rounding

The confirmed adjustment MUST set the canon to the computed amount **truncated to a whole peso**. The system MUST NOT charge centavos, and MUST NOT apply commercial rounding to a tidier figure (e.g. lifting $517,483 to $517,500).

Whole pesos is evidence, not preference. Every figure on the tenant's part of the agency's real receipt is a whole peso — alquiler 507,000; tasa municipal 28,900; recargo 91,260; neto 650,542.00 — and on the owner's part the honorarios line reads 47,860 where the exact arithmetic gives 47,860.80. Argentine cent coins no longer circulate, so a centavo names an amount nobody can hand over in cash.

**Confirmed by the agency owner on 2026-09-23.** This rule was previously an inference from that single honorarios line, flagged as needing confirmation. It has been confirmed, and the confirmation added a distinction worth keeping: the printed document truncates, and the agency then rounds the **physical cash** at the register. Those describe different moments and are both true. A decimal result does not bother them, because the difference is settled by hand when the money changes hands — exactly as it is today.

The owner additionally asked, as an optional nicety rather than a requirement, that the system offer a rounding option. That is additive and belongs to the collection change; `RoundingRule` already has room for a second member. Source: `openspec/domain/respuestas-del-dueno.md`.

#### Scenario: Computed amount truncated to a whole peso

- GIVEN a computed new canon of $517,483.73
- WHEN the adjustment is confirmed
- THEN the contract's canon MUST become exactly $517,483

#### Scenario: Truncation never rounds up

- GIVEN a computed new canon of $47,860.80
- WHEN the adjustment is confirmed
- THEN the stored canon MUST be $47,860, never $47,861

#### Scenario: No commercial rounding to a tidier figure

- GIVEN a computed new canon of $517,483
- WHEN the adjustment is confirmed
- THEN the canon MUST remain $517,483, and MUST NOT be lifted to $517,500 or any rounder number

### Requirement: Monetary Storage Uses Decimal, Never Floating Point

Every monetary column MUST be `numeric(14,2)` and every monetary computation MUST use `decimal` arithmetic, never `float` or `double`. Storage precision and the whole-peso charging rule are different things and coexist: the column can hold centavos, and the canon written into it simply never has any.

Intermediate values during a computation MAY carry more precision than two decimals; truncation to a whole peso happens once, at the point the canon is set.

#### Scenario: Intermediate precision is not lost mid-calculation

- GIVEN a coefficient of 1.15 applied to a canon of $450,000 across a two-index average whose variations carry several decimal digits
- WHEN the new canon is computed
- THEN the intermediate arithmetic MUST stay in `decimal`, and truncation to a whole peso MUST happen only when the result is assigned to the contract

### Requirement: The Pending Worklist Is Reminder-Ready

The due-adjustment worklist MUST be queryable in a form a reminder can consume without any knowledge of this capability's internals: for each contract whose adjustment is due, it MUST expose which index and which period the system is still missing.

A reminder can then say *"3 contracts are waiting for August's IPC"* rather than firing a blind calendar alert every month. It only speaks when there is genuinely something to do, and it names what. The data already exists as a consequence of the worklist requirement above; this requirement only fixes that it MUST be reachable from outside.

**Delivering that reminder is the notifications change, not this one.** This change owes the notifications change the query; it does not send anything, and it does not schedule anything. Delivery also depends on the open `scheduler-mechanism` decision, because a closed desktop application sends nothing.

Detecting that INDEC, BCRA or the Ministry of Labour *has* published a value is deliberately NOT specified here. Knowing a value was published requires reading the publishing source, and anything that can read it can read the number too — that is the automatic-retrieval change, not a cheaper halfway step.

#### Scenario: Worklist names the missing index and period

- GIVEN three contracts whose adjustment fell due and whose clauses reference IPC for period 2026-08
- AND that no IPC value for 2026-08 has been entered
- WHEN the pending worklist is queried
- THEN it MUST return those three contracts, each naming IPC and the period 2026-08 as missing

#### Scenario: Worklist is empty once the value arrives

- GIVEN the same three contracts, and the IPC value for 2026-08 subsequently entered
- WHEN the pending worklist is queried again
- THEN none of the three MUST appear as waiting on a missing value

### Requirement: A Late Adjustment Is Not Charged Retroactively

> Amended by gestion-de-alquileres (archived 2026-12-01): nothing is charged retroactively unless the operator chooses to charge the difference ("The Operator Chooses Whether to Charge the Difference", below).

When an adjustment is confirmed after its due date has already passed, the system MUST NOT generate retroactive charges for the months the previous canon was undercharged during the delay. The new canon MUST apply from the next billable period after confirmation onward, with the tenant notified of the new figure.

#### Scenario: Adjustment confirmed three months late

- GIVEN an adjustment fell due 2026-07-01 but was not confirmed until 2026-10-01
- WHEN it is confirmed
- THEN no charge MUST be generated for July, August, or September at the new canon
- AND the new canon MUST apply starting from the next billable period after 2026-10-01

#### Scenario: Correct canon still resumes going forward

- GIVEN the same late-confirmed adjustment from the prior scenario
- WHEN a billing cycle runs for the period after confirmation
- THEN it MUST use the new, corrected canon, not the stale previous one

### Requirement: Append-Only Adjustment History

Each confirmed `RentAdjustment` MUST be recorded as a new row holding the effective date, previous canon, new canon, coefficient, the index values used, and the confirming user (`ConfirmedBy`, nullable, to accommodate any row that predates this column with no truthful value to backfill). Confirmed adjustments MUST NOT be edited or deleted; the history MUST remain reproducible so that any past canon can be reconstructed without recomputation. Neither `inmobiliaria_admin` nor `inmobiliaria_empleado` MUST hold privileges sufficient to disable or bypass the append-only trigger; the only remaining path to alter or delete a confirmed row is a table-owner credential used for migrations — a developer path, not an operator path.

(Previously: recorded effective date, previous canon, new canon, coefficient, and index values used, with no confirming user, and named the trigger-disable gap as reachable by "anyone with the application's credential".)

#### Scenario: Confirmed adjustment records who confirmed it

- GIVEN an adjustment is confirmed by "maria" with previous canon $450,000, coefficient 15%, new canon $517,500
- WHEN it is recorded
- THEN the `RentAdjustment` row MUST store the effective date, $450,000, $517,500, 15%, the index values used, and `ConfirmedBy` equal to "maria"'s `AppUser` reference

#### Scenario: History still answers the canon for a past month

- GIVEN a contract has three confirmed adjustments over its lifetime, each naming who confirmed it
- WHEN the canon in force for a specific past month is requested
- THEN it MUST be answerable from the stored adjustment history alone

#### Scenario: The column is added nullable, with no backfill attempted

- GIVEN an existing `rent_adjustments` table already has confirmed rows with no `ConfirmedBy` value
- WHEN the migration adding `ConfirmedBy` runs
- THEN the column MUST be added as nullable
- AND no `UPDATE` MUST be attempted against any existing row — the append-only trigger would reject it, and the migration MUST NOT attempt what it cannot do

#### Scenario: Neither application role can disable the append-only trigger to force a backfill

- GIVEN a connection authenticated as either application role
- WHEN it attempts to disable the `rent_adjustments` trigger in order to backfill `ConfirmedBy` on an old row
- THEN PostgreSQL MUST refuse the attempt to disable the trigger

### Requirement: A Correction Produces a New Adjustment, Never a Rewrite

When a previously used index value is corrected after an adjustment was already confirmed with it, the system MUST NOT alter the confirmed `RentAdjustment` row. It MUST instead produce a new, separate correcting `RentAdjustment` that reflects the corrected value, appended to the history.

#### Scenario: Index correction after confirmation

- GIVEN a `RentAdjustment` was confirmed using an IPC value of 18% for a period
- AND that IPC value is later corrected to 17.5%
- WHEN the correction is applied
- THEN the original confirmed `RentAdjustment` row MUST remain unchanged
- AND a new correcting `RentAdjustment` MUST be appended reflecting the corrected coefficient

<!-- Added from gestion-de-alquileres (archived 2026-12-01). Decision, Requirement and Finding numbers, Test numbers and the R# tags
     inside these requirements refer to that change's spec: openspec/changes/archive/2026-12-01-gestion-de-alquileres/spec.md -->

### Requirement: A Clause Carries Its Window Offset and Can Be Corrected

A clause MUST hold, besides what `rent-adjustment/spec.md:13` lists, the number of months before the adjustment due date at which
its window ends (Decision 15). For due date D, interval N and offset K, the window MUST read from the month D − K − N to the month
D − K. A clause recorded before this change MUST behave with K = 1. The form MUST show the months the next due date will read.

Decision 32 governs when it can change. A correction MUST take effect on the next proposal, and MUST NOT touch a confirmed adjustment.

#### Scenario: Offset 1 reads as today

- GIVEN due date 1 July, interval 6 and offset 1
- WHEN the proposal is computed
- THEN it MUST read December and June

#### Scenario: Offset 0 reads up to the due month, as ICL needs

- GIVEN due date 1 July, interval 6 and offset 0
- WHEN the proposal is computed
- THEN it MUST read January and July

#### Scenario: Offset 2 reads two months back

- GIVEN due date 1 July, interval 6 and offset 2
- WHEN the proposal is computed
- THEN it MUST read November and May
- AND missing values MUST be named for those periods

#### Scenario: A clause cannot change after a confirmed adjustment

- GIVEN a contract with a confirmed adjustment
- WHEN its clause is corrected
- THEN it MUST be refused

### Requirement: The Worklist Leads to a Complete Summary

The worklist MUST list every `Active` or `PendingTermination` contract with a due adjustment (Decision 25), naming the missing index
and period when one is missing. The summary MUST show the previous canon, each index's base and end level with their periods, the
coefficient, the new canon, the adjustment due date, the applied-from period and, when one is due, the difference.

A contract two intervals behind MUST show its oldest adjustment; the next MUST appear once that is confirmed, priced from the new canon.

Confirmation MUST write the adjustment and set the canon in one transaction, and MUST record who confirmed. A second confirmation of
the same adjustment, including a concurrent one, MUST be refused with its own message and MUST change nothing. After confirming, the
screen MUST show the new figure and the first period it applies to, and MUST remind the operator to notify the tenant. Nothing is sent
(Decision P13).

#### Scenario: A summary carries its index values

- GIVEN a due adjustment averaging IPC and RIPTE
- WHEN it is opened
- THEN both indices' base and end levels and periods MUST be shown before confirming

#### Scenario: A contract under notice stays on the worklist

- GIVEN a `PendingTermination` contract whose adjustment is due
- WHEN the worklist is read
- THEN it MUST appear
- AND a contract that has `Ended` MUST NOT

#### Scenario: Two operators confirm at once

- GIVEN two operators with the same summary open
- WHEN both confirm
- THEN one MUST succeed
- AND the other MUST be refused, and the canon MUST reflect one adjustment only

#### Scenario: Two intervals behind, in order

- GIVEN canon 100,000, adjustments due January and July, both unconfirmed
- WHEN January is confirmed at 120,000
- THEN July MUST appear, with 120,000 as its previous canon

### Requirement: A Late Confirmation Keeps Two Dates

**Amends `rent-adjustment/spec.md:186`.** Each confirmed adjustment MUST record its adjustment due date and its applied-from period
(Decision 16). The due date alone MUST drive the next due date (Decision P5, `spec.md:59`). The applied-from period alone MUST drive
pricing: a period before it MUST be priced at the previous canon, **whether or not it is on the ledger yet** (Finding F2), and a period
from it onward at the new canon. When two adjustments share an applied-from period, the last confirmed MUST win.

A correction MUST behave the same way.

#### Scenario: Confirmed before the due day applies at once

- GIVEN due date 1 July, due day 10, and July not charged
- WHEN it is confirmed on 5 July
- THEN July MUST be its applied-from period, and it MUST NOT be late

#### Scenario: Confirmed on the due day applies next month

- GIVEN due date 1 July, due day 10, and July not charged
- WHEN it is confirmed on 10 July
- THEN August MUST be its applied-from period, because the tenant may already be paying that day

#### Scenario: Confirmed after the due day applies next month

- GIVEN due date 1 July and due day 10
- WHEN it is confirmed on 12 July
- THEN August MUST be its applied-from period

#### Scenario: A period paid early pushes it forward

- GIVEN due date 1 July, due day 10, and July paid early on 3 July
- WHEN it is confirmed on 5 July
- THEN August MUST be its applied-from period

#### Scenario: Unwritten months are not re-priced

- GIVEN canon 500,000, due date 1 July, and no period written since June
- WHEN it is confirmed at 575,000 on 12 October and the account is then read
- THEN July, August, September and October MUST accrue 500,000
- AND November MUST accrue 575,000

#### Scenario: The calendar does not move

- GIVEN a 6-month clause, due date 1 July, confirmed on 12 October
- WHEN the next due date is derived
- THEN it MUST be 1 January

### Requirement: The Operator Chooses Whether to Charge the Difference

**Amends `rent-adjustment/spec.md:186`.** When Decision 17 yields a positive amount, the summary MUST show the amount, the months it
covers and a choice defaulting to **no**. Choosing no MUST write no charge. Choosing yes MUST write one charge in the same transaction as the adjustment (Decision 19). The choice MUST NOT be offered
again for that adjustment, and MUST be recorded and shown in the history.

The charge MUST carry no recargo and MUST NOT raise the recargo of the period it attaches to (Decision 18, Finding F3).

**Worked example.** Canon 500,000; adjustment due 1 July; new canon 575,000; due day 10; confirmed 12 October. Applied-from is
November. July, August, September and October were charged at the old canon. The difference is 75,000 × 4 = **300,000**, payable with
November: 575,000 + 300,000 = 875,000 if paid by its due date. If November is paid 10 days late, recargo is computed on 575,000 only.

#### Scenario: The default charges nothing

- GIVEN the worked example, with the choice left at no
- WHEN it is confirmed
- THEN no charge MUST exist
- AND the canon MUST be 575,000

#### Scenario: Choosing yes writes one charge

- GIVEN the worked example
- WHEN yes is chosen and it is confirmed
- THEN one charge of 300,000 MUST be attached to November

#### Scenario: Unpaid months count too

- GIVEN the worked example, with July and August paid and September and October unpaid
- WHEN the difference is computed
- THEN it MUST still be 300,000
- AND September and October MUST still owe their old amounts

#### Scenario: Recargo ignores the charge

- GIVEN the charge attached to November, paid 10 days late
- WHEN the amount owed is read
- THEN recargo MUST be computed on 575,000, not on 875,000

#### Scenario: Not late, no question

- GIVEN an adjustment confirmed before its month's due day
- WHEN the summary is shown
- THEN no difference and no choice MUST be shown

#### Scenario: An index that fell is not offered

- GIVEN a new canon lower than the previous one, confirmed late
- WHEN the summary is shown
- THEN no charge MUST be offered

#### Scenario: Opening-balance months are excluded

- GIVEN a late adjustment whose months include one carried by an `OpeningBalance` and one on or before the cutover
- WHEN the difference is computed
- THEN neither MUST count

#### Scenario: Two late steps do not double count

- GIVEN canon 100,000, adjustments due January (120,000) and July (150,000), both confirmed in August, with due day 10, after August's due day
- WHEN each difference is computed
- THEN January's MUST be 20,000 × 8 months (January to August)
- AND July's MUST be 30,000 × 2 months (July and August)

### Requirement: A Pre-Existing Contract's Calendar Starts After Its Cutover

For a contract with a cutover date and no confirmed adjustment, the next due date MUST be the first date of the form start + k × interval
that is after the cutover date (Decision 24). The canon typed on creation MUST be taken as the one in force. Nothing new MUST be stored.
A contract with no cutover date MUST derive as `rent-adjustment/spec.md:59` says.

#### Scenario: History is not demanded

- GIVEN a contract starting 1 September 2024, 6-month clause, cutover 5 November 2026
- WHEN its next due date is derived
- THEN it MUST be 1 March 2027
- AND it MUST NOT appear on the worklist before then

### Requirement: A Correction Is Reached From a Corrected Index or From the History

Correcting an index level MUST NOT change any confirmed adjustment or any canon by itself. The screen MUST list contracts whose
adjustment copy used that index and period with the old level. From there, or from the contract's history with no index having changed
(Decision 38), the operator MUST be able to open a correction of the contract's latest adjustment, with a summary and confirmation like
any other. It MUST append a new adjustment naming the one it corrects
(`rent-adjustment/spec.md:236`), keep its due date, and take its applied-from period by Decision 16. A used level on any adjustment other
than the latest MUST be listed and refused with its own message (Decision 26).

If the corrected adjustment charged a difference and its period is unpaid, the correction MUST reverse it with a `Correction` movement in
the same transaction, and MUST offer the choice again on the corrected figures. If it is paid, the summary MUST say it stays and must be
settled by hand, and MUST NOT offer a new charge (Decision 27). A difference offered and declined is final for that adjustment, as Requirement 16 says: no
correction offers it again, whatever its figures (decided by Tomás on 2026-11-10, after the S11 verifier found the formula above would).

The corrected difference MUST be computed as if the original had carried the corrected canon, in two parts: (corrected canon − the original's
previous canon) × the periods from its month up to the original's applied-from period, plus (corrected canon − the original's new canon) × the
periods from there up to the correction's applied-from period. Decision 21 applies to the total.

#### Scenario: Correcting an index changes no rent by itself

- GIVEN a confirmed adjustment that used IPC of 9,440
- WHEN IPC is corrected to 9,400
- THEN the adjustment and the canon MUST be unchanged
- AND the contract MUST be listed as affected

#### Scenario: A correction is appended

- GIVEN that listed contract
- WHEN the correction is confirmed
- THEN the original row MUST be unchanged
- AND a new row MUST name it, with the corrected coefficient

#### Scenario: An unpaid difference is reversed

- GIVEN the adjustment charged 300,000, unpaid
- WHEN a correction is confirmed choosing no
- THEN a `Correction` of -300,000 MUST name the charge
- AND the charge MUST remain on the ledger, unchanged

#### Scenario: A mistaken yes is taken back from the history

- GIVEN an adjustment confirmed with yes by mistake, its 300,000 unpaid, and no index changed
- WHEN a correction with the same figures is confirmed choosing no
- THEN the charge MUST be reversed, and the canon MUST be unchanged

#### Scenario: The corrected difference counts both stretches

- GIVEN the worked example with yes unpaid, and November and December already charged at 575,000
- WHEN a correction to 580,000 is confirmed on 5 January, applying from January
- THEN the old 300,000 MUST be reversed
- AND the difference offered MUST be 80,000 × 4 + 5,000 × 2 = 330,000, attached to January

#### Scenario: A paid difference is not touched

- GIVEN the adjustment charged 300,000, paid
- WHEN a correction is confirmed
- THEN the summary MUST say it must be settled by hand
- AND no movement for it MUST be written

## Tests

Derived from the requirements above, not generic CRUD coverage. Each names the requirement it proves. Integration tests require a real Postgres (`postgres:17.6` via Testcontainers); constraints and triggers cannot be validated against a fake.

1. **Averaging variations, not levels.** IPC rises from 8,000 to 9,440 (+18%) and RIPTE from 1,200,000 to 1,344,000 (+12%) over the period; the coefficient MUST be 15%, and a canon of 450,000 MUST become 517,500. A test that would pass when averaging raw levels MUST fail.
2. **Single-index clause skips averaging.** An ICL-only clause yields ICL's own variation, with no averaging step.
3. **Truncation to a whole peso.** A computed 517,483.73 stores 517,483.
4. **Truncation never rounds up.** A computed 47,860.80 stores 47,860, never 47,861. This is the exact figure observed on the agency's real owner receipt.
5. **No commercial rounding.** A computed 517,483 stays 517,483 and is never lifted to 517,500.
6. **Decimal, never float.** Monetary columns are `numeric(14,2)`; a computation carrying several decimal digits truncates once, at assignment, not progressively.
7. **Missing index leaves the adjustment pending.** With no value entered, the adjustment stays due, the previous canon keeps applying, and no value is invented.
8. **A partial index set is never averaged.** With IPC present and RIPTE absent for the period, the system MUST NOT compute a coefficient from the one value it has.
9. **Worklist names the missing index and period.** Three contracts awaiting IPC 2026-08 are returned, each naming that index and period.
10. **Worklist clears once the value arrives.** After IPC 2026-08 is entered, none of the three appears as waiting.
11. **Late adjustment charges nothing retroactively.** An adjustment confirmed two periods late generates no charge for the periods that were undercharged. (Partial coverage in this change: no billing exists yet; current-account change must re-assert.)
12. **Late adjustment does resume the correct canon.** The same adjustment sets the canon from the next billable period onward. (Partial coverage in this change: no billing exists yet; current-account change must re-assert.)
13. **Adjustment history is append-only.** A confirmed adjustment cannot be updated or deleted; enforced at the database level, proven by a raw SQL attempt, not only through the service.
14. **A corrected index value produces a new adjustment.** Correcting a value already used by a confirmed adjustment leaves that adjustment intact and records a new correcting one.
15. **Index supersession resolves.** An index discontinued after a period resolves to its named successor for later periods.
16. **A contract with no adjustment clause never becomes due.** It never appears on the worklist.
32. **`ConfirmedBy` is added nullable with no backfill.** The migration adding the column to `rent_adjustments` succeeds without issuing any `UPDATE` against existing rows.
33. **A newly confirmed `RentAdjustment` records `ConfirmedBy`.** Confirming an adjustment as a given user stores that user's reference on the new row.
34. **The append-only trigger still rejects every update and delete after this change.** Re-run against the modified schema: a confirmed row cannot be altered or removed by either application role.
35. Offset 1 reads what the query reads today, and existing clauses behave as offset 1. (R13)
36. Offset 0, 2 and 3 read the right periods and name the right missing ones; 4 is refused; consecutive adjustments of a clause leave no month skipped or counted twice. (R13)
37. An average with one index missing at any offset stays pending, with no proposal. (R13, `rent-adjustment/spec.md:91`)
38. A clause can be attached or corrected after movements, and is refused after a confirmed adjustment. (R13, Decision 32)
39. The summary carries base and end levels, periods, coefficient, due date and applied-from. (R14)
40. `PendingTermination` is listed, `Ended` is not, and the desk warns on the former. (R14)
41. Two intervals behind: the oldest shows, then the next, priced from the new canon. (R14)
42. A double and a concurrent confirmation: one wins and the canon moves once. (R14)
43. Confirmation records who confirmed, and shows the figure, first period and notice reminder. (R14)
44. Applied-from: before the due day, on it, after it, and with the period paid early. (R15)
45. **Unwritten months at the old canon.** With no period written, a late confirmation leaves every period before applied-from at the old canon, proven month by month. Must fail on today's `CanonFor`. (R15, F2)
46. Written months are unchanged by a late confirmation. (R15, `contract-account/spec.md:188`)
47. The calendar does not move: the next due date comes from the due date. (R15)
48. Two adjustments on one applied-from period: the last confirmed prices it. (R15)
49. Default no writes no charge. (R16)
50. Yes writes one charge in the adjustment's transaction; a forced failure leaves neither. (R16)
51. The worked example gives 300,000, with July and August paid or not. (R16)
52. Recargo on a late period ignores the charge, on projection and when charged. Must fail if the kind joins `PeriodNet`'s base. (R16, F3)
53. No difference and no choice when not late, or when the new canon is lower. (R16)
54. Opening-balance months and months on or before the cutover do not count. (R16)
55. Two late steps give 20,000 × 8 and 30,000 × 2. (R16)
56. A pre-existing contract's next due date is the first step after its cutover; it is not listed before. Without a cutover, today's derivation holds. (R17)
57. Correcting an index changes no adjustment and no canon, and lists the affected contracts by index and period. (R18)
58. A correction appends, names the original, keeps the due date, and takes its own applied-from. (R18)
59. A correction of a non-latest adjustment is refused with its own message. (R18)
60. An unpaid difference is reversed by a `Correction` naming it; a paid one writes no movement and the summary says so; the same figures from the history take back a mistaken yes. (R18)
61. The corrected difference gives 330,000 in the spec's example; a paid one offers no new charge. (R18)
