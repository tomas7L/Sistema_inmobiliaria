# Tasks: busqueda-de-cobros-por-inquilino

Spec `spec.md`, design `design.md`, both in this folder. Two slices (design §7). Each task is checked only after its outcome
and checks were observed; deviations are written beside the task.

## Phase 0: Documents

- [x] 0.1 Spec written 2026-11-30; Tomás approved it except Decision 13, which he asked for (a warning in Personas) and which
  was added the same day. Reading extract `lectura-spec-busqueda-de-cobros-por-inquilino.md` (root, local).
- [x] 0.2 Design written and approved by Tomás 2026-11-30. Reading extract `lectura-design-busqueda-de-cobros-por-inquilino.md`.
- [x] 0.3 **Correction 2026-11-30, found while writing S1's tests:** a contract has exactly one tenant
  (`ux_contract_parties_one_tenant`, `gestion-de-alquileres` Decision 34), so spec Finding F2, its "two tenants" scenario and
  test 2's wording were corrected, and the design's testing note with them. The reading extract was regenerated (version 3).

## Phase 1: S1, the reader (Docker on)

- [x] 1.1 **[Second inspection, read-only]** `IReciboReader.cs`, `ReciboReader.cs:75-112`, `PerCallReciboReader.cs:27-28`,
  `FakeReadPorts.cs` still as the design read them. Done 2026-11-30 at `4bba974`.
- [x] 1.2 **[RED]** Spec tests 2, 3, 4 and 7 in `ReciboReaderTests.cs`; they fail to compile without the member. 8 compile
  errors, all the missing `SearchByTenantAsync`. Names are printed by renaming the tenant in `parties` before the real desk
  pays; "older than the newest" is shown with a limit of 2 instead of seeding 51 payments; below two letters is read from an
  unreachable database, proving no query runs.
- [x] 1.3 **[GREEN]** `TenantSearchResult`, `IReciboReader.SearchByTenantAsync`, `ReciboReader` (3.1, 3.2 shared mapping),
  `PerCallReciboReader`, `FakeReadPorts`. Existing `RecentAsync` tests still pass. `ReciboReaderTests` 17 passed, 0 skipped
  (Docker on); build 0 warnings.
- [x] 1.4 **[Guard]** Remove the fold in step 3: the accent test fails; restore byte-identical. Done: 4 of the 7 search tests
  failed; restored.
- [x] 1.5 **[Handover]** Full suite with Docker on (Infrastructure included), build 0 warnings, `has-pending-model-changes`
  says no changes. Commit and PR texts to Tomás. Done 2026-11-30: Domain 867, Presentation 889, Infrastructure 965 (7 new),
  0 failed, 0 skipped, Infrastructure in 4 m 13 s; TIME_WAIT 603 before, 5,301 after; the model matches the last migration.

## Phase 2: S2, the screen and Personas (no Docker)

- [x] 2.1 **[Second inspection, read-only]** S1 merged (#181, `dcdfa38`); `RecentCollectionsViewModel.cs`, `ReciboSearch.cs`,
  `RecentCollectionsView.xaml:64,85,119,201`, `PartiesViewModel.cs:370,524` as the design read them.
- [x] 2.2 **[RED]** Spec tests 1, 5, 6, 8, 9 and 10 in `RecentCollectionsViewModelTests.cs` and `PartiesViewModelTests.cs`.
  11 compile errors (`SearchedName`, `ListTitle`, `FooterText`); the two Personas texts and the "nothing among the 50" text
  failed on their wording. `EnterOnAName_LeavesTheFilterAsTheAnswer` was replaced on purpose: Enter on a name now searches
  the history (spec Requirement 1). Added a test for design §10 (a name search closes the pair on screen).
- [x] 2.3 **[GREEN]** Design 4.1, 4.2, 4.4 and the texts of §5. Presentation 895 passed.
- [x] 2.4 **[Guard]** `ApplyFilter` not clearing `SearchedName`: the "typing again" test fails; restore byte-identical. Done: 1
  failed; restored.
- [x] 2.5 **[View]** Design 4.3; build 0 warnings; Domain and Presentation suites. Domain 867, Presentation 895, 0 skipped.
- [x] 2.6 **[Handover]** Tomás checks on PRUEBA: Enter with "pru" finds "Prueba, Maria"'s payments; one letter asks for two;
  typing again brings the recent list back; the Personas confirmation shows the new clause (cancel it). Commit and PR texts.
  Done 2026-11-30 with captures: "pru" filtered, then Enter titled the list "Cobros de "pru"" with the four payments and three
  annulled flagged; "m" asked for two letters; "zzz" said "No hay ningún cobro de "zzz"." with no list; the Personas
  confirmation for "Gomez, Raúl" ended with the new clause. "Typing again" not captured (on PRUEBA its results equal the
  filter, so only the title changes); covered by tests 9 and the guard.
- [x] 2.7 Archive the change: merge its spec into `openspec/specs/cash-desk/spec.md` Requirement 13. Done 2026-11-30 after #182
  (`45e384c`); see `archive-report.md`.
