# Tenant Notices Specification

## Purpose

Telling tenants what they owe, by email, from the application: which notices are due on a day, what a notice says,
the record of the ones already sent, and sending through a mail port. It computes no debt of its own: every figure is
the cash desk's for a payment received that day.

## Requirements

<!-- Added from notificaciones (archived 2026-12-01). Decision, Requirement and Finding numbers and the R# tags inside these
     requirements refer to that change's spec: openspec/changes/archive/2026-12-01-notificaciones/spec.md -->

### Requirement: Today's Notices Are Listed Before Anything Is Sent

Opening the screen MUST list, for the sending day, one notice per contract that:

- has a desk figure above zero on the sending day (Decision 10);
- is not a loaded contract (Decision 12);
- is not cancelled as loaded by mistake (Decision 13);
- has not already been sent a notice of this kind for the notice month (Requirement 4).

Contracts that meet the first three conditions but whose tenant has no usable email MUST be listed apart, with the
tenant's name (Decision 17). Notices already sent for the notice month MUST be shown as sent, with who sent them and when,
and MUST NOT be offered again. The operator MAY remove any row before sending; a removed row is not sent and not recorded,
and is offered again the next time the screen is read. Reading the list MUST NOT send anything and MUST NOT write a sent
row. Like the Mora list, reading brings each account up to date first (`mora` spec, Decision 10).

#### Scenario: A contract that owes is listed

- GIVEN a contract created in the system whose tenant has an email
- AND its desk figure on 3 December is 520,000
- WHEN the screen is read on 3 December
- THEN a notice for that contract MUST be listed with 520,000

#### Scenario: A contract that owes nothing is not listed

- GIVEN a contract whose desk figure on the sending day is 0
- WHEN the screen is read
- THEN no notice for that contract MUST be listed

#### Scenario: A loaded contract is not listed

- GIVEN a contract with a `CutoverDate`, owing on the sending day
- WHEN the screen is read
- THEN no notice for that contract MUST be listed, in either list

#### Scenario: No email is listed apart

- GIVEN a contract that owes and whose tenant has no email
- WHEN the screen is read
- THEN it MUST appear in the "no email" list with the tenant's name
- AND it MUST NOT appear among the notices to send

#### Scenario: A removed row is not sent

- GIVEN three listed notices
- WHEN the operator removes one and presses send
- THEN exactly two emails MUST be sent and two sent rows written
- AND reading the screen again MUST list the removed one

### Requirement: A Notice States the Desk's Figures, Dated

A notice's total MUST equal the desk figure for a payment received on the sending day (Decision 9), computed by the same
`ContractAccount` code the cash desk uses, never by a second formula. When that total includes recargo, the notice MUST
name the recargo apart, with the figure the desk would charge as recargo that day, and MUST state the days overdue of the
oldest unpaid period, counted as the Mora list counts them (`mora` spec, Requirement 2). It MUST NOT present the total
and the recargo as two amounts to add.

The notice MUST state the date its figures are for, that recargo keeps growing each day after that date (Decision 16), and
what the figures cover and do not cover, in the words the Mora screen uses ("The Balance Names What It Covers",
`contract-account`). The exact Spanish text is design's.

#### Scenario: A frozen account's notice states the frozen figure

- GIVEN an account frozen by a novación
- WHEN its notice is built
- THEN its total MUST equal the desk figure, which projects no further recargo

#### Scenario: The notice agrees with the desk

- GIVEN accounts covering every movement kind
- WHEN their notices are built on a day
- THEN each total and recargo MUST equal the cash desk's preview for a payment of the full amount that day

#### Scenario: The date is stated

- GIVEN a notice built on 3 December
- THEN its text MUST state 3 December as the date of its figures
- AND MUST say that recargo grows after it

### Requirement: A Notice Names Who Owes and Goes to the Current Tenant

A notice MUST be addressed to the contract's current tenant's email (Decision 11), and MUST name the tenant and the units
in the same text the cash desk search shows for that account (Finding F5). It MUST NOT be sent to a codeudor, a lessor, or
a tenant removed from the contract. It MUST be sent from the agency's configured Gmail address.

#### Scenario: A replaced tenant is not written to

- GIVEN a contract whose first tenant was removed and replaced by a second
- WHEN its notice is built
- THEN it MUST be addressed to the second tenant only

#### Scenario: Same name as the desk

- GIVEN any listed notice
- THEN its tenant and units MUST equal the cash desk search result for that account

### Requirement: No Notice Is Sent Twice

