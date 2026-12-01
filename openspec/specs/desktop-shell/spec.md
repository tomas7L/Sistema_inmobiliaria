# Desktop Shell Specification

## Purpose

What the operator sees after logging in: a main window that knows who is logged in, offers the screens
that role may use, wires everything from the session, and survives failures that are not refusals. It
holds no business rule.

## Requirements

### Requirement: The Main Window Receives the Session and Shows Who Is Working

After a successful login and any forced password change, the main window MUST be built from that login's
session. It MUST show the user's display name and role, and MUST offer navigation to every screen that
role may use. It MUST NOT be reachable without a session, and it MUST NOT hold the database credential
beyond what the session already holds (`access-control`: no credential on disk).

Today the main window receives nothing (`App.xaml.cs:104`, `MainWindow.xaml:9-11`).

#### Scenario: The window shows the user and the role

- GIVEN an Admin "nicolas" has logged in
- WHEN the main window opens
- THEN it MUST show nicolas's display name and the role Admin

#### Scenario: A forced password change that is cancelled never reaches the main window

- GIVEN a login that requires a password change, and the change window is closed without success
- WHEN the bootstrap continues
- THEN no main window MUST be built (the existing behaviour, `App.xaml.cs:88-98`, MUST be unchanged)

### Requirement: Admin-Only Screens Are Hidden From an Empleado, and the Database Still Decides

The go-live screen (Requirements 17 to 19) and the Usuarios screen (`user-registry`) MUST NOT be offered to
an Empleado. Hiding them is a convenience (Decision P12): an operation an Empleado reaches by any other
means, including create, reset, deactivate and reactivate, MUST still be refused by the database
(`access-control`). The post-login wiring MUST resolve the Usuarios services for an Admin and MUST still
build for an Empleado. Voiding is **not** Admin-only (Empleado may void within 7 days) and MUST
be offered to both roles.

#### Scenario: An Empleado does not see the go-live or Usuarios screens

- GIVEN "maria" holds the Empleado role
- WHEN the main window opens
- THEN its navigation MUST NOT contain the go-live screen or Usuarios
- AND it MUST contain the cash desk, the recent collections and the void action

#### Scenario: An Admin sees every screen

- GIVEN an Admin
- WHEN the main window opens
- THEN its navigation MUST contain the go-live screen and Usuarios as well

#### Scenario: Hiding is not enforcement

- GIVEN an Empleado who reaches the go-live operation without the screen, by any means
- WHEN she submits a change of a cutover date
- THEN the database MUST refuse it (Requirement 22)

#### Scenario: Hiding Usuarios is not enforcement

- GIVEN an Empleado session that reaches the create, reset, deactivate or reactivate operation without
  the screen
- WHEN it submits the operation
- THEN the database MUST refuse it, and nothing MUST change

### Requirement: Post-Login Services Are Wired From the Session, One Database Context per Operation

Everything the screens use after login MUST be built from the session and its database factory in one
place, and that wiring MUST be provable by an automated test, as the pre-login wiring already is. Each
preview, commit, voiding and setup operation MUST use its own database context, because a context is not
safe to use from two operations at once. The wiring MUST NOT depend on an Admin-only privilege to build
for an Empleado.

#### Scenario: The wiring builds for each role

- GIVEN a session for an Admin and, separately, one for an Empleado
- WHEN the post-login services are built from each
- THEN every service a screen needs MUST resolve, without opening a connection at build time

#### Scenario: Two operations never share a context

- GIVEN two operations started one after the other from the same session
- WHEN each runs
- THEN each MUST have obtained its own database context from the factory

### Requirement: A Failure That Is Not a Refusal Never Crashes the Window

A refusal (a `CollectionRefusal`, a `VoidingRefusal`, or a setup refusal under Decision 31) is shown as
its operator text on the screen where it happened. Anything else the layers below raise (an unmapped
database error, "no account exists", missing header data, a lost connection) MUST be caught at one place
in the shell and shown as a generic message that does **not** include a connection string, a credential, a
stack trace or a database error text. The window MUST stay open, the operator's typed data MUST remain
on screen, and nothing MUST be retried silently. After a failure of a **commit** the operator MUST be
told that the outcome is unknown and MUST be shown how to check whether the payment was recorded (the
recent collections list), because a lost connection after sending a commit can have written it.

