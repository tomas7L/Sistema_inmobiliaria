# Spec: busqueda-de-cobros-por-inquilino (finding any payment by the tenant's name)

Single-file specification for the `busqueda-de-cobros-por-inquilino` change. One capability is **MODIFIED**: **`cash-desk`**
(Requirement 13, "An Issued Recibo Is Found by Number or From the Recent Collections"). None is new. One rule of the active
`gestion-de-alquileres` change is also touched: the confirmation Personas shows before correcting a person
(`openspec/changes/gestion-de-alquileres/spec.md:230`, its Decision 29), which is not yet archived into `party-registry`.

Vocabulary, glossed once: a **payment** is one collection with its two recibos (locatario and propietario); the **recent
list** is the newest 50 payments that Cobros recientes loads (`RecentCollectionsViewModel.cs:21`); the **printed name** is
the tenant text stored on a recibo when it was issued (`ReciboRows.cs:53`); **folded** means compared with case and accents
ignored, as every search in the system already does (`src/Inmobiliaria.Domain/Shared/TextFold.cs`); the **history** is every
payment ever recorded.

There is no proposal or exploration file. The question came from Tomás on 2026-11-30 ("es muy difícil buscar por número de
recibo"); the research that answers it is in Engram, `research/recibo-search-by-tenant`, and is cited here where it matters.
Rules already in `cash-desk` and `receipt` are cited, not restated.

**What this spec does not do.** It states what must be true, observably. The port's name and signature, the query, where the
fold happens and the exact Spanish wording are design's. Where a parameter is design's, the text says so.

## Contents

- What to read (Tomás)
- Decisions
- Findings
- Requirement 1: A Name Searches Every Payment When the Operator Asks
- Requirement 2: The Name Matched Is the One Printed on the Recibo
- Requirement 3: The Results Read and Act Like the Recent List
- Requirement 4: The Recent List's Own Filter Points to the Full Search
- Requirement 5: Correcting a Person's Name Says Where Old Payments Are Found
- Out of Scope
- Parameters Left to Design
- Tests

## What to read (Tomás)

| Read | Why |
|---|---|
| **Decisions** table, all rows | Every call this spec makes. There was no proposal, so all of them are new. The **medium** and **weak** rows are where you can change my mind. |
| **Findings** box right after the table | What the code does today. F1 is the reason this change exists; F3 is the one limit you should know about. |
| Requirements 1 and 2 | When the full search runs, and what it matches. |
| Requirement 5 | The warning in Personas you asked for. |

**Skip** the Tests section and "Parameters Left to Design". **Skim** Requirements 3 and 4; their scenarios are there so a
test can be written from each one.

## Decisions

**CONFIRMED BY USER** = Tomás said so. **VERIFIED FACT** = proven against the code or a living spec (path and line given).
**SPEC CALL** = this spec had to decide. Strength: **strong**, **medium**, **weak** (act on it only provisionally).

| # | Decision | Source | Strength |
|---|---|---|---|
| 1 | **A change of its own, with this spec, a design and tasks, but no proposal.** The research in Engram stands in for the exploration, and the decisions a proposal would make are rows 2 to 12 here. | SPEC CALL. The change touches one requirement of one capability; `docs/ESTADO.md` already called it "cambio propio, spec primero" | Medium |
| 2 | **Typing a name keeps filtering the recent list as it does today; pressing Enter with a name searches the whole history.** Enter is what already searches the history for a number (`RecentCollectionsViewModel.cs:175-197`). | SPEC CALL. Searching the database on every keystroke would query it once per letter; Enter is the key the operator already uses to go past the 50 | **Medium** |
| 3 | **A payment matches when its printed name, folded, contains what was typed, folded,** anywhere in it: "maria" finds "Prueba, María", and "prueba" finds it too. | VERIFIED FACT: the recent list's filter (`RecentCollectionsViewModel.cs:128-136`) and the cash desk's account search (`AccountSearch.cs:48-50`) both match a folded part this way. SPEC CALL to keep every search identical | Strong |
| 4 | **The name searched is the printed one, not the person's current record.** A payment issued before a person's name was corrected is found under the name it was printed with. | VERIFIED FACT: the recibo stores the tenant text at issue (`ReciboRows.cs:53`) and is never edited (`receipt`: "A Recibo Is Never Edited or Deleted"; `cash-desk` Requirement 13, scenario "What is displayed is what was issued") | Strong |
| 5 | **The results are the matching payments, newest first by when they were recorded, at most 50.** When more than 50 match, the screen says that only the 50 newest are shown and that a longer name narrows them. | SPEC CALL. The same size as the recent list and the account search (`AccountSearch.MaxResults`, `AccountSearch.cs:17`). A tenant with more than 50 payments is four years of monthly rent | **Medium** on 50 |
| 6 | **Each result shows exactly what a recent-list entry shows, annulled flag included, and opens and voids the same way.** | SPEC CALL, following `cash-desk` Requirement 13 and Requirement 25 ("Voiding is found by either number and from the recent list") | Strong |
| 7 | **The results take the recent list's place, under a heading that names what was searched; emptying the search brings the recent list back.** | SPEC CALL. Two lists on one 785-high screen do not fit (`memory/wpf-screen-lessons.md`, lesson 16) | Medium |
| 8 | **A name that matches nothing in the history says so in words** and shows no list. | SPEC CALL, following Requirement 13's "A number that does not exist" | Strong |
| 9 | **Both roles can search.** | VERIFIED FACT: both group roles hold `SELECT` on collections and recibos (`access-control/spec.md:119-122`); Requirement 13's scenario "Both roles can find recibos" | Strong |
| 10 | **Nothing is stored and nothing is migrated.** The search reads what is already there. | SPEC CALL. The alternatives (Postgres `unaccent` with an index, or a stored folded column) need a migration and, for `unaccent`, a Supabase extension; the research judged reading in memory enough for thousands of recibos (Finding F4) | Strong |
| 11 | **At least two letters.** Enter with a single letter searches nothing and asks for at least two. | VERIFIED FACT, precedent: the account search refuses fewer than two (`AccountSearch.MinimumLength`, `AccountSearch.cs:14`). SPEC CALL to follow it | Medium |
| 12 | **The recent list's "nothing among the 50" message for a name changes** from "búsquelo por número de recibo" to telling the operator that Enter searches all payments. | VERIFIED FACT: the current text (`ReciboSearch.cs:15-16`) sends the operator to a number, which after this change is no longer the only way | Strong |
| 13 | **Personas's existing confirmation before correcting a person also says that old payments are found by the name they were printed with.** It is shown when it is today: whenever name, DNI or CUIL change, whether or not the person has payments. | CONFIRMED BY USER (Tomás, 2026-11-30, asked for a warning when a name changes). SPEC CALL to extend the existing sentence rather than show it only for persons with payments, which would need a new query from the person through contracts and accounts to collections, and a test against the database, for a sentence that is harmless when it does not apply | Medium |

### Findings (the code today)

| # | Finding | Consequence |
|---|---|---|
| F1 | **A name reaches only the 50 newest payments.** The filter runs over the loaded list (`RecentCollectionsViewModel.cs:128-141`); Enter on a name does nothing, by a fix made on 2026-11-30 (`RecentCollectionsViewModel.cs:177-188`). | Requirement 1. |
| F2 | **A contract has exactly one tenant**, so a recibo prints one name, as "Apellido, Nombre". The database refuses a second tenant on a contract (`ux_contract_parties_one_tenant`, `ContractPartyConfiguration.cs`; `gestion-de-alquileres` Decision 34); the desk's joining of several names with "; " (`CollectionDesk.cs:413`) never receives more than one. Corrected 2026-11-30: the first version of this spec assumed two tenants could share a recibo. | Nothing to decide. |
| F3 | **The printed name is a snapshot.** If a person's name is corrected in Personas, payments issued before keep the old text (Decision 4). | The one limit of this search. Said here so it is not taken for a defect. |
| F4 | **The database has no accent-insensitive comparison.** No `unaccent` extension is installed, and every other search folds in memory, as the account search does over every account (`AccountDirectory.SearchAsync`). | Decision 10. Design reads the printed names and folds them in the application. |
| F5 | **Personas already warns, in general terms.** Before a correction of name, DNI or CUIL it asks "¿Corregir los datos de <nombre>? Los recibos ya emitidos conservan lo que imprimieron." (`PartiesViewModel.cs:370`), and after saving it says the same (`PartiesViewModel.cs:524`). | Requirement 5 adds the search to what it already says. |

## Requirement 1: A Name Searches Every Payment When the Operator Asks

The Cobros recientes search MUST keep filtering the recent list as the operator types, by number or by name, as it does
today. When the operator presses **Enter** with text that is not a recibo number, the screen MUST search the **history** for
payments whose printed name matches (Requirement 2) and show them (Requirement 3). Enter with a number MUST keep finding that
recibo's pair as today. Enter with nothing typed MUST keep asking for a number as today. Enter with fewer than two letters,
folded, MUST NOT search and MUST ask for at least two (Decision 11).

#### Scenario: An old payment is found by name

- GIVEN a payment for "Prueba, Maria" recorded before the 50 newest
- WHEN the operator types "maria" and presses Enter
- THEN that payment MUST be among the results

#### Scenario: Typing alone does not search the history

- GIVEN the same payment
- WHEN the operator types "maria" and does not press Enter
- THEN only the recent list MUST be filtered, and the history MUST NOT be read

#### Scenario: One letter is not searched

- GIVEN the operator types "m"
- WHEN she presses Enter
- THEN the history MUST NOT be read, and the screen MUST ask for at least two letters

#### Scenario: A number still finds its pair

- GIVEN recibos 24304 and 24305
- WHEN the operator types "24305" and presses Enter
- THEN the pair MUST be shown, as before this change

## Requirement 2: The Name Matched Is the One Printed on the Recibo

A payment MUST match when its locatario recibo's printed name, folded, contains the typed text, folded and trimmed
(Decisions 3 and 4). The propietario recibo carries the same name and MUST NOT make a payment appear twice.

#### Scenario: Case and accents are ignored

- GIVEN a payment printed for "Gómez, Raúl"
- WHEN the operator searches "gomez raul" and, separately, "GÓMEZ"
- THEN "GÓMEZ" MUST match
- AND "gomez raul" MUST NOT match, because the printed name has a comma between the two, as at the account search

#### Scenario: A later correction does not move old payments

- GIVEN a payment printed for "Perez, Maria", and the person later corrected to "Pérez, María José"
- WHEN the operator searches "maria jose"
- THEN that payment MUST NOT match
- AND a search for "perez, maria" MUST match it

## Requirement 3: The Results Read and Act Like the Recent List

The results MUST be the matching payments, newest first by when they were recorded, at most 50 (Decision 5). Each MUST show
both numbers, the tenant, the period, the received and recorded dates and whether it is annulled, and MUST open and offer
voiding exactly as a recent-list entry does (Decision 6). The results MUST take the recent list's place under a heading that
names the search; emptying the search MUST bring the recent list back (Decision 7), and changing the text MUST drop the
results and filter the recent list again, until Enter searches again. When more than 50 payments match, the
screen MUST say that only the 50 newest are shown. When none match, it MUST say so in words and show no list (Decision 8).
Both roles MUST be able to search (Decision 9).

#### Scenario: Newest first, annulled flagged

- GIVEN three payments for one tenant, one of them annulled
- WHEN the operator searches that tenant
- THEN all three MUST be shown, newest recorded first
- AND the annulled one MUST be flagged

#### Scenario: Only the 50 newest, said

- GIVEN 51 payments matching one search
- WHEN the operator searches it
- THEN the 50 newest MUST be shown
- AND the screen MUST say that only the 50 newest are shown

#### Scenario: Nothing matches

- GIVEN no payment printed with "zzz"
- WHEN the operator searches "zzz"
- THEN the screen MUST say no payment has that tenant and MUST show no list

#### Scenario: A result opens and voids like any entry

- GIVEN a live payment among the results
- WHEN the operator opens it
- THEN both recibos MUST be shown, and voiding MUST be offered as from the recent list

#### Scenario: Back to the recent list

- GIVEN results on screen
- WHEN the operator empties the search
- THEN the recent list MUST be shown again

#### Scenario: Typing again drops the results

- GIVEN results for "maria" on screen
- WHEN the operator adds a letter
- THEN the results MUST go, and the recent list MUST be filtered by the new text

#### Scenario: An Empleado searches

- GIVEN an Empleado session
- WHEN she searches a tenant whose payments an Admin recorded
- THEN they MUST be shown

## Requirement 4: The Recent List's Own Filter Points to the Full Search

When the typed name matches nothing among the recent list, the screen MUST say so and tell the operator that Enter searches
all payments (Decision 12). It MUST NOT send the operator to a recibo number.

#### Scenario: Nothing among the 50

- GIVEN no recent payment printed with "vera"
- WHEN the operator types "vera"
- THEN the screen MUST say that none of the 50 newest is for "vera" and that Enter searches all payments

## Requirement 5: Correcting a Person's Name Says Where Old Payments Are Found

The confirmation Personas asks before correcting a person's name, DNI or CUIL, and the notice after saving, MUST keep saying
that issued recibos keep what they printed, and MUST add that those payments are found in Cobros recientes by the name they
were printed with (Decision 13). They MUST be shown in exactly the cases they are shown today.

#### Scenario: A name correction warns about the search

- GIVEN a person "Perez, Maria"
- WHEN the operator corrects her first name and saves
- THEN the confirmation MUST say that issued recibos keep the old name and are found in Cobros recientes by it
- AND so MUST the notice after saving

#### Scenario: Nothing new where nothing was said

- GIVEN a person whose email only is changed
- WHEN the operator saves
- THEN no confirmation MUST be asked, as today

## Out of Scope

- **Anular un cobro** keeps finding a payment by number only. A payment found by name is voided from its result, as from the
  recent list (Decision 6), so the voiding screen needs no search of its own.
- **Searching by anything else** (unit, period, amount). Not asked.
- **Finding a payment under the person's corrected name** (Finding F3). It would need the person's id stored on the recibo,
  which it does not carry.

## Parameters Left to Design

- The port's name and signature, and whether the limit is a parameter.
- The query: which columns are read, and where the fold and the limit apply.
- How "more than 50" is known (for example, by asking for 51).
- The exact Spanish of Requirement 5's added sentence, of the "at least two letters" message, the heading, the "only the 50 newest" note, the "nothing matches" message and Requirement 4's message.
- Whether the search runs while a recibo is open beside the list, and what happens to it.

## Tests

1. **Enter with a name reads the history and shows its matches; typing alone does not read it; Enter with one letter does not
   read it and asks for two; Enter with a number and with nothing behave as before.** *(Presentation.Tests, port faked)*
2. **The reader finds a payment older than the newest ones by a folded part of its printed name, ignoring case and accents;
   the propietario recibo does not duplicate it; fewer than two letters find nothing without a query.** *(Infrastructure.Tests)*
3. **The reader matches the printed name, not the person's current one: after the person's name is changed, the old payment
   is found under the old text and not under the new.** *(Infrastructure.Tests)*
4. **The reader returns matches newest first by recorded time, with the annulled flag, at most 50, and says whether more
   matched.** *(Infrastructure.Tests)*
5. **The results replace the list under a heading that names the search; the "only the 50 newest" note shows only when more
   matched; no match says so and shows no list; emptying the search brings the recent list back.** *(Presentation.Tests)*
6. **A result opens its pair and offers voiding exactly as a recent-list entry.** *(Presentation.Tests)*
7. **Both roles can search.** *(Infrastructure.Tests, run as each role)*
8. **A name with no match among the 50 says that Enter searches all payments, and no longer mentions a recibo number.**
   *(Presentation.Tests)*
9. **Changing the text after a search drops the results and filters the recent list again.** *(Presentation.Tests)*
10. **Correcting a person's name, DNI or CUIL asks a confirmation and shows a notice that both mention the search by printed
    name; changing only other data asks nothing, as today.** *(Presentation.Tests)*