The database MUST refuse a second sent row for the same contract, kind and notice month. This MUST hold when two PCs press
send for the same notice at the same moment: exactly one email goes out and exactly one row is written. A notice refused
because it was already sent MUST be reported as "already sent", not as a failure, and MUST NOT send an email.

#### Scenario: Two PCs at once

- GIVEN one listed notice, read on two PCs
- WHEN both press send at the same moment
- THEN exactly one email MUST be sent
- AND exactly one sent row MUST exist
- AND the other PC MUST report it as already sent

#### Scenario: The next month is a new notice

- GIVEN a notice sent for November
- WHEN the screen is read on 3 December and the contract still owes
- THEN a notice for December MUST be listed

### Requirement: A Failed Email Leaves No Record and Says So

A notice's sent row MUST be committed only after Gmail accepts its email, and MUST NOT exist when Gmail refuses it or
cannot be reached (Decision 15). A failure on one notice MUST NOT stop the others. After a press, the screen MUST report
how many were sent, how many were already sent, and each one that failed with its reason. Nothing MUST be reported as sent
that was not. No exception may escape to the user.

When the mailbox is not set up, the send button MUST be disabled with that reason, and the list MUST still be readable.

#### Scenario: Gmail refuses one of three

- GIVEN three listed notices, and the mail port refuses the second
- WHEN the operator presses send
- THEN the first and third MUST be sent and recorded
- AND the second MUST have no sent row and MUST be reported with its reason
- AND reading the screen again MUST list the second

#### Scenario: No mailbox set up

- GIVEN a PC where no app password is stored
- WHEN the screen is opened
- THEN the list MUST be shown
- AND sending MUST be disabled with the reason

### Requirement: The Mailbox Password Never Leaves Credential Manager

The app password MUST be stored only in Windows Credential Manager on that PC (P4). It MUST NOT be written to a file, an
environment variable, the database, the repository, or the error log, and MUST NOT appear in any exception message the
application logs. The Gmail address is not secret and is configured where design says.

#### Scenario: A failed login to Gmail does not log the password

- GIVEN a stored app password that Gmail rejects
- WHEN a send fails for that reason
- THEN the error log MUST NOT contain the password

## Tests

Each names the requirement it proves and the project it lives in. Infrastructure tests run against `postgres:17.6`
through Testcontainers; a skipped one is an unrun test. Tests 1 and 9 are **presence** assertions, so they cannot pass on
an empty list. No test sends a real email: the mail port is faked.

1. **A created contract that owes, with a tenant email, is listed with its desk figure.** R1 *(Infrastructure.Tests)*
2. **A contract owing nothing, a loaded contract, and a contract cancelled as loaded by mistake are not listed; an ended
   contract that owes is.** R1 *(Infrastructure.Tests)*
3. **A contract that owes with no tenant email is in the "no email" list with the tenant's name, and not among the
   notices.** R1 *(Infrastructure.Tests)*
4. **Reading the list writes no sent row and calls the mail port zero times.** R1 *(Infrastructure.Tests)*
5. **For accounts covering every movement kind, including a frozen one, each notice's total and recargo equal the cash
   desk's preview for a full payment that day.** R2 *(Infrastructure.Tests)*
6. **A notice's text states its date, says recargo grows after it, names the coverage, and never shows total and recargo
   as a sum.** R2 *(Domain.Tests)*
7. **A notice is addressed to the current tenant only: not a removed tenant, a codeudor or a lessor; its names equal the
   desk search's.** R3 *(Infrastructure.Tests)*
8. **A second sent row for the same contract, kind and month is refused by the database.** Proven failing with the
   uniqueness rule removed. R4 *(Infrastructure.Tests)*
9. **Two concurrent sends of one notice produce exactly one row and one call to the mail port; the other reports "already
   sent".** R4 *(Infrastructure.Tests)*
10. **A notice sent in November does not hide December's.** R4 *(Infrastructure.Tests)*
11. **When the mail port refuses one of three, the other two are recorded, the refused one has no row and is listed
    again.** R5 *(Infrastructure.Tests)*
12. **With no stored password, the list loads and sending is disabled with the reason.** R5 *(Presentation.Tests)*
13. **A rejected app password does not appear in the error log or any logged exception message.** R6
    *(Infrastructure.Tests)*
14. **After a press, the view-model reports sent, already sent and failed counts, and a removed row is not sent.** R1, R5
    *(Presentation.Tests)*

Verification, beyond the tests: `dotnet ef migrations has-pending-model-changes` is clean after the migration; Tests 8
and 9 are shown failing with the uniqueness rule removed; and Tomás sends one real notice from a test Gmail account to
himself and checks the figures against the cash desk.
