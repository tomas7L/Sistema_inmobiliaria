# Design: busqueda-de-cobros-por-inquilino (finding any payment by the tenant's name)

How the spec (`openspec/changes/busqueda-de-cobros-por-inquilino/spec.md`) is built. The spec says what must be true; this
document says where it lives, what each piece is called, and the exact Spanish the screens show. Paths are shortened:
`Domain/` is `src/Inmobiliaria.Domain/`, `Infra/` is `src/Inmobiliaria.Infrastructure/Persistence/`, `Pres/` is
`src/Inmobiliaria.Presentation/`, `Desktop/` is `src/Inmobiliaria.Desktop/`.

## What to read (Tomás)

| Read | Why |
|---|---|
| **Decisions** table | The calls this design makes. The **medium** rows are where you can change my mind. |
| **§5 Texts** | Every sentence the screens will show, new or changed. This is the part you see. |
| **§7 Slices** | Two PRs, and which one needs Docker. |

**Skip** §2 to §4 (code) and §6 (tests) unless you want the detail.

## Decisions

| # | Decision | Strength |
|---|---|---|
| D1 | **One new method on the existing recibo reader**, `IReciboReader.SearchByTenantAsync(text, limit)`, returning the matching payments as the recent list's own rows plus whether more matched. No new port: the recent list and the name search read the same thing. | Strong |
| D2 | **The reader reads every locatario recibo's collection id and printed name, folds them in memory, and then loads only the matching payments**, newest first, one more than the limit to know whether more matched. Two columns per recibo: a few hundred kilobytes for ten thousand payments. | Strong |
| D3 | **The recent list's row building is shared** between `RecentAsync` and the new method, so a result and a recent entry cannot drift apart (spec Decision 6). | Strong |
| D4 | **The minimum of two letters is checked twice**: by the screen, which then does not call the reader (spec Requirement 1), and by the reader, which returns nothing below it, as `AccountSearch.IsSearchable` does. | Strong |
| D5 | **The results reuse the list already on screen** (`Shown`), so opening, voiding and every column work unchanged. A new `SearchedName` says which search is shown; any edit of the text clears it and filters the recent list again. | Strong |
| D6 | **The screen's three fixed sentences that say older payments are found by number are rewritten** (Finding DF1), not only the message spec Requirement 4 names. | Strong |
| D7 | **Personas's two sentences gain one clause**; when they are shown does not change (spec Requirement 5). | Strong |
| D8 | **Two slices**: the reader first (needs Docker), the screen and Personas second (no Docker). | Medium |

## Contents

1. Technical approach
2. Domain
3. Infrastructure
4. Presentation and the views
5. Texts
6. Testing strategy
7. Slices, sizes and test mapping
8. Findings
9. Threats and rollback
10. Parameters the spec left to design

## 1. Technical approach

Enter with a name in Cobros recientes calls the reader with what was typed. The reader cannot ask Postgres to ignore accents
(spec Finding F4), so it reads the printed names of every locatario recibo, folds them with the same `TextFold` every search
uses, keeps the collection ids whose name contains the folded text, and then reads those collections, their recibos and their
annulments exactly as `RecentAsync` does for the newest 50. The screen puts the rows in the list it already shows, under a
heading with the name. Nothing is written; no migration.

## 2. Domain

### 2.1 `IReciboReader` (modified), `Domain/Collection/IReciboReader.cs`

```csharp
/// <summary>
/// The payments whose locatario recibo's printed tenant name contains <paramref name="text"/>, ignoring case and accents,
/// newest first by when they were recorded, at most <paramref name="limit"/>. Fewer than two meaningful characters find nothing.
/// </summary>
Task<TenantSearchResult> SearchByTenantAsync(string text, int limit, CancellationToken ct = default);
```

### 2.2 `TenantSearchResult` **(new)**, same file

```csharp
/// <summary>A tenant search's payments, and whether more matched than were returned.</summary>
public sealed record TenantSearchResult(IReadOnlyList<RecentCollection> Collections, bool HasMore);
```

`RecentCollection` is reused unchanged.

## 3. Infrastructure

### 3.1 `ReciboReader.SearchByTenantAsync` **(new)**, `Infra/ReciboReader.cs`

