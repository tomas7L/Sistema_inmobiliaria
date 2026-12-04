using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Inmobiliaria.Domain.Collection;
using Inmobiliaria.Presentation.Common;

namespace Inmobiliaria.Presentation.CashDesk;

/// <summary>
/// The cash desk's account search (spec Requirement 6): tenant, units, contract status, short id and
/// readiness for every result. An account that is not ready stays selectable, because the commit's own
/// refusal is what decides; readiness is shown so the operator is not surprised.
/// </summary>
public sealed partial class AccountPickerViewModel : ObservableObject
{
    /// <summary>Fewer characters than this are not searched (design D17).</summary>
    public const int MinimumSearchLength = 2;

    private readonly IAccountDirectory _directory;
    private readonly Func<AccountListing, Task> _onChosen;
    private readonly Func<bool> _canChoose;

    /// <param name="directory">The search.</param>
    /// <param name="onChosen">Receives the chosen account.</param>
    /// <param name="canChoose">False while the owner cannot take another account (a commit running).</param>
    public AccountPickerViewModel(
        IAccountDirectory directory, Func<AccountListing, Task> onChosen, Func<bool>? canChoose = null)
    {
        ArgumentNullException.ThrowIfNull(directory);
        ArgumentNullException.ThrowIfNull(onChosen);

        _directory = directory;
        _onChosen = onChosen;
        _canChoose = canChoose ?? (() => true);
        SearchCommand = new AsyncRelayCommand(SearchAsync, CanSearch);
        ClearCommand = new RelayCommand(Clear, () => !Runner.IsBusy);
        // Concurrent on purpose: a choice still waiting on a slow database must not hold the next one; the
        // owner cancels the earlier choice (S3b review).
        ChooseCommand = new AsyncRelayCommand<AccountRow>(
            ChooseAsync, row => row is not null && _canChoose(), AsyncRelayCommandOptions.AllowConcurrentExecutions);
        Live = new LiveSearch(LiveSearchAsync, () => Runner.IsBusy);
        Runner.PropertyChanged += OnRunnerChanged;
    }

    public OperationRunner Runner { get; } = new();

    /// <summary>The search while typing (see <see cref="LiveSearch"/>).</summary>
    public LiveSearch Live { get; }

    public ObservableCollection<AccountRow> Results { get; } = [];

    public IAsyncRelayCommand SearchCommand { get; }

    public IAsyncRelayCommand<AccountRow> ChooseCommand { get; }

    /// <summary>"Limpiar" and Esc: the search as it was when the screen opened. Off while a search runs.</summary>
    public IRelayCommand ClearCommand { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    private string _searchText = string.Empty;

    /// <summary>Set when a search found nothing; null otherwise.</summary>
    [ObservableProperty]
    private string? _noResultsMessage;

    /// <summary>"N cuentas encontradas" after a search that found some; null before one and when it found none.</summary>
    [ObservableProperty]
    private string? _resultsText;

    private bool CanSearch() => !Runner.IsBusy && SearchText.Trim().Length >= MinimumSearchLength;

    partial void OnSearchTextChanged(string value) => _ = Live.TypedAsync();

    /// <summary>
    /// The search while typing. Fewer than <see cref="MinimumSearchLength"/> characters empty the list instead of leaving the
    /// answer to a longer text under a shorter one.
    /// </summary>
    private Task LiveSearchAsync()
    {
        if (SearchText.Trim().Length >= MinimumSearchLength)
        {
            return SearchAsync();
        }

        Results.Clear();
        NoResultsMessage = null;
        ResultsText = null;
        return Task.CompletedTask;
    }

    private async Task SearchAsync()
    {
        Live.Cancel();
        if (!CanSearch())
        {
            return;
        }

        NoResultsMessage = null;
        var text = SearchText;
        var outcome = await Runner.RunAsync(() => _directory.SearchAsync(text));

        // Typed on while it ran: the search for the newer text brings the right answer.
        if (!outcome.Completed || SearchText != text)
        {
            return;
        }

        Results.Clear();
        foreach (var listing in outcome.Value!)
        {
            Results.Add(new AccountRow(listing));
        }

        NoResultsMessage = Results.Count == 0 ? "No se encontró ninguna cuenta." : null;
        ResultsText = Results.Count == 0 ? null : DeskTexts.AccountsFound(Results.Count);
    }

    private void Clear()
    {
        if (Runner.IsBusy)
        {
            // A running search would fill the list again when it answers.
            return;
        }

        SearchText = string.Empty;
        Live.Cancel();
        Results.Clear();
        NoResultsMessage = null;
        ResultsText = null;
        Runner.ErrorMessage = null;
    }

    private Task ChooseAsync(AccountRow? row) =>
        row is null || !_canChoose() ? Task.CompletedTask : _onChosen(row.Listing);

    private void OnRunnerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OperationRunner.IsBusy))
        {
            SearchCommand.NotifyCanExecuteChanged();
            ClearCommand.NotifyCanExecuteChanged();
        }
    }
}

/// <summary>One search result as the operator reads it.</summary>
public sealed class AccountRow
{
    public AccountRow(AccountListing listing)
    {
        ArgumentNullException.ThrowIfNull(listing);

        Listing = listing;
        Problems = CashDesk.ReadinessText.Problems(listing.Readiness);
    }

    public AccountListing Listing { get; }

    public string Tenants => Listing.Tenants;

    /// <summary>The avatar's two letters.</summary>
    public string Initials => DeskTexts.Initials(Listing.Tenants);

    public string Lessors => Listing.Lessors;

    public string Units => Listing.Units;

    public string ShortId => Listing.ContractShortId;

    public string StatusText => Formats.Status(Listing.Status);

    /// <summary>The contract's status, for the chip's colour.</summary>
    public Domain.Leasing.ContractStatus Status => Listing.Status;

    public bool IsReady => Listing.Readiness.IsReady;

    public string ReadinessText => IsReady ? CashDesk.ReadinessText.Ready : CashDesk.ReadinessText.NotReady;

    /// <summary>Each missing gate with what to do; empty when ready.</summary>
    public IReadOnlyList<string> Problems { get; }

    /// <summary>Information only: a missing cutover date never blocks (spec Decision 21).</summary>
    public string CutoverText => Listing.CutoverDate is { } date
        ? "Fecha de corte: " + Formats.Date(date)
        : "Sin fecha de corte (informativo)";
}
