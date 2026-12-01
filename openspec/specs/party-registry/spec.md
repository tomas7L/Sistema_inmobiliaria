# Party Registry Specification

## Purpose

A `Party` is one identity record per natural person, independent of any role (lessor/**locador**,
tenant/**locatario**, co-debtor/**codeudor**) they hold on any contract. DNI (national ID number)
and CUIL (tax ID) are natural keys. No role, contract, or commercial data is stored here.

## Requirements

### Requirement: Single Party Identity Per Person

The system MUST represent each natural person as exactly one `Party` record, regardless of how
many roles or contracts that person is associated with.

#### Scenario: Same person as owner and later tenant

- GIVEN a person already exists as a `Party` because they are a lessor on Contract A
- WHEN that same person becomes a tenant on Contract B
- THEN the system MUST reuse the existing `Party` record
- AND MUST NOT create a second `Party` for the same person

#### Scenario: Condominio does not duplicate identity

- GIVEN two owners jointly lease one unit (e.g. "VICO LESLIE" and "VICO ALEJANDRA")
- WHEN both are recorded as lessors on the same contract
- THEN each MUST exist as its own single `Party` record
- AND role assignment is external to `Party` (see `lease-contract`)

### Requirement: Natural Key Uniqueness

> Resolved by gestion-de-alquileres (archived 2026-12-01): the note below on an absent DNI or CUIL is settled; both may be absent, with a warning ("A Person Is Created With Checked Identifiers", below).

The system MUST NOT allow two `Party` records to share the same DNI value when both are present,
nor the same CUIL value when both are present.

#### Scenario: Duplicate DNI rejected

- GIVEN a `Party` already exists with a given DNI
- WHEN a new `Party` is created with that same DNI
- THEN the system MUST reject the creation

#### Scenario: Duplicate CUIL rejected

- GIVEN a `Party` already exists with a given CUIL
- WHEN a new `Party` is created with that same CUIL
- THEN the system MUST reject the creation

Note (not resolved here): whether DNI or CUIL may be absent — e.g. a foreign tenant without an
Argentine DNI — is unsettled and flagged as a risk, not decided by this requirement.

### Requirement: Role-Agnostic Storage

`Party` MUST NOT store role-specific or contract-specific data (role, contract reference,
honorarios rate, canon). All such data belongs to `ContractParty` or `Contract` (see
`lease-contract`).

#### Scenario: Querying identity returns no role data

- GIVEN a `Party` record
- WHEN it is read independent of any contract
- THEN it MUST expose only person-identity fields (name, DNI, CUIL, contact, domicile)
- AND MUST NOT expose any role or contract attribute

<!-- Added from gestion-de-alquileres (archived 2026-12-01). Decision, Requirement and Finding numbers, Test numbers and the R# tags
     inside these requirements refer to that change's spec: openspec/changes/archive/2026-12-01-gestion-de-alquileres/spec.md -->

### Requirement: Persons Are Listed and Found

Both roles MUST be able to list persons and search them by name, DNI or CUIL. A name search MUST ignore case and accents and MUST
match part of a name. A search by DNI or CUIL MUST ignore dots and dashes. The contract form MUST use this same search, so an
existing person is reused rather than duplicated (`party-registry/spec.md:13`). Each listed person MUST show the roles they hold on contracts
in force, `Active` or `PendingTermination`, and the list MUST be filterable by role. A person removed from a contract no longer holds the role there.

#### Scenario: Accents and case do not hide a person

- GIVEN a person named "Núñez, María"
- WHEN an operator searches "nunez"
- THEN that person MUST be found

#### Scenario: A formatted DNI finds its person

- GIVEN a person with DNI 30123456
- WHEN an operator searches "30.123.456"
- THEN that person MUST be found

### Requirement: A Person Is Created With Checked Identifiers

Creating a person MUST require first and last name, and MUST check identifiers per Decision 28. A duplicate DNI or CUIL MUST be
refused with a message naming the existing person, and MUST offer to use that person. Refusals MUST use their own operator text.

#### Scenario: A duplicate DNI names who holds it

- GIVEN "Juan Pérez" holds DNI 30123456
- WHEN a person is created with DNI "30.123.456"
- THEN it MUST be refused, naming Juan Pérez
- AND no person MUST be created

#### Scenario: A CUIL with a wrong check digit is refused

- GIVEN a CUIL whose last digit does not match its check digit
- WHEN it is entered
- THEN it MUST be refused with its own message

#### Scenario: Neither identifier warns and is accepted

- GIVEN a foreign tenant with no DNI and no CUIL
- WHEN the person is created
- THEN a warning MUST say that duplicates of this person cannot be detected
- AND the person MUST be created after the operator accepts

### Requirement: A Person Is Corrected

Both roles MUST be able to correct name, DNI, CUIL and contact data. Correcting name, DNI or CUIL MUST show old and new values and
ask for confirmation. Identifier checks of Requirement 2 apply. An issued recibo MUST keep the name it printed (Decision 29).
The confirmation and the notice after saving MUST also say that those payments are found in Cobros recientes by the
name they printed (`busqueda-de-cobros-por-inquilino` Requirement 5, archived 2026-11-30).

#### Scenario: A corrected name leaves an issued recibo alone

- GIVEN a tenant with an issued recibo printed as "Perez Juan"
- WHEN the name is corrected to "Pérez, Juan Carlos"
- THEN the contract MUST show the new name
- AND the issued recibo MUST still read "Perez Juan"

### Requirement: A Person's Data Is Checked Field by Field, All at Once

Wherever a person is created or corrected, each field MUST accept only what Decision 43 allows, and the fields Decision 47 names MUST
be required. Every error the form can find without the database MUST be shown at the same time, each beside its field, under one
summary saying nothing was saved, and nothing MUST be written while any remains (Decision 44). A CUIL or CUIT that does not carry the
DNI, and a DNI without a CUIL, MUST warn and let the operator save on confirming (Decisions 46 and 47). The identifier field and the
list's column MUST read "CUIL o CUIT", and the search MUST find a person by it (Decision 45). A person stored before these rules who
breaks one is listed as before, and is asked to fix it only when corrected.

#### Scenario: Digits in a name are refused

- GIVEN the first name "2432342"
- WHEN the person is saved
- THEN it MUST be refused beside the first name
- AND no person MUST be written

#### Scenario: A real name with an apostrophe, a hyphen and an accent passes

- GIVEN the first name "Ma. José" and the last name "D'Angelo-Pérez"
- WHEN the person is saved with a valid DNI, its CUIL and a phone
- THEN it MUST be written with both names as typed

#### Scenario: Letters in a DNI and a phone are refused together

- GIVEN the DNI "wewefwee" and the phone "sdeewedwe"
- WHEN the person is saved
- THEN both MUST be refused at the same time, each beside its own field

#### Scenario: A phone written the usual ways passes

- GIVEN the phone "03493 15-421234", "+54 9 3493 421234" or "(03493) 421234"
- WHEN the person is saved
- THEN it MUST be accepted as typed

#### Scenario: An email missing its ".com" is refused

- GIVEN the email "ana@gmail"
- WHEN the person is saved
- THEN it MUST be refused beside the email

#### Scenario: Neither phone nor email is refused

- GIVEN a person with name, DNI and CUIL, and no phone and no email
- WHEN the person is saved
- THEN it MUST be refused, saying one of the two is needed

#### Scenario: A CUIL that does not carry the DNI warns

- GIVEN the DNI "30123456" and the CUIL "20-28111222-9", valid on its own
- WHEN the person is saved
- THEN the form MUST warn that the two do not match, and write nothing yet
- AND saving again without changing them MUST write the person as typed

#### Scenario: A DNI without a CUIL warns

- GIVEN the DNI "30123456" and no CUIL
- WHEN the person is saved
- THEN the form MUST warn that the CUIL is missing, and write the person once the operator confirms

#### Scenario: A self-employed person's CUIT is entered in the same field

- GIVEN a person whose CUIT is "20-30123456-3" and whose DNI is "30123456"
- WHEN it is typed in the field reading "CUIL o CUIT"
- THEN the person MUST be written, and found by searching that number

## Tests

1. Search ignores case and accents, and matches part of a name. (R1)
2. Search by a formatted DNI or CUIL finds the person. (R1)
3. Identifiers are stored as digits only; "30.123.456" and "30123456" collide. (R2)
4. A duplicate DNI or CUIL is refused naming the holder; nothing written. (R2)
5. A CUIL with a wrong check digit is refused; DNI length bounds are enforced. (R2)
6. Neither identifier warns and is accepted. (R2)
7. Correcting a name leaves an issued recibo's name unchanged. (R3)
8. A search names each person's roles on contracts in force; an ended or cancelled contract and a removed party count for nothing; the list filters by role. (R1)
9. A name with a digit or a symbol is refused; letters with accents, ñ, ü, space, apostrophe, hyphen and dot pass; a name of only
    punctuation is refused; 60 characters pass and 61 do not. (R26, Decision 43)
10. A DNI with any letter is refused with its own text, not read as absent; dots and spaces still pass. (R26)
11. A phone with a letter, with a `+` not at the start, or with fewer than 8 or more than 15 digits is refused; each phone in the
    scenario passes. (R26)
12. "ana@gmail" is refused; every address the notices' check refuses is refused too; "ana@gmail.com" passes. Shown first that the
    notices' check alone accepts "ana@gmail". (R26, Decision 54)
13. A domicile of 120 characters passes and of 121 does not; an empty one passes. (R26)
14. Neither phone nor email is refused; either one alone passes. (R26, Decision 47)
15. Four errors in one save of a person are all returned together, each naming its field, and the port is never called. Must fail if
     the rules stop at the first error. (R26, Decision 44)
16. A CUIL not carrying the DNI warns and writes nothing; saving again writes both as typed. The DNI "1234567" matches a CUIL carrying
     "01234567" without a warning. A DNI without a CUIL warns the same way. (R26, Decisions 46 and 47)
17. A correction follows the same rules, and a stored person who breaks one is listed and found as before. (R26)
18. The field and the list column read "CUIL o CUIT", and a search by that number finds the person. (R26, Decision 45)
