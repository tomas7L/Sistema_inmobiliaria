# Economic Index Specification

## Purpose

`EconomicIndex` is the catalog of named indices (IPC, RIPTE, ICL, ...) a contract's adjustment clause can reference, and `IndexValue` is a published value for that index in a given period. This capability stores index data; it does not compute any contract's coefficient.

Domain vocabulary (Argentine terms): **IPC** = Índice de Precios al Consumidor, INDEC's consumer price index (a dimensionless index number, currently in the thousands); **RIPTE** = Remuneración Imponible Promedio de los Trabajadores Estables, the average taxable wage published by the Ministry of Labour (an amount in pesos, currently over a million); **ICL** = Índice para Contratos de Locación, the BCRA lease index.

## Requirements

### Requirement: Index Identity

The system MUST identify each `EconomicIndex` by a stable name (e.g. "IPC", "RIPTE", "ICL") and MUST reject creating two active indices with the same name.

#### Scenario: IPC and RIPTE coexist as distinct indices

- GIVEN no index named "IPC" exists yet
- WHEN "IPC" and "RIPTE" are each registered as an `EconomicIndex`
- THEN both MUST be stored as distinct, independently referenceable indices

### Requirement: Published Value Stored Per Period

Each `IndexValue` MUST record the `EconomicIndex` it belongs to, the period it was published for, and the published level. The system MUST reject a second value for the same index and period.

#### Scenario: One value per index per period

- GIVEN IPC already has a published value for period 2026-06
- WHEN a second value is entered for IPC, period 2026-06
- THEN the system MUST reject it as a duplicate for that index and period

#### Scenario: Same period, different indices

- GIVEN IPC has a published value for period 2026-06
- WHEN RIPTE is given a published value for the same period 2026-06
- THEN both MUST be accepted as independent rows

### Requirement: Manual Entry Is How the Table Is Filled

Index values MUST be entered manually by an operator. Automatic retrieval from any publishing source MUST NOT be required for this capability to function; automatic retrieval is a later, separate change and, if added, MUST fill the same `IndexValue` table rather than a parallel one.

#### Scenario: Operator enters a published value

- GIVEN IPC's value for period 2026-08 was just published by INDEC
- WHEN the operator types that level and period into the system
- THEN the value MUST be stored and immediately available to any clause referencing IPC

### Requirement: Discontinuation Names a Successor

An `EconomicIndex` MUST support being marked discontinued from a given period, and MUST optionally name a successor `EconomicIndex` of similar characteristics. Discontinuing an index MUST NOT delete or alter its previously published values.

#### Scenario: An index is discontinued with a successor

- GIVEN RIPTE has published values through period 2027-03
- WHEN RIPTE is marked discontinued from period 2027-04 with a named successor index
- THEN RIPTE's existing published values MUST remain stored and readable unchanged
- AND RIPTE MUST be flagged discontinued from 2027-04 onward

#### Scenario: Discontinued index without a successor yet

- GIVEN an index is marked discontinued
- WHEN no successor has been named
- THEN the discontinuation MUST still be accepted, leaving successor resolution to fail explicitly rather than silently, for any period after the discontinuation

### Requirement: Successor Resolution for Later Periods

Resolving an index for a period at or after its discontinuation date MUST follow its successor chain until it finds an index that is active for that period, or MUST report that no value can be resolved if the chain ends without one.

#### Scenario: Resolution follows one successor hop

- GIVEN Index A is discontinued from 2027-01 naming Index B as successor
- AND Index B is active and has a published value for period 2027-02
- WHEN a clause referencing Index A is resolved for period 2027-02
- THEN the system MUST resolve it through Index B's published value

#### Scenario: Resolution before discontinuation uses the original index

- GIVEN Index A is discontinued from 2027-01 naming Index B as successor
- WHEN a clause referencing Index A is resolved for period 2026-11, before the discontinuation date
- THEN the system MUST use Index A's own published value for that period, not Index B's

<!-- Added from gestion-de-alquileres (archived 2026-12-01). Decision, Requirement and Finding numbers, Test numbers and the R# tags
     inside these requirements refer to that change's spec: openspec/changes/archive/2026-12-01-gestion-de-alquileres/spec.md -->

### Requirement: The Catalog Is Seeded

A migration MUST ensure IPC, RIPTE and ICL exist, and MUST NOT fail or duplicate when one already exists under that name, as on the
test database.

#### Scenario: A fresh database can record a clause

- GIVEN a database with all migrations applied
- WHEN the index list is read
- THEN IPC, RIPTE and ICL MUST exist

#### Scenario: An existing row survives

- GIVEN a database already holding "ICL"
- WHEN the migration runs
- THEN it MUST succeed, with exactly one "ICL" whose values are untouched

### Requirement: Monthly Values Are Typed and Corrected

Both roles MUST be able to type a published level for an index and period, and correct one. The form MUST state each index's scale
and source, MUST say the level is the one published for exactly that period (Decision 22), and MUST accept Argentine number format
(`1.915.878,76`). It MUST refuse a level that is not positive, a period in a future month and a duplicate of index and period, the
last offering to correct the existing value. A level far from the nearest earlier value MUST warn, and MUST need a second confirmation
(Decision 23).

Correcting MUST show the old and new level, and MUST list the confirmed adjustments that used it (Requirement 18).