#### Scenario: An unmapped error becomes a generic message

- GIVEN the desk raises an exception that is not a refusal
- WHEN the operator is committing a payment
- THEN a generic error message MUST be shown
- AND it MUST NOT contain the exception's text
- AND the window MUST remain open with the typed values intact

#### Scenario: A refusal is not shown as a generic error

- GIVEN the desk refuses a commit as `RateNeverEntered`
- WHEN the result reaches the screen
- THEN the refusal's own operator text MUST be shown, not the generic message

#### Scenario: An uncertain commit points to the recent collections

- GIVEN a commit that ended in an exception
- WHEN the error is shown
- THEN the message MUST say the payment may or may not have been recorded
- AND MUST point to the recent collections as the way to check

### Requirement: Recargo Terms and the Agency's Printed Details Come From Configuration

The agency's fixed printed data (Decision 37: name, address, phone, email, tax-status text, the
rental-activity legend, the broker's name and matrícula, the logo) MUST also come from configuration or
shipped assets, never from constants in code, and its absence MUST stop printing with a message naming
the missing item (Requirement 14). It holds no secret.

The daily recargo rate and the grace days the desk uses MUST come from the application's configuration
(Decision P11), never from a constant. The shipped configuration MUST carry 0.02 and 0 days
(`RecargoTerms.cs:19-29`). A missing, non-numeric or out-of-range value (a rate below 0 or above 1,
negative grace days, per `RecargoTerms.cs:35-52`) MUST stop the cash desk from opening, with a message
naming the setting (Decision 33); the application MUST NOT fall back to any default. The configuration
holds no secret, and the existing guard that fails the build on anything credential-shaped in it MUST
keep passing.

#### Scenario: The shipped values are the agency's

- GIVEN the shipped configuration
- WHEN the post-login services are built
- THEN the desk's terms MUST be a daily rate of 0.02 and 0 grace days

#### Scenario: A missing setting stops the desk

- GIVEN a configuration with no recargo rate
- WHEN the operator opens the cash desk
- THEN it MUST NOT open
- AND the message MUST name the missing setting
- AND no preview MUST be attempted

#### Scenario: An out-of-range setting stops the desk

- GIVEN a configured daily rate of 2 (a misplaced decimal point)
- WHEN the services are built
- THEN the desk MUST NOT open, and no default MUST replace the value

<!-- Added from mora (archived 2026-11-30). Decision, Requirement and Finding numbers and the R# tags inside these
     requirements refer to that change's spec: openspec/changes/archive/2026-11-30-mora/spec.md -->

### Requirement: Both Roles Reach the Mora List

The navigation MUST offer Mora to Admin and Empleado alike (P5). With invalid recargo settings, the entry MUST be shown
disabled with the same reason Caja de cobranza shows (Decision 11), and the list MUST NOT be computed with any default.

#### Scenario: An Empleado opens Mora

- GIVEN "maria" holds the Empleado role and the settings are valid
- WHEN she looks at the navigation
- THEN Mora MUST be offered and available

#### Scenario: Invalid settings disable it with the reason

- GIVEN the recargo settings are invalid
- WHEN either role looks at the navigation
- THEN Mora MUST be shown disabled, naming the setting to fix

### Requirement: The List Is Read Fresh, Worst First, and Says What It Covers

The screen MUST read the worklist when it opens and again when the operator asks (Decision 13), never patch it from what it
showed before, and MUST show that it is loading meanwhile. Rows MUST be ordered by days overdue, most first, then by tenant
name (Decision 14). Each row MUST show the tenant, units, short id, status, days overdue, amount owed and recargo, and a
frozen account MUST show the date its recargo was frozen.

The screen MUST say what the figures cover and what they do not: rent, instalments and recargo; never tasa municipal,
seguros or otros conceptos (`contract-account` "The Balance Names What It Covers", `spec.md:450`). It MUST NOT add amount
owed and recargo together: the first already includes the second (`MoraAccount.cs`).

