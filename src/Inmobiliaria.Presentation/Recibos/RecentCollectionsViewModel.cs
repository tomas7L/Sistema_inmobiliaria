using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Inmobiliaria.Domain.Collection;
using Inmobiliaria.Domain.Shared;
using Inmobiliaria.Presentation.Common;
using Inmobiliaria.Presentation.Printing;

namespace Inmobiliaria.Presentation.Recibos;

/// <summary>
/// The recent collections (spec Requirement 13, design D19): the newest 50, each with both numbers, the tenant,
/// the period, the received and recorded dates and whether it is annulled; a pair found by either printed
/// number; an entry opened as issued, or handed to the voiding screen. Both roles use it.
/// </summary>
public sealed partial class RecentCollectionsViewModel : ObservableObject
{
    /// <summary>How many collections the list holds (design D19); older ones are found by number.</summary>
    public const int Limit = 50;

    private readonly IReciboReader _reader;
    private readonly Func<Guid, Task> _onVoid;
    private readonly ReciboPrinting? _printing;

    /// <param name="reader">The recibo reader.</param>
    /// <param name="onVoid">Hands a collection to the voiding screen.</param>
    /// <param name="canVoid">False when there is no voiding screen (invalid recargo terms, D16).</param>
    /// <param name="printing">What the recibo display prints with, or null for no Print.</param>
    public RecentCollectionsViewModel(
        IReciboReader reader, Func<Guid, Task> onVoid, bool canVoid = true, ReciboPrinting? printing = null)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(onVoid);

