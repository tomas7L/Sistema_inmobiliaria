using Inmobiliaria.Domain.Collection;
using Inmobiliaria.Domain.Leasing;
using Inmobiliaria.Domain.Parties;
using Inmobiliaria.Presentation.CashDesk;
using Inmobiliaria.Presentation.Common;
using Inmobiliaria.Presentation.Contracts;
using Inmobiliaria.Presentation.Parties;
using Inmobiliaria.Presentation.Recibos;
using Inmobiliaria.Presentation.Tests.Fakes;

namespace Inmobiliaria.Presentation.Tests;

/// <summary>
/// Searching while typing (Tomás, 2026-12-03: "a medida que voy tipeando, me vaya tirando sugerencias"): every search box
/// searches by itself once the operator stops typing, Enter still searches at once, and an answer to text no longer typed
/// is never shown.
/// </summary>
public class LiveSearchTests
{
    private static (LiveSearch Live, ManualPause Pause, List<int> Runs) Built(Func<bool>? isBusy = null)
    {
        var runs = new List<int>();
        var pause = new ManualPause();
        var live = new LiveSearch(() =>
        {
            runs.Add(runs.Count + 1);
            return Task.CompletedTask;
        }, isBusy ?? (() => false))
        {
            Pause = pause.WaitAsync,
        };
        return (live, pause, runs);
    }

    [Fact]
    public void Typing_SearchesOnlyOnceThePauseEnds()
    {
        var (live, pause, runs) = Built();

        _ = live.TypedAsync();
        Assert.Empty(runs);

        pause.Elapse();
        Assert.Single(runs);
    }

    [Fact]
    public void AKeyBeforeThePauseEnds_StartsItAgain_AndOnlyTheLastSearches()
    {
        var (live, pause, runs) = Built();

        var first = live.TypedAsync();
        _ = live.TypedAsync();

        Assert.True(first.IsCompleted);
        Assert.Equal(2, pause.Count);
        pause.Elapse();
        Assert.Single(runs);
    }

    [Fact]
    public void WhileAnotherOperationRuns_ItWaitsAnotherPause_ThenSearches()
    {
        var busy = true;
        var (live, pause, runs) = Built(() => busy);

        _ = live.TypedAsync();
        pause.Elapse();
        Assert.Empty(runs);
        Assert.Equal(2, pause.Count);

        busy = false;
        pause.Elapse();
        Assert.Single(runs);
    }

    [Fact]
    public void Cancel_DropsThePendingSearch()
    {
        var (live, pause, runs) = Built();

        _ = live.TypedAsync();
        live.Cancel();
        pause.Elapse();

        Assert.Empty(runs);
    }

    // Personas

    private static PartyListing Person(string last) => new(Guid.NewGuid(), "Raúl", last, null, null, null, null, null);

    [Fact]
    public void Personas_TypingSearches_WithoutEnter()
    {
        var registry = new FakePartyRegistry { Persons = [Person("Gómez")] };
        var pause = new ManualPause();
        var parties = new PartiesViewModel(registry);
        parties.Live.Pause = pause.WaitAsync;

        parties.SearchText = "ra";
        Assert.Empty(registry.Searches);

        pause.Elapse();
        Assert.Equal(["ra"], registry.Searches);
        Assert.Single(parties.Persons);
    }

    [Fact]
    public async Task Personas_EnterStillSearchesAtOnce_AndDropsThePendingOne()
    {
        var registry = new FakePartyRegistry();
        var pause = new ManualPause();
        var parties = new PartiesViewModel(registry);
        parties.Live.Pause = pause.WaitAsync;

        parties.SearchText = "ra";
        await parties.SearchCommand.ExecuteAsync(null);
        pause.Elapse();

        Assert.Equal(["ra"], registry.Searches);
    }

    [Fact]
    public async Task Personas_AnAnswerToTextNoLongerTyped_IsNotShown()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<PartyListing>>();
        var registry = new GatedPartyRegistry(gate.Task);
        var parties = new PartiesViewModel(registry);
        parties.Live.Pause = new ManualPause().WaitAsync;

        parties.SearchText = "ra";
        var search = parties.SearchCommand.ExecuteAsync(null);
        parties.SearchText = "rau";
        gate.SetResult([Person("Gómez")]);
        await search;