Every change to a stored level MUST leave a record of who made it, when, the previous level and the new level (Decision 42). The
database MUST write that record itself, and nobody MUST be able to change or delete one. The form MUST show the corrections of the
value being corrected.

#### Scenario: RIPTE takes a peso amount

- GIVEN RIPTE for June 2026
- WHEN "1.915.878,76" is typed
- THEN the stored level MUST be 1915878.76

#### Scenario: An extra zero is caught

- GIVEN IPC's previous level is 9,000
- WHEN 90,000 is typed for the next period
- THEN a warning MUST appear
- AND nothing MUST be stored until the operator confirms again

#### Scenario: A correction leaves its record

- GIVEN August's IPC stored at 9,440
- WHEN an Empleado corrects it to 9,400
- THEN a record MUST name that Empleado, the moment, 9,440 and 9,400
- AND neither role MUST be able to change or delete that record

#### Scenario: Saving the same level records nothing

- GIVEN August's IPC stored at 9,440
- WHEN it is saved again at 9,440
- THEN no record MUST be written

#### Scenario: A typed value reaches the worklist

- GIVEN a contract due and waiting for August's IPC
- WHEN August's IPC is typed and the worklist read again
- THEN the contract MUST no longer name it as missing

### Requirement: ICL and IPC Can Be Brought From Their Official Source

Both roles MUST be able to press a button that asks the official source of ICL or IPC (Finding F11) for the values the worklist is missing, or for
a month the operator names. For ICL, the value MUST be that of the 1st of the month (Decision 41). The screen MUST show each value found and
its month, and MUST store nothing until the operator confirms, under the checks of Requirement 12.

A stored level MUST NOT be overwritten. If the source differs from it, the screen MUST show both and point to the correction of Requirement 12.

Each of these MUST show its own message, and leave manual entry available: no connection, the source failing or changing its format, and the
month not being published there yet. The last one MUST say the value may already exist at INDEC, and MUST NOT read as an error. A slow source MUST
NOT freeze the application. Nothing MUST be requested except on that button, and the request MUST carry no client data.

RIPTE MUST stay typed. A source's figure MUST NOT be trusted beyond its format: a response with a non-positive level or the wrong month MUST be
refused as a source failure.

#### Scenario: ICL is brought and confirmed

- GIVEN a contract due 1 July, on ICL at offset 0, with no value for July
- WHEN the button is pressed
- THEN the source's value for 1 July MUST be shown
- AND it MUST be stored only after the operator confirms

#### Scenario: The source is down

- GIVEN no connection to the source
- WHEN the button is pressed
- THEN a message MUST say it could not be reached and that the value can be typed
- AND the application MUST keep working

#### Scenario: The month is not there yet

- GIVEN IPC of September, which the source does not hold yet
- WHEN the button is pressed
- THEN a message MUST say so, and that it can be typed from INDEC

#### Scenario: A stored level is not overwritten

- GIVEN a stored level that differs from the source's
- WHEN the button is pressed
- THEN both MUST be shown, and the stored one MUST be unchanged

### Requirement: An Index Period Can Exist

Typed index values MUST follow Decision 53.

#### Scenario: A mistyped year is refused

- GIVEN the period "201" for IPC
- WHEN the value is saved
- THEN it MUST be refused beside the period

#### Scenario: This month's IPC is not out yet

- GIVEN today in November 2026
- WHEN an IPC or RIPTE value for November 2026 is saved
- THEN it MUST be refused, saying it is not published yet
- AND an ICL value for November 2026 MUST be accepted

## Tests

1. **Index identity unique within active indices.** Two active indices cannot share a name; a discontin

ued index can be succeeded by a new index with its former name.
2. **Published value per period enforced.** Duplicate (index, period) rejected.
3. **Successor resolution single hop.** An index discontinued from a period resolves to its successor for later periods.
4. **Successor resolution does not apply before discontinuation.** Before the discontinuation date, the original index is used.
5. **Manual entry is the sole storage method.** Automatic retrieval is not part of this capability; if added later, it fills the same table.
6. The migration leaves exactly one IPC, RIPTE and ICL on an empty database and on one already holding "ICL". (R11)
7. Argentine number format parses exactly, and RIPTE over a million is stored without loss. (R12)
8. A non-positive level, a future month and a duplicate are each refused. (R12)
9. A far level warns and stores nothing until confirmed again. (R12)
10. A typed value clears that contract's missing-index entry. (R12)
11. ICL's value is that of the 1st, for the missing month and for a named one; nothing is stored before confirming. (R25)
12. A confirmed value goes through the same checks and the same table as a typed one, and clears the worklist. (R25)
13. No connection, a server failure, a timeout and a changed format: each gives its own message, none crashes, and manual entry still works. (R25)
14. A month not there yet says so, and is not an error. (R25)
15. A response with a non-positive level or the wrong month is refused as a source failure. (R25)
16. A stored level is never overwritten, and a differing one shows both. (R25)
17. RIPTE offers no button, and nothing is requested except when the button is pressed. (R25)
18. Correcting a level as a real Admin and as a real Empleado records who, when, the previous and the new level; saving the same level records nothing. (R12)
19. Neither role can update or delete a correction record, and an insert cannot choose its author. (R12)
20. A year before 2000 or after the current one is refused; IPC and RIPTE refuse the current month and later, and ICL takes the
     current month. (R30, Decision 53)
