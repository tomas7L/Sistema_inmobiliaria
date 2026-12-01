# Unit Registry Specification

## Purpose

A `Unit` is the leasable physical asset — a property or a **cochera** (parking space) — classified
by `UnitType`. It holds address and physical identity only. Nothing tenancy-related (tenant,
price, dates, availability) is stored on it.

## Requirements

### Requirement: Unit Is Physical Asset Only

The system MUST store on `Unit` only address, physical identity, and `UnitType`. It MUST NOT
store any tenancy-derived field (current tenant, contract dates, price/canon, or an availability
flag).

#### Scenario: Unit record has no availability column

- GIVEN a `Unit` record
- WHEN its schema/fields are inspected
- THEN no stored availability field MUST exist
- AND no tenant or contract reference MUST exist on the `Unit` itself

### Requirement: UnitType Classification

The system MUST classify every `Unit` by a `UnitType` of either Property or Parking space
(**cochera**), without requiring separate top-level entities per type.

#### Scenario: Create a property unit

- GIVEN a new leasable asset is a house or apartment
- WHEN it is registered
- THEN it MUST be stored as a `Unit` with `UnitType = Property`

#### Scenario: Create a cochera unit

- GIVEN a new leasable asset is a parking space
- WHEN it is registered
- THEN it MUST be stored as a `Unit` with `UnitType = ParkingSpace`

### Requirement: Availability Is Derived, Never Stored

A `Unit` MUST be considered available when, and only when, no `Contract` in `Active` or
`PendingTermination` state covers it. Availability MUST NOT be persisted as a column on `Unit`
or anywhere else.

#### Scenario: Unit becomes available when its contract ends

- GIVEN a `Unit` is covered by a `Contract` in `Active` state
- WHEN that `Contract` transitions to `Ended`
- THEN the `Unit` MUST be computed as available
- AND no field on the `Unit` row MUST be written as part of that transition

#### Scenario: Unit under an active contract is not available

- GIVEN a `Unit` is covered by a `Contract` in `Active` or `PendingTermination` state
- WHEN its availability is computed
- THEN the `Unit` MUST be reported as not available

#### Scenario: Unit with prior ended contract is available

- GIVEN a `Unit` previously had a `Contract` that is now `Ended`
- AND no other `Contract` in `Active` or `PendingTermination` state covers it
- WHEN its availability is computed
- THEN the `Unit` MUST be reported as available

<!-- Added from gestion-de-alquileres (archived 2026-12-01). Decision, Requirement and Finding numbers, Test numbers and the R# tags
     inside these requirements refer to that change's spec: openspec/changes/archive/2026-12-01-gestion-de-alquileres/spec.md -->

### Requirement: Units Are Listed With Derived Availability

Both roles MUST be able to list units with address, type and availability. Availability MUST be computed on read as
`unit-registry/spec.md:43` defines it, and MUST NOT be stored.

#### Scenario: Availability follows the contract

- GIVEN a unit covered by an `Active` contract
- WHEN that contract is ended and the list is read again
- THEN the unit MUST show as available
- AND no unit row MUST have been written

### Requirement: A Unit Is Created and Edited

Both roles MUST be able to create a property or a parking space with the required address (`Address.cs:26-30`) and to correct its
address. Its type MUST NOT change after creation. An identical existing address MUST warn and MUST NOT refuse.

#### Scenario: An identical address warns

- GIVEN a unit at Alem 1258, floor 2, apartment B
- WHEN another is entered with the same address
- THEN a warning MUST name the existing unit
- AND the operator MUST be able to proceed

### Requirement: A Property's Address Is Chosen and Bounded

The province MUST be chosen from the fixed list of Decision 49, with Santa Fe preselected, and MUST NOT be typed. Floor and apartment MUST
stay free text within Decision 48's lengths. The postal code MUST take one of Decision 49's two forms, and a CPA's letter MUST be the
province's.

#### Scenario: The province cannot be typed

- GIVEN the property form
- WHEN it opens
- THEN the province MUST read "Santa Fe", and every other choice MUST be one of the 24 jurisdictions

#### Scenario: Floor and apartment as the agency writes them

- GIVEN the floor "PB" and the apartment "Local 3"
- WHEN the property is saved
- THEN both MUST be written as typed

#### Scenario: A property with no street number

- GIVEN the number "S/N"
- WHEN the property is saved
- THEN it MUST be written

#### Scenario: A postal code that is not one

- GIVEN the postal code "23" in Santa Fe, or the CPA "X5000ABC", which is Córdoba's
- WHEN the property is saved
- THEN it MUST be refused beside the postal code, each with its own text

## Tests

1. Availability derives from `Active` and `PendingTermination`, and no unit row is written when a contract ends. (R4)
2. A unit's type cannot change; an identical address warns without refusing. (R5)
3. The province offers exactly the 24 jurisdictions, Santa Fe first chosen, and the port refuses any other value. (R28, Decision 49)
4. "PB", "Local 3" and "S/N" are written as typed. (R28)
5. "2322" and "S2324XAA" pass in Santa Fe; "23", "23222" and "abcd" are refused as malformed, and "X5000ABC" as another
     province's, by the form and the port. (R28, Decision 49)