        Assert.Empty(parties.Persons);
    }

    // Contratos

    [Fact]
    public void Contratos_TypingSearches_WithoutEnter()
    {
        var registry = new FakeContractRegistry { Contracts = [FakeContractRegistry.Saved] };
        var pause = new ManualPause();
        var contracts = new ContractsViewModel(registry);
        contracts.Live.Pause = pause.WaitAsync;

        contracts.SearchText = "pe";
        Assert.Empty(registry.Lists);

        pause.Elapse();
        Assert.Equal([("pe", (ContractStatus?)null)], registry.Lists);
        Assert.Single(contracts.Contracts);
    }

    // Caja de cobranza

    private static AccountListing Account() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "1a2b3c4d", "Demaría, Ana", "Gómez, Juan", "San Martín 45, Sunchales",
            ContractStatus.Active, null, new AccountReadiness(true, false, true));

    [Fact]
    public void Caja_TypingTwoLettersSearches_WithoutEnter()
    {
        var directory = new FakeAccountDirectory { Listings = [Account()] };
        var pause = new ManualPause();
        var picker = new AccountPickerViewModel(directory, _ => Task.CompletedTask);
        picker.Live.Pause = pause.WaitAsync;

        picker.SearchText = "de";
        Assert.Empty(directory.Searches);

        pause.Elapse();
        Assert.Equal(["de"], directory.Searches);
        Assert.Single(picker.Results);
    }

    [Fact]
    public async Task Caja_ErasingBelowTwoLetters_ClearsTheResults_WithoutSearching()
    {
        var directory = new FakeAccountDirectory { Listings = [Account()] };
        var pause = new ManualPause();
        var picker = new AccountPickerViewModel(directory, _ => Task.CompletedTask);
        picker.Live.Pause = pause.WaitAsync;
        picker.SearchText = "de";
        await picker.SearchCommand.ExecuteAsync(null);

        picker.SearchText = "d";
        pause.Elapse();

        Assert.Equal(["de"], directory.Searches);
        Assert.Empty(picker.Results);
        Assert.Null(picker.ResultsText);
        Assert.Null(picker.NoResultsMessage);
    }

    [Fact]
    public async Task Caja_AnAnswerToTextNoLongerTyped_IsNotShown()
    {
        var gate = new TaskCompletionSource();
        var directory = new FakeAccountDirectory { Listings = [Account()], Gate = gate.Task };
        var picker = new AccountPickerViewModel(directory, _ => Task.CompletedTask);
        picker.Live.Pause = new ManualPause().WaitAsync;

        picker.SearchText = "de";
        var search = picker.SearchCommand.ExecuteAsync(null);
        picker.SearchText = "dem";
        gate.SetResult();
        await search;

        Assert.Empty(picker.Results);
    }

    // Cobros recientes

    [Fact]
    public void CobrosRecientes_TypingAName_SearchesEveryPayment_WithoutEnter()
    {
        var reader = new FakeReciboReader();
        var pause = new ManualPause();
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        recent.Live.Pause = pause.WaitAsync;

        recent.NumberText = "ra";
        Assert.Empty(reader.TenantSearches);

        pause.Elapse();
        Assert.Equal([("ra", RecentCollectionsViewModel.Limit)], reader.TenantSearches);
        Assert.Equal("ra", recent.SearchedName);
    }

    [Theory]
    [InlineData("243")]
    [InlineData("r")]
    [InlineData("")]
    public void CobrosRecientes_ANumberOrOneLetter_IsNotSearchedWhileTyping(string typed)
    {
        var reader = new FakeReciboReader();
        var pause = new ManualPause();
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        recent.Live.Pause = pause.WaitAsync;

        recent.NumberText = "x" + typed;
        recent.NumberText = typed;
        pause.Elapse();

        Assert.Empty(reader.TenantSearches);
        Assert.Null(recent.FindMessage);
    }

    [Fact]
    public async Task CobrosRecientes_ANameAnswerToTextNoLongerTyped_IsNotShown()
    {
        var gate = new TaskCompletionSource();
        var reader = new GatedReciboReader(gate.Task);
        var recent = new RecentCollectionsViewModel(reader, _ => Task.CompletedTask);
        recent.Live.Pause = new ManualPause().WaitAsync;

        recent.NumberText = "ra";
        var find = recent.FindCommand.ExecuteAsync(null);
        recent.NumberText = "rau";
        gate.SetResult();
        await find;

        Assert.Null(recent.SearchedName);
    }

    private sealed class GatedPartyRegistry(Task<IReadOnlyList<PartyListing>> answer) : IPartyRegistry
    {
        public Task<IReadOnlyList<PartyListing>> SearchAsync(string? text, CancellationToken ct = default) => answer;

        public Task<PartyResult> CreateAsync(PartyDraft draft, bool acceptNoIdentifier, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<PartyResult> CorrectAsync(Guid partyId, PartyDraft draft, bool acceptNoIdentifier, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class GatedReciboReader(Task gate) : IReciboReader
    {
        private readonly FakeReciboReader _inner = new();

        public Task<IssuedPayment?> FindByNumberAsync(long reciboNumber, CancellationToken ct = default) => _inner.FindByNumberAsync(reciboNumber, ct);

        public Task<IssuedPayment?> GetByCollectionAsync(Guid collectionId, CancellationToken ct = default) => _inner.GetByCollectionAsync(collectionId, ct);

        public Task<IReadOnlyList<RecentCollection>> RecentAsync(int limit, CancellationToken ct = default) => _inner.RecentAsync(limit, ct);

        public async Task<TenantSearchResult> SearchByTenantAsync(string text, int limit, CancellationToken ct = default)
        {
            await gate;
            return new TenantSearchResult([], HasMore: false);
        }
    }
}