An empty list MUST say that no account is in mora (Decision 12). A failure reading it MUST show a message and leave the
window open, as `desktop-shell` already requires of every screen.

#### Scenario: Worst first

- GIVEN accounts overdue by 5, 38 and 200 days
- WHEN Mora opens
- THEN the 200-day account MUST be first and the 5-day account last

#### Scenario: Nobody is in mora

- GIVEN no account in mora
- WHEN Mora opens
- THEN it MUST say so in words

#### Scenario: Reading fails

- GIVEN the database cannot be reached
- WHEN Mora opens
- THEN it MUST show a message and the window MUST stay open

### Requirement: A Row Opens Its Account at the Cash Desk

Choosing a row SHOULD open that account at the cash desk (P7). This requirement is **weak**: design MAY drop it if
opening the desk on a given account needs more than the navigation already offers, and says so in its Findings.

#### Scenario: From the list to the account

- GIVEN Mora lists an account
- WHEN the operator chooses its row
- THEN the cash desk MUST open on that account

---

<!-- Added from notificaciones (archived 2026-12-01). Decision, Requirement and Finding numbers and the R# tags inside these
     requirements refer to that change's spec: openspec/changes/archive/2026-12-01-notificaciones/spec.md -->

### Requirement: Both Roles Reach Avisos; Only an Admin Sets Up the Mailbox

Both roles MUST reach the notices screen from the menu. With invalid recargo settings, the entry MUST be shown disabled
with the same reason as Caja de cobranza and Mora (`mora` spec, Decision 11), because the desk figure needs them. Only an
Admin MUST be offered the screen to enter or replace the Gmail address and app password (Decision 18); an Empleado MUST
NOT be offered it. This gate is the application's only: the database never holds the password, so it cannot refuse an
Empleado, and the spec does not claim it does.

#### Scenario: An Empleado sends but cannot set up

- GIVEN an Empleado's session on a PC with the mailbox set up
- THEN the notices screen MUST be reachable and sending enabled
- AND the mailbox setup MUST NOT be offered

#### Scenario: Invalid settings disable it with the reason

- GIVEN invalid recargo settings
- THEN the notices entry MUST be disabled with the same reason as Caja de cobranza

<!-- Added from gestion-de-alquileres (archived 2026-12-01). Decision, Requirement and Finding numbers, Test numbers and the R# tags
     inside these requirements refer to that change's spec: openspec/changes/archive/2026-12-01-gestion-de-alquileres/spec.md -->

### Requirement: Five New Screens, for Both Roles

Personas, Propiedades, Contratos, Índices and Ajustes MUST be reachable by both roles. The Admin gating of Usuarios MUST NOT be copied
(`ShellViewModel.cs:48-52`). No refusal an operator can cause by normal use MUST reach the generic error, and each screen MUST re-read from
the database after an action. Views follow Mateo's mockups (Decisions P8, P11); view-models and ports do not wait for them.

#### Scenario: An Empleado sees all five

- GIVEN an Empleado logged in
- WHEN the shell is shown
- THEN all five MUST be available, and Usuarios MUST NOT

### Requirement: Every Form Shows All Its Errors, Each in Its Own Words

Every form MUST follow Decision 44: all the errors it can find on its own at once, each beside its field, under one summary, and
nothing written while any remains. Each error MUST name its own problem (Decision 50). Every free text MUST respect its maximum length
(Decision 48). Money MUST be typed as Decision 52 says, and numbers as Decision 55 says.

#### Scenario: A contract form with three mistakes shows three

- GIVEN a contract with no tenant, an end date before its start and a canon of "abc"
- WHEN it is saved
- THEN three errors MUST be shown together, each beside its field
- AND the port MUST NOT be called

#### Scenario: A CUIL one digit short says so

- GIVEN the CUIL "20-3012345-6", ten digits
- WHEN the person is saved
- THEN the error MUST say a CUIL has eleven digits, not that its last one is wrong

#### Scenario: A voiding reason that would not fit the recibo is refused

- GIVEN a voiding reason longer than the recibo can print
- WHEN the voiding is confirmed
- THEN it MUST be refused beside the reason, saying how long it may be

#### Scenario: An amount typed as shown is read