        _reader = reader;
        _onVoid = onVoid;
        CanVoid = canVoid;
        _printing = printing;
        LoadCommand = new AsyncRelayCommand(LoadAsync, () => !Runner.IsBusy);
        FindCommand = new AsyncRelayCommand(FindAsync, () => !Runner.IsBusy);
        OpenCommand = new AsyncRelayCommand<RecentEntry>(OpenAsync, entry => entry is not null && !Runner.IsBusy);
        BackToListCommand = new RelayCommand(() =>
        {
            Recibo = null;
            FindMessage = null;
        });
        VoidShownCommand = new AsyncRelayCommand(
            () => Recibo is { } shown ? _onVoid(shown.Payment.CollectionId) : Task.CompletedTask,
            () => CanVoid && Recibo is { IsAnnulled: false });
        VoidCommand = new AsyncRelayCommand<RecentEntry>(
            entry => entry is null ? Task.CompletedTask : _onVoid(entry.CollectionId),
            entry => CanVoid && entry is { IsAnnulled: false });
        Live = new LiveSearch(LiveFindAsync, () => Runner.IsBusy);
        Runner.PropertyChanged += OnRunnerChanged;
    }

    public OperationRunner Runner { get; } = new();

    /// <summary>The tenant search while typing (see <see cref="LiveSearch"/>); a number still waits for Enter.</summary>
    public LiveSearch Live { get; }

    /// <summary>Whether a voiding screen exists to hand entries to.</summary>
    public bool CanVoid { get; }

    public ObservableCollection<RecentEntry> Entries { get; } = [];

    /// <summary>
    /// The entries the typed text matches (canvas "CajaRecientes"): digits by either recibo number, anything else by tenant; all of
    /// them with nothing typed.
    /// </summary>
    public ObservableCollection<RecentEntry> Shown { get; } = [];

    /// <summary>True while a pair is shown in place of the list.</summary>
    public bool IsViewing => Recibo is not null;

    /// <summary>"Volver a la lista".</summary>
    public IRelayCommand BackToListCommand { get; }

    /// <summary>Hands the pair on screen to the voiding screen; an annulled pair offers no voiding.</summary>
    public IAsyncRelayCommand VoidShownCommand { get; }

    public IAsyncRelayCommand LoadCommand { get; }

    public IAsyncRelayCommand FindCommand { get; }

    public IAsyncRelayCommand<RecentEntry> OpenCommand { get; }

    /// <summary>Hands a live entry to the voiding screen; an annulled one offers no voiding.</summary>
    public IAsyncRelayCommand<RecentEntry> VoidCommand { get; }

    [ObservableProperty]
    private string _numberText = string.Empty;

    [ObservableProperty]
    private string? _findMessage;

    /// <summary>
    /// What the shown tenant search was for (busqueda-de-cobros-por-inquilino design 4.1); null while the list shows the recent
    /// collections. Any edit of the search clears it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ListTitle), nameof(FooterText))]
    private string? _searchedName;

    /// <summary>Whether the shown tenant search matched more payments than the list holds.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FooterText))]
    private bool _hasMore;

    /// <summary>"Cobros", or the heading of a tenant search's results.</summary>
    public string ListTitle => SearchedName is { } name ? ReciboSearch.ResultsFor(name) : "Cobros";

    /// <summary>The recent list's footer; for results, the "only the newest 50" note when more matched, or nothing.</summary>
    public string? FooterText => SearchedName switch
    {
        null => ReciboSearch.RecentFooter,
        { } name when HasMore => ReciboSearch.OnlyNewestFor(name),
        _ => null,
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsViewing))]
    private ReciboViewModel? _recibo;

    /// <summary>Why the filtered list is empty: no recent recibo starts with the number, or no recent tenant has the name. Null otherwise.</summary>
    [ObservableProperty]
    private string? _listMessage;

    partial void OnReciboChanged(ReciboViewModel? value) => VoidShownCommand.NotifyCanExecuteChanged();

    // Typing clears the answer of an earlier Enter, which spoke of a number no longer typed (seen live, 2026-11-30).
    partial void OnNumberTextChanged(string value)
    {
        FindMessage = null;
        ApplyFilter();
        _ = Live.TypedAsync();
    }

    private void ApplyFilter()
    {
        var typed = NumberText.Trim();
        Shown.Clear();
        ListMessage = null;
        SearchedName = null;
        HasMore = false;

        if (typed.Length == 0)
        {
            foreach (var entry in Entries)
            {
                Shown.Add(entry);
            }

            return;
        }

        // A name filters by tenant, as the canvas does, folded as every search is (Tomás, 2026-11-30).
        if (!ReciboSearch.TryParse(typed, out _))
        {
            var name = TextFold.Fold(typed);
            foreach (var entry in Entries.Where(e => TextFold.Fold(e.Tenant).Contains(name, StringComparison.Ordinal)))
            {
                Shown.Add(entry);
            }

            if (Shown.Count == 0)
            {
                ListMessage = ReciboSearch.NotAmongRecentByName(typed);
            }

            return;
        }

        foreach (var entry in Entries.Where(e =>
                     e.LocatarioNumber.ToString(CultureInfo.InvariantCulture).StartsWith(typed, StringComparison.Ordinal) ||
                     e.PropietarioNumber.ToString(CultureInfo.InvariantCulture).StartsWith(typed, StringComparison.Ordinal)))
        {
            Shown.Add(entry);
        }

        if (Shown.Count == 0)
        {
            ListMessage = ReciboSearch.NotAmongRecent(typed);
        }
    }

    private async Task LoadAsync()
    {
        var outcome = await Runner.RunAsync(() => _reader.RecentAsync(Limit));
        if (!outcome.Completed)
        {
            return;
        }

        Entries.Clear();
        foreach (var entry in outcome.Value!)
        {
            Entries.Add(new RecentEntry(entry));
        }

        ApplyFilter();
    }

    private async Task FindAsync()
    {
        Live.Cancel();
        FindMessage = null;
        if (!ReciboSearch.TryParse(NumberText, out var number))
        {
            // An empty search asks for a number (seen live, 2026-11-30); a name searches every payment
            // (busqueda-de-cobros-por-inquilino spec Requirement 1).
            if (string.IsNullOrWhiteSpace(NumberText))
            {
                Recibo = null;
                FindMessage = ReciboSearch.TypeANumber;
                return;
            }

            await SearchByTenantAsync(NumberText.Trim());
            return;
        }

        var outcome = await Runner.RunAsync(() => _reader.FindByNumberAsync(number));
        if (!outcome.Completed)
        {
            return;
        }

        Recibo = outcome.Value is { } payment ? new ReciboViewModel(payment, _printing) : null;
        FindMessage = outcome.Value is null ? ReciboSearch.NotFound(number) : null;

        // Enter has answered for every recibo, so the list no longer asks for it.
        if (outcome.Value is null)
        {
            ListMessage = null;
        }
    }

    /// <summary>
    /// The search while typing: a name of two letters or more searches every payment, as Enter does. A number does not, because
    /// the list already filters by it as it is typed and Enter finds the exact one; and nothing here asks for more letters.
    /// </summary>
    private Task LiveFindAsync()
    {
        var typed = NumberText.Trim();
        return !ReciboSearch.TryParse(typed, out _) && TextFold.Fold(typed).Length >= ReciboSearch.MinimumNameLength
            ? SearchByTenantAsync(typed)
            : Task.CompletedTask;
    }

    private async Task SearchByTenantAsync(string name)
    {
        if (TextFold.Fold(name).Length < ReciboSearch.MinimumNameLength)
        {
            FindMessage = ReciboSearch.TypeTwoLetters;
            return;
        }

        var outcome = await Runner.RunAsync(() => _reader.SearchByTenantAsync(name, Limit));

        // Typed on while it ran: the list already shows the newer text, and its own search follows.
        if (!outcome.Completed || NumberText.Trim() != name)
        {
            return;
        }

        Recibo = null;
        Shown.Clear();
        foreach (var collection in outcome.Value!.Collections)
        {
            Shown.Add(new RecentEntry(collection));
        }

        SearchedName = name;
        HasMore = outcome.Value.HasMore;
        ListMessage = Shown.Count == 0 ? ReciboSearch.NoPaymentFor(name) : null;
    }

    private async Task OpenAsync(RecentEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        FindMessage = null;
        var outcome = await Runner.RunAsync(() => _reader.GetByCollectionAsync(entry.CollectionId));
        if (outcome.Completed)
        {
            Recibo = outcome.Value is { } payment ? new ReciboViewModel(payment, _printing) : null;
        }
    }

    private void OnRunnerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OperationRunner.IsBusy))
        {
            LoadCommand.NotifyCanExecuteChanged();
            FindCommand.NotifyCanExecuteChanged();
            OpenCommand.NotifyCanExecuteChanged();
        }
    }
}

/// <summary>One line of the recent collections.</summary>
public sealed class RecentEntry
{
    public RecentEntry(RecentCollection collection)
    {
        ArgumentNullException.ThrowIfNull(collection);

        CollectionId = collection.CollectionId;
        LocatarioNumber = collection.LocatarioNumber;
        PropietarioNumber = collection.PropietarioNumber;
        NumbersText = $"N° {collection.LocatarioNumber} / {collection.PropietarioNumber}";
        Tenant = collection.Tenant;
        PeriodText = Formats.Period(collection.Period);
        ReceivedOnText = Formats.Date(collection.ReceivedOn);
        // The reader hands the recorded time over already in the agency's zone.
        RecordedText = collection.RecordedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        IsAnnulled = collection.IsAnnulled;
        AnnulledText = collection.IsAnnulled ? "ANULADO" : string.Empty;
    }

    public Guid CollectionId { get; }

    public long LocatarioNumber { get; }

    public long PropietarioNumber { get; }

    public string NumbersText { get; }

    public string Tenant { get; }

    public string PeriodText { get; }

    public string ReceivedOnText { get; }

    public string RecordedText { get; }

    public bool IsAnnulled { get; }

    public string AnnulledText { get; }
}