1. `ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1)`. If `!AccountSearch.IsSearchable(text)`, return an empty result
   without a query (D4).
2. Read `(CollectionId, TenantName)` of every recibo whose `Copy` is `Locatario`, no tracking, only those two columns.
3. Keep the collection ids whose `TextFold.Fold(TenantName)` contains `TextFold.Fold(text)`, ordinal (spec Requirement 2).
   Only the locatario copy is read, so a payment cannot appear twice.
4. Read those collections ordered by `RecordedAt` descending, then `Id` descending (the recent list's order), `Take(limit + 1)`.
5. `HasMore` is whether `limit + 1` came back; build rows from the first `limit` with the shared mapping (3.2).

### 3.2 `ReciboReader.ToRecentAsync` **(new, private)**

The body of `RecentAsync` after its collections are read (recibos of those collections, their annulments, and the
`RecentCollection` per collection) moves here unchanged. `RecentAsync` becomes its query plus this call (D3).

### 3.3 `PerCallReciboReader` (modified), `Infra/PerCall/PerCallReciboReader.cs`

One delegating member, as for `RecentAsync`.

## 4. Presentation and the views

### 4.1 `RecentCollectionsViewModel` (modified), `Pres/Recibos/RecentCollectionsViewModel.cs`

- **`SearchedName`** `string?` (new, observable): what the shown results were searched for; null while the recent list shows.
- **`ListTitle`** (new, computed from `SearchedName`): "Cobros", or the results heading (§5).
- **`FooterText`** (new, computed): the recent list's footer, or the "only the 50 newest" note when `HasMore`, or null for
  results that all fit.
- **`FindAsync`** (modified): text that is not a number and not blank:
  - fewer than two letters folded → `FindMessage = ReciboSearch.TypeTwoLetters`, no call (D4);
  - otherwise → `SearchByTenantAsync(typed, Limit)`; on completion, `Recibo = null`, `Shown` holds the results, `SearchedName = typed`,
    `ListMessage` is `ReciboSearch.NoPaymentFor(typed)` when there are none, and `HasMore` is kept for `FooterText`.
- **`ApplyFilter`** (modified): first clears `SearchedName` and `HasMore`. It already runs on every edit of the text and after
  every reload, so typing again, emptying the search, or coming back from a voiding all show the recent list again (D5).
- Opening and voiding are untouched: results are `RecentEntry` rows in `Shown`.

### 4.2 `ReciboSearch` (modified), `Pres/Recibos/ReciboSearch.cs`

`NotAmongRecentByName` changes; `TypeTwoLetters`, `NoPaymentFor`, `ResultsFor`, `OnlyNewestFor` and `MinimumNameLength = 2`
are added (§5).

### 4.3 `RecentCollectionsView.xaml` (modified), `Desktop/Views/`

The card title binds `ListTitle`; the footer binds `FooterText` (hidden when null); the subtitle and the search hint get their
new text (§5, D6).

### 4.4 `PartiesViewModel` (modified), `Pres/Parties/PartiesViewModel.cs`

The confirmation at line 370 and `PartiesTexts.Corrected` at line 524 gain the clause in §5 (D7).

## 5. Texts

**Changed** (old → new):

| Where | Now | After |
|---|---|---|
| Cobros recientes, subtitle | Los 50 cobros más nuevos, con los dos números de recibo. Los anteriores se buscan por número. | Los 50 cobros más nuevos, con los dos números de recibo. Los anteriores se buscan por número o por inquilino. |
| Cobros recientes, hint under the search | El nombre busca entre los 50 más recientes, sin importar tildes ni mayúsculas. Un número con Enter se busca también entre los anteriores. | Mientras escribe, busca entre los 50 más recientes. Con Enter, busca el número o el inquilino entre todos los cobros. Sin importar tildes ni mayúsculas. |
| Cobros recientes, list footer | Se muestran los 50 más recientes. Los anteriores se encuentran por número de recibo. | Se muestran los 50 más recientes. Los anteriores se encuentran con Enter, por número o por inquilino. |
| A name with no match among the 50 | Entre los 50 más recientes no hay ningún cobro de "{nombre}". Para uno anterior, búsquelo por número de recibo. | Entre los 50 más recientes no hay ningún cobro de "{nombre}". Presione Enter para buscarlo entre todos los cobros. |
| Personas, confirmation | ¿Corregir los datos de {nombre}? Los recibos ya emitidos conservan lo que imprimieron. | ¿Corregir los datos de {nombre}? Los recibos ya emitidos conservan lo que imprimieron, y en Cobros recientes se buscan por ese nombre. |
| Personas, after saving | Se actualizaron los datos de identidad. Los recibos ya emitidos conservan lo que imprimieron. | Se actualizaron los datos de identidad. Los recibos ya emitidos conservan lo que imprimieron, y en Cobros recientes se buscan por ese nombre. |

**New:**

| Where | Text |
|---|---|
| Enter with one letter | Escriba al menos dos letras del nombre del inquilino. |
| Results heading | Cobros de "{nombre}" |
| No payment in the history | No hay ningún cobro de "{nombre}". |
| More than 50 matched | Se muestran los 50 cobros más recientes de "{nombre}". Escriba más del nombre para acotar. |

## 6. Testing strategy

Test first in each slice: the tests below are written, seen failing (a missing member is a compile failure, recorded as RED),
then made to pass.

- **Infrastructure** (`tests/Inmobiliaria.Infrastructure.Tests/ReciboReaderTests.cs`, Testcontainers, **Docker on**): pay
  for one tenant and then for others, and read with a small limit, so the match lies outside `RecentAsync` at that limit
  without seeding 51 payments; rename the tenant in `parties` before paying, so the real desk prints the name; change it after
  a payment; annul one; run as each role, as the existing tests in that file do. A text below two letters is read from an
  unreachable database, as `ANumberOutsideTheColumnsRange_ReturnsNothing_WithoutAQuery` does, to prove no query runs.
- **Presentation** (`tests/Inmobiliaria.Presentation.Tests/RecentCollectionsViewModelTests.cs` and `PartiesViewModelTests.cs`,
  `FakeReadPorts` gains the method and records its calls).
- **The guard is proven by making it fail**: with the fold removed from step 3, the accent test must fail; with `ApplyFilter`
  not clearing `SearchedName`, the "typing again" test must fail. Each is restored byte-identical.

## 7. Slices, sizes and test mapping

| Slice | Contents | Spec tests | Size | Needs |
|---|---|---|---|---|
| S1 | 2.1, 2.2, 3.1 to 3.3, `FakeReadPorts` member (so the solution builds) | 2, 3, 4, 7 | ~250 lines, half tests | **Docker** |
| S2 | 4.1 to 4.4, §5 | 1, 5, 6, 8, 9, 10 | ~300 lines, half tests | PRUEBA for Tomás's look |

S2 needs S1 merged. Each slice is one PR, in Tomás's usual rhythm.

## 8. Findings

| # | Finding | Consequence |
|---|---|---|
| DF1 | **Three fixed sentences of Cobros recientes promise "por número" only**: the subtitle (`RecentCollectionsView.xaml:64`), the hint (`:85`) and the footer (`:201`). The spec named only the message of Requirement 4. | D6; all four are in §5. Same intent as spec Decision 12, so no spec change. |
| DF2 | **`IReciboReader` has two implementations besides the real one**: `PerCallReciboReader` and the test fake in `FakeReadPorts.cs`. | Both gain the member in S1, or the solution does not build. |

## 9. Threats and rollback

- **Volume.** Step 2 reads every locatario recibo's name. At ten thousand payments that is two short columns per row,
  measured in milliseconds on the pooler; at a hundred thousand, revisit with `unaccent` and an index (spec Decision 10).
- **Rollback.** Nothing is stored, so reverting the PRs restores the old screen with no data to undo.

## 10. Parameters the spec left to design

| Parameter | Answer |
|---|---|
| The port's name and signature; the limit | D1, §2.1; the limit is a parameter, called with `Limit` (50) |
| Which columns are read; where fold and limit apply | §3.1 steps 2 to 4 |
| How "more than 50" is known | §3.1 step 4, `limit + 1` |
| The Spanish of every message | §5 |
| Searching while a recibo is open beside the list | A name search closes the open pair (`Recibo = null`) so its results are what the screen shows, as a number search replaces it today |