- GIVEN "$ 1.500" in a money field and "15%" in a percentage field
- WHEN the form is saved
- THEN they MUST be read as 1500 and 15

#### Scenario: Cents on a recibo line are refused, not cut

- GIVEN "1.500,75" typed on a recibo line
- WHEN the collection is previewed
- THEN it MUST be refused, saying the amount goes in whole pesos
- AND no recibo MUST print 1.500

#### Scenario: A huge amount is refused by the form

- GIVEN an amount above the canon's upper bound on any money field
- WHEN the form is saved
- THEN it MUST be refused with its own text, not the generic error

#### Scenario: A recibo number is found as it was printed

- GIVEN a recibo printed as "N° 1234"
- WHEN an operator searches "N° 1234" or "1.234"
- THEN that recibo MUST be found

## Tests

1. **The main window shows the display name and role of the session it was built from.**
   *(Presentation.Tests)*
2. **An Empleado's navigation has neither go-live nor Usuarios and has the desk, the recent list and voiding;
   an Admin's has all.** *(Presentation.Tests)*
3. **The post-login wiring resolves every screen's services, Usuarios included, for an Admin and still builds
   for an Empleado, without opening a connection.** *(Infrastructure.Tests, beside `CompositionGuardTests`)*
4. **Two operations from one session obtain two database contexts.** *(Infrastructure.Tests)*
5. **An exception from the desk becomes a generic message with no exception text, leaves the window and the
   typed values in place, and a failed commit points to the recent collections.** *(Presentation.Tests)*
6. **A refusal is shown as its own operator text, not as the generic error.** *(Presentation.Tests)*
7. **The shipped configuration yields a rate of 0.02 and 0 grace days; a missing or out-of-range value
   stops the desk and names the setting; the credential-shape guard still passes on the configuration.**
   *(Infrastructure.Tests)*
8. **An Empleado session calling create, reset, deactivate or reactivate is refused by the database and
   nothing changes.** *(Infrastructure.Tests)*

9. **Both roles see Mora; with invalid recargo settings it is disabled with the same reason as Caja de cobranza.** R5
   *(Presentation.Tests, beside `ShellViewModelTests`)*
10. **The view-model orders rows by days overdue, then tenant name; shows the frozen date when there is one; never shows
    amount owed plus recargo as a sum; and carries the coverage text.** R6 *(Presentation.Tests)*
11. **An empty list produces the "no account in mora" state; a failing read produces a message and no exception.** R6
    *(Presentation.Tests)*
12. **Refreshing reads the port again and replaces every row.** R6 *(Presentation.Tests)*
13. **Choosing a row asks the shell to open the cash desk on that account**, unless design drops Requirement 7. R7
    *(Presentation.Tests)*
14. **The worklist resolves from the session's services with the configured recargo terms, and is not offered when they are
    invalid.** R5 *(Infrastructure.Tests, beside the existing composition guards)*
15. **Both roles reach Avisos; with invalid recargo settings it is disabled with Caja de cobranza's reason; only an Admin
    is offered the mailbox setup.** R8 *(Presentation.Tests, beside `ShellViewModelTests`)*
16. **The notices query resolves from the session's services with the configured recargo terms, and is not offered when
    they are invalid.** R8 *(Infrastructure.Tests, beside the existing composition guards)*
17. Both roles get all five screens, and Usuarios stays Admin-only. (R22)
18. Each refusal in this spec has its own operator text, and none reaches the generic error. (R22)
19. A contract with three mistakes returns three errors together and calls no port; the same holds for the cash desk, the index
     form, the users form and the change-password dialog, each with two mistakes. (R27, Decision 44)
20. A CUIL of ten digits, each way a clause fails, an unreadable share and a password of only spaces each give their own text. (R27,
     Decision 50)
21. Every free text in Decision 48 passes at its maximum and is refused one character past it, beside its field. (R27, Decision 48)
22. "$ 1.500" and "15%" are read as 1500 and 15; cents on a recibo line are refused and nothing is cut; an amount past the bound is
     refused with its own text on every money field. (R27, Decision 52)
23. A recibo is found by "N° 1234" and by "1.234"; the go-live starting number takes "1.500". (R27, Decision 55)
