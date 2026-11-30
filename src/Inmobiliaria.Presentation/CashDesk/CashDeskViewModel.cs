using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Inmobiliaria.Domain.Accounts;
using Inmobiliaria.Domain.Collection;
using Inmobiliaria.Domain.Leasing;
using Inmobiliaria.Presentation.Common;
using Inmobiliaria.Presentation.Printing;
using Inmobiliaria.Presentation.Recibos;
using Inmobiliaria.Presentation.Shell;

namespace Inmobiliaria.Presentation.CashDesk;

/// <summary>Where the desk is in a payment (design section 7.1).</summary>
public enum DeskState
{
    NoAccount,
    Owed,
    Ready,
    Summary,
    Committing,
    Issued,
    Refused,
    Stale,
    Failed,
}

/// <summary>
/// The four steps Mateo's canvas draws (Caja, CajaCobro, CajaResumen, CajaRecibos): which one the screen shows. Derived from
/// the desk's state; it decides nothing about the payment.
/// </summary>
public enum DeskStep
{
    /// <summary>The search: no account yet, or the operator asked to change it.</summary>
    Account,

    /// <summary>The payment's inputs and figures; also where a refused, stale or failed commit lands.</summary>
    Data,

    /// <summary>The summary, until the commit ends.</summary>
    Confirm,

    /// <summary>The payment was issued.</summary>
    Receipts,
}

/// <summary>The exact preview and request the summary was built from; the commit sends this pair.</summary>
public sealed record DeskSummary(CollectionPreview Preview, CollectionRequest Request);

/// <summary>
/// The cash desk (spec Requirements 7 to 11, design sections 7.1 to 7.4). Every figure on screen comes from the
/// domain's preview; nothing here computes money. Choosing an account previews it with a handed amount of 0
/// (the "what is owed" step); any input change previews again, latest-wins (D23). The commit sends the exact
/// pair the summary showed, once, and never retries: a stale or concurrent refusal previews once more and
/// shows what changed. Every operation goes through <see cref="OperationRunner"/>.
/// </summary>
public sealed partial class CashDeskViewModel : ObservableObject, IPendingWork
{
    private readonly ICollectionDesk _desk;
    private readonly IAccountDirectory _directory;
    private readonly IDueAdjustmentQuery _adjustments;
    private readonly IReciboReader _reader;
    private readonly IAgencyClock _clock;
    private readonly ReciboPrinting? _printing;
    private readonly Func<Guid, Task>? _openContract;
    private readonly Func<long, Task>? _findInRecent;

    private IReadOnlyList<string> _adjustmentWarnings = [];
    private long? _unshownLocatarioNumber;
    private CollectionRequest? _previewRequest;
    private CancellationTokenSource? _previewCancellation;
    private int _previewVersion;
    private CancellationTokenSource? _selectionCancellation;
    private int _selectionVersion;
    private bool _resettingInputs;
    private bool _committing;
    private bool _inputsChangedDuringCommit;
    private string? _periodProblem;
    private string? _receivedOnProblem;

    public CashDeskViewModel(
        ICollectionDesk desk,
        IAccountDirectory directory,
        IDueAdjustmentQuery adjustments,
        IReciboReader reader,
        IAgencyClock clock,
        ReciboPrinting? printing = null,
        Func<Guid, Task>? openContract = null,
        Func<long, Task>? findInRecent = null)
    {
        ArgumentNullException.ThrowIfNull(desk);
        ArgumentNullException.ThrowIfNull(directory);
        ArgumentNullException.ThrowIfNull(adjustments);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(clock);

        _desk = desk;
        _directory = directory;
        _adjustments = adjustments;
        _reader = reader;
        _clock = clock;
        _printing = printing;
        _openContract = openContract;
        _findInRecent = findInRecent;

        Picker = new AccountPickerViewModel(directory, ChooseAccountAsync, () => !_committing);
        ContinueCommand = new AsyncRelayCommand(ContinueAsync, CanContinue);
        CommitCommand = new AsyncRelayCommand(CommitAsync, CanCommit);
        BackToDataCommand = new AsyncRelayCommand(BackToDataAsync, CanGoBackToData);
        ChangeAccountCommand = new RelayCommand(() => IsChoosingAccount = true, CanChangeAccount);
        OpenContractCommand = new AsyncRelayCommand(
            () => Account is { } account && _openContract is { } open ? open(account.ContractId) : Task.CompletedTask,
            () => IsContractOffered);
        FindInRecentCommand = new AsyncRelayCommand(
            () => _unshownLocatarioNumber is { } number && _findInRecent is { } find ? find(number) : Task.CompletedTask,
            () => _findInRecent is not null && _unshownLocatarioNumber is not null);
        Runner.PropertyChanged += OnRunnerChanged;
    }

    public AccountPickerViewModel Picker { get; }

    public OperationRunner Runner { get; } = new();

    /// <summary>An operation running, or a summary shown and not committed: what Cerrar sesión warns about (12.3d).</summary>
    public string? PendingWork =>
        Runner.IsBusy ? PendingWorkTexts.OperationRunning
        : Summary is not null ? PendingWorkTexts.CobroNotConfirmed
        : null;

    public IAsyncRelayCommand ContinueCommand { get; }

    public IAsyncRelayCommand CommitCommand { get; }

    /// <summary>"Volver y corregir": withdraws the summary and keeps every input, so the same figures can be continued again.</summary>
    public IAsyncRelayCommand BackToDataCommand { get; }

    /// <summary>"Cambiar cuenta" and "Cobrar otra cuenta": the search again. The account stays until another is chosen.</summary>
    public IRelayCommand ChangeAccountCommand { get; }

    /// <summary>
    /// "Ir a Contratos" (canvas "CajaErrBloqueo", task 12.3d): opens the contract of an account blocked by its missing honorarios
    /// rate, the one block fixed in the contract. Offered only for it, and only with a contracts screen to open.
    /// </summary>
    public IAsyncRelayCommand OpenContractCommand { get; }

    public bool IsContractOffered => _openContract is not null && Account is { Readiness.RateEntered: false };

    /// <summary>
    /// "Buscar en Cobros recientes" (canvas "CajaErrRecibos", task 12.3d): a payment recorded whose recibos could not be shown is
    /// opened there by its locatario number. Offered only then.
    /// </summary>
    public IAsyncRelayCommand FindInRecentCommand { get; }

    /// <summary>Whether a Cobros recientes screen exists to search in.</summary>
    public bool IsRecentOffered => _findInRecent is not null;

    /// <summary>The step the screen shows.</summary>
    public DeskStep Step =>
        IsChoosingAccount || Account is null ? DeskStep.Account
        : State == DeskState.Issued ? DeskStep.Receipts
        : Summary is not null ? DeskStep.Confirm
        : DeskStep.Data;

    /// <summary>The chosen account as the search's card reads it, for step two's header; null with no account.</summary>
    public AccountRow? AccountCard => Account is { } account ? new AccountRow(account) : null;

    /// <summary>The chosen account's two letters for its avatar.</summary>
    public string AccountInitials => Account is { } account ? DeskTexts.Initials(account.Tenants) : string.Empty;

    /// <summary>
    /// Whether the typed amount equals the period's balance, for a preview that answers the current inputs; null with no amount
    /// typed, an amount that is not a number, or no such preview yet.
    /// </summary>
    public bool? AmountMatches =>
        HandedTyped && InputProblem is null && _previewRequest is not null && Preview is { } preview
            ? preview.Refusal != CollectionRefusal.AmountNotTotal
            : null;

    /// <summary>The chip beside "Continuar al resumen"; after "La cuenta cambió" it names the new balance.</summary>
    public string? AmountCheckText => AmountMatches switch
    {
        null => null,
        true => DeskTexts.AmountMatches,
        false when State == DeskState.Stale => DeskTexts.AmountDoesNotMatchNewBalance(Preview!.LedgerFigure),
        false => DeskTexts.AmountDoesNotMatch,
    };

    /// <summary>The preview the latest input change started; tests and the view can await it.</summary>
    public Task PreviewInFlight { get; private set; } = Task.CompletedTask;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Step), nameof(AmountCheckText))]
    private DeskState _state = DeskState.NoAccount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Step), nameof(AccountInitials), nameof(AccountCard))]
    private AccountListing? _account;

    /// <summary>True after "Cambiar cuenta" until an account is chosen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Step))]
    private bool _isChoosingAccount;

    // ---- Inputs: each change withdraws the summary and previews again ----

    /// <summary>The month to settle, or null for the domain's default. Only the year and month are used.</summary>
    [ObservableProperty]
    private DateTime? _namedPeriod;

    /// <summary>A received date the operator typed; null means the agency's today (D21).</summary>
    [ObservableProperty]
    private DateTime? _receivedOnInput;

    /// <summary>The period as typed, "11/2026"; empty for the domain's default. Sets <see cref="NamedPeriod"/>.</summary>
    [ObservableProperty]
    private string _namedPeriodText = string.Empty;

    /// <summary>The received date as typed, "05/11/2026"; empty for today. Sets <see cref="ReceivedOnInput"/>.</summary>
    [ObservableProperty]
    private string _receivedOnInputText = string.Empty;

    [ObservableProperty]
    private string _tasaMunicipalText = string.Empty;

    [ObservableProperty]
    private string _seguroText = string.Empty;

    [ObservableProperty]
    private string _otrosConceptosText = string.Empty;

    /// <summary>Starts empty and is never pre-filled (spec Requirement 8).</summary>
    [ObservableProperty]
    private string _handedAmountText = string.Empty;

    // ---- What the screen shows ----

    [ObservableProperty]
    private CollectionPreview? _preview;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryHandedAmountText), nameof(Step))]
    private DeskSummary? _summary;

    /// <summary>The handed amount the summary will send, written as every other amount: "$ 1.611.000", not as typed.</summary>
    public string SummaryHandedAmountText => Summary is { } s ? Formats.Money(s.Request.HandedAmount) : string.Empty;

    [ObservableProperty]
    private string? _refusalMessage;

    /// <summary>A typed value that is not a number, named; no preview is requested while it stands.</summary>
    [ObservableProperty]
    private string? _inputProblem;

    [ObservableProperty]
    private IReadOnlyList<string> _warnings = [];

    [ObservableProperty]
    private IReadOnlyList<DifferenceLine> _differences = [];

    [ObservableProperty]
    private string? _staleMessage;

    [ObservableProperty]
    private string? _issuedText;

    /// <summary>
    /// Set when a commit failed: the payment may or may not have been recorded. Kept apart from the runner's
    /// message, which the next operation clears, and cleared only when another account is chosen.
    /// </summary>
    [ObservableProperty]
    private string? _commitNotice;

    /// <summary>Set when a payment was issued but its recibos could not be read back.</summary>
    [ObservableProperty]
    private string? _issuedNotice;

    [ObservableProperty]
    private ReciboViewModel? _recibo;

    /// <summary>
    /// What the account's readiness says stops it, in the "No se puede cobrar esta cuenta" card (canvas "CajaErrBloqueo"): the
    /// missing honorarios rate, the frozen account and the unset starting number (D8), each in the domain's own words, as the
    /// account search names them. It blocks the summary before any commit.
    /// </summary>
    public string? ReadinessBlock => Account is { } account && ReadinessText.Problems(account.Readiness) is { Count: > 0 } problems
        ? string.Join(" ", problems)
        : null;

    /// <summary>What an empty period takes: the one the preview chose ("Automático: 11/2026").</summary>
    public string PeriodPlaceholder => Preview?.Period is { } period ? "Automático: " + Formats.Period(period) : "Automático";

    /// <summary>What an empty received date takes: today.</summary>
    public string ReceivedOnPlaceholder => Formats.Date(_clock.Today);

    public string PeriodText => Preview?.Period is { } period ? Formats.Period(period) : string.Empty;

    public string ReceivedOnText => Preview is { } p ? Formats.Date(p.ReceivedOn) : string.Empty;

    public string PreviousAmountOwedText => Preview is { } p ? Formats.Money(p.PreviousAmountOwed) : string.Empty;

    public string LedgerFigureText => Preview is { } p ? Formats.Money(p.LedgerFigure) : string.Empty;

    public string ResultingAmountOwedText => Preview is { } p ? Formats.Money(p.ResultingAmountOwed) : string.Empty;

    public IReadOnlyList<ReciboLineView> LocatarioLines => ReciboLineView.Of(Preview?.Locatario?.Lines ?? []);

    public IReadOnlyList<ReciboLineView> PropietarioLines => ReciboLineView.Of(Preview?.Propietario?.Lines ?? []);

    public string LocatarioTotalText => Preview?.Locatario is { } d ? Formats.Money(d.Total) : string.Empty;

    public string PropietarioTotalText => Preview?.Propietario is { } d ? Formats.Money(d.Total) : string.Empty;

    private bool HandedTyped => !string.IsNullOrWhiteSpace(HandedAmountText);

    /// <summary>
    /// The account of one contract, as the desk's search shows it, or null when the desk shows none (a contract loaded by
    /// mistake). Found by the contract's short id, the handle the search already reads, keeping only that very contract. How the
    /// contract detail's "Ver cuenta" opens the desk (canvas "Detalle del contrato").
    /// </summary>
    public async Task<AccountListing?> FindContractAsync(Guid contractId)
    {
        var listings = await _directory.SearchAsync(contractId.ToString("N")[..8]);
        return listings.FirstOrDefault(l => l.ContractId == contractId);
    }

    /// <summary>Called by the picker. Starts over on the new account: inputs cleared, adjustments read once, then the owed step.</summary>
    public async Task ChooseAccountAsync(AccountListing listing)
    {
        ArgumentNullException.ThrowIfNull(listing);

        // The commit running belongs to the account on screen; another one waits until it ends (S3b review).
        if (_committing)
        {
            return;
        }

        IsChoosingAccount = false;

        // Whatever the previous account still has in flight is for the previous account: it can never land
        // here, not even while the adjustments below are being read (S3b review). The same goes for an
        // earlier choice still waiting on its adjustment check: this one supersedes it.
        ++_previewVersion;
        _previewCancellation?.Cancel();
        var selection = ++_selectionVersion;
        _selectionCancellation?.Cancel();
        _selectionCancellation = new CancellationTokenSource();
        var selectionToken = _selectionCancellation.Token;

        _resettingInputs = true;
        NamedPeriod = null;
        ReceivedOnInput = null;
        NamedPeriodText = string.Empty;
        ReceivedOnInputText = string.Empty;
        _periodProblem = null;
        _receivedOnProblem = null;
        TasaMunicipalText = string.Empty;
        SeguroText = string.Empty;
        OtrosConceptosText = string.Empty;
        HandedAmountText = string.Empty;
        _resettingInputs = false;

        Account = listing;
        Summary = null;
        Preview = null;
        _previewRequest = null;
        RefusalMessage = null;
        InputProblem = null;
        Differences = [];
        StaleMessage = null;
        IssuedText = null;
        IssuedNotice = null;
        CommitNotice = null;
        Recibo = null;
        State = DeskState.NoAccount;

        // Once per selection, not per preview (D9).
        var due = await Runner.RunAsync(() => _adjustments.GetDueAsync(_clock.Today, selectionToken));
        if (selection != _selectionVersion)
        {
            return;
        }

        // A failed check is said, not hidden: the runner's message would be cleared by the preview below.
        _adjustmentWarnings = due.Completed
            ? AdjustmentWarning.For(due.Value!, listing.ContractId)
            : [DeskTexts.AdjustmentCheckFailed];

        PreviewInFlight = RefreshPreviewAsync();
        await PreviewInFlight;
    }

    partial void OnNamedPeriodChanged(DateTime? value) => OnInputChanged();

    partial void OnNamedPeriodTextChanged(string value)
    {
        if (_resettingInputs)
        {
            return;
        }

        var parsed = TryParseTyped(value, ["M/yyyy", "MM/yyyy"], out var period);
        _periodProblem = parsed ? null : DeskTexts.InvalidPeriod;
        SetTyped(parsed, period, () => NamedPeriod, v => NamedPeriod = v);
    }

    partial void OnReceivedOnInputTextChanged(string value)
    {
        if (_resettingInputs)
        {
            return;
        }

        var parsed = TryParseTyped(value, ["d/M/yyyy", "dd/MM/yyyy"], out var date);
        _receivedOnProblem = parsed ? null : DeskTexts.InvalidReceivedOn;
        SetTyped(parsed, date, () => ReceivedOnInput, v => ReceivedOnInput = v);
    }

    /// <summary>Empty is valid and means null; otherwise one of the formats, read in the agency's culture.</summary>
    private static bool TryParseTyped(string text, string[] formats, out DateTime? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (DateTime.TryParseExact(text.Trim(), formats, Formats.Agency, DateTimeStyles.None, out var parsed))
        {
            value = parsed;
            return true;
        }

        return false;
    }

    /// <summary>A valid text sets the value; a value that did not change, or an invalid text, still asks for a preview.</summary>
    private void SetTyped(bool parsed, DateTime? value, Func<DateTime?> current, Action<DateTime?> set)
    {
        if (parsed && current() != value)
        {
            set(value);
            return;
        }

        OnInputChanged();
    }

    partial void OnReceivedOnInputChanged(DateTime? value) => OnInputChanged();

    // An amount typed without its dots is shown with them (Tomás, 2026-11-16). The tidied text comes back through the
    // same handler, so the preview runs once, for the tidied text.
    partial void OnTasaMunicipalTextChanged(string value)
    {
        if (Formats.TidyMoney(value) is var tidy && tidy != value)
        {
            TasaMunicipalText = tidy;
            return;
        }

        OnInputChanged();
    }

    partial void OnSeguroTextChanged(string value)
    {
        if (Formats.TidyMoney(value) is var tidy && tidy != value)
        {
            SeguroText = tidy;
            return;
        }

        OnInputChanged();
    }

    partial void OnOtrosConceptosTextChanged(string value)
    {
        if (Formats.TidyMoney(value) is var tidy && tidy != value)
        {
            OtrosConceptosText = tidy;
            return;
        }

        OnInputChanged();
    }

    partial void OnHandedAmountTextChanged(string value)
    {
        if (Formats.TidyMoney(value) is var tidy && tidy != value)
        {
            HandedAmountText = tidy;
            return;
        }

        OnInputChanged();
    }

    partial void OnAccountChanged(AccountListing? value)
    {
        OnPropertyChanged(nameof(ReadinessBlock));
        OnPropertyChanged(nameof(IsContractOffered));
        OpenContractCommand.NotifyCanExecuteChanged();
    }

    partial void OnIssuedNoticeChanged(string? value)
    {
        if (value is null)
        {
            _unshownLocatarioNumber = null;
        }

        FindInRecentCommand.NotifyCanExecuteChanged();
    }

    partial void OnPreviewChanged(CollectionPreview? value)
    {
        foreach (var name in new[]
                 {
                     nameof(PeriodText), nameof(ReceivedOnText), nameof(PreviousAmountOwedText), nameof(LedgerFigureText),
                     nameof(ResultingAmountOwedText), nameof(LocatarioLines), nameof(PropietarioLines),
                     nameof(LocatarioTotalText), nameof(PropietarioTotalText), nameof(PeriodPlaceholder),
                 })
        {
            OnPropertyChanged(name);
        }
    }

    private void OnInputChanged()
    {
        // Once issued, the payment on screen is done; the next one starts by choosing the account (S3b review).
        if (_resettingInputs || Account is null || State == DeskState.Issued)
        {
            return;
        }

        // During a commit nothing is previewed: a result landing after it would undo what the commit shows.
        // The change is picked up when the commit ends, unless the payment was issued (S3b review).
        if (_committing)
        {
            _inputsChangedDuringCommit = true;
            return;
        }

        // The summary was built from the old inputs; it goes the moment one changes (spec test 15).
        Summary = null;
        RefreshCommands();
        PreviewInFlight = RefreshPreviewAsync();
    }

    private async Task RefreshPreviewAsync()
    {
        if (Account is not { } account)
        {
            return;
        }

        var version = ++_previewVersion;
        _previewCancellation?.Cancel();
        _previewCancellation = new CancellationTokenSource();
        var token = _previewCancellation.Token;

        // The inputs just changed, so the preview on screen no longer answers them: nothing can be
        // continued from it until a preview of these inputs arrives (S3b review).
        _previewRequest = null;
        RefreshCommands();

        if (!TryBuildRequest(account, out var request, out var problem))
        {
            InputProblem = problem;
            Preview = null;
            _previewRequest = null;
            RefusalMessage = null;
            State = DeskState.Owed;
            RefreshCommands();
            return;
        }

        InputProblem = null;
        var outcome = await Runner.RunAsync(async () =>
        {
            try
            {
                return await _desk.PreviewAsync(request, token);
            }
            catch (Exception exception) when (version != _previewVersion)
            {
                // Superseded: its failure is not the operator's business either (S3b review). A real failure
                // rides inside the cancellation so the runner records it (live smoke H.5); a plain
                // cancellation is the expected end of a superseded preview and carries nothing.
                throw exception is OperationCanceledException
                    ? new OperationCanceledException()
                    : new OperationCanceledException("Superseded preview.", exception);
            }
        });

        // Latest wins: a result for inputs the operator has since changed is dropped (D23).
        if (version != _previewVersion)
        {
            return;
        }

        if (!outcome.Completed)
        {
            // The runner already shows the generic message. The old figures go too: they answered other inputs.
            Preview = null;
            RefusalMessage = null;
            State = DeskState.Owed;
            RefreshCommands();
            return;
        }

        ApplyPreview(outcome.Value!, request);
    }

    private bool TryBuildRequest(AccountListing account, out CollectionRequest request, out string? problem)
    {
        request = null!;
        problem = null;

        if (_periodProblem is not null)
        {
            problem = _periodProblem;
        }
        else if (_receivedOnProblem is not null)
        {
            problem = _receivedOnProblem;
        }
        else if (!Formats.TryParseMoney(TasaMunicipalText, out var tasa))
        {
            problem = "La tasa municipal no es un importe válido.";
        }
        else if (!Formats.TryParseMoney(SeguroText, out var seguro))
        {
            problem = "El seguro no es un importe válido.";
        }
        else if (!Formats.TryParseMoney(OtrosConceptosText, out var otros))
        {
            problem = "El importe de otros conceptos no es válido.";
        }
        else if (!Formats.TryParseMoney(HandedAmountText, out var handed))
        {
            problem = "El importe entregado no es un importe válido.";
        }
        else
        {
            request = new CollectionRequest(
                account.AccountId,
                NamedPeriod is { } p ? new DateOnly(p.Year, p.Month, 1) : null,
                ReceivedOnInput is { } r ? DateOnly.FromDateTime(r) : null,
                handed ?? 0m,
                tasa,
                seguro,
                otros);
            return true;
        }

        return false;
    }

    private void ApplyPreview(CollectionPreview preview, CollectionRequest request)
    {
        Preview = preview;
        _previewRequest = request;

        // At the owed step "not the total" is the expected answer, not an error (spec test 12).
        // A block the account's readiness already names is said once, in its card, not again under the amount.
        RefusalMessage = preview.Refusal switch
        {
            null => null,
            _ when ReadinessBlock is not null => null,
            CollectionRefusal.AmountNotTotal when !HandedTyped => null,
            var refusal => refusal.Value.OperatorText(),
        };

        Warnings = preview.Warnings.Select(DeskTexts.Warning).Concat(_adjustmentWarnings).ToList();
        State = preview.CanCommit && HandedTyped ? DeskState.Ready : DeskState.Owed;
        RefreshCommands();
    }

    private bool CanContinue() =>
        !Runner.IsBusy &&
        Summary is null &&
        State is not (DeskState.Issued or DeskState.Committing) &&
        Preview is { CanCommit: true } &&
        _previewRequest is not null &&
        HandedTyped &&
        InputProblem is null &&
        ReadinessBlock is null;

    private Task ContinueAsync()
    {
        if (CanContinue())
        {
            Summary = new DeskSummary(Preview!, _previewRequest!);
            Differences = [];
            StaleMessage = null;
            State = DeskState.Summary;
            RefreshCommands();
        }

        return Task.CompletedTask;
    }

    private bool CanCommit() => !Runner.IsBusy && !_committing && Summary is not null;

    private bool CanGoBackToData() => !Runner.IsBusy && !_committing && Summary is not null;

    private Task BackToDataAsync()
    {
        if (CanGoBackToData())
        {
            Summary = null;
            State = Preview is { CanCommit: true } && HandedTyped ? DeskState.Ready : DeskState.Owed;
            RefreshCommands();
        }

        return Task.CompletedTask;
    }

    /// <summary>Not over a summary, which is confirmed or withdrawn first, nor during a commit.</summary>
    private bool CanChangeAccount() => !_committing && Summary is null;

    private async Task CommitAsync()
    {
        // The command already refuses a second run; this keeps a direct second call from sending twice.
        if (!CanCommit())
        {
            return;
        }

        var summary = Summary!;
        _committing = true;
        _inputsChangedDuringCommit = false;

        // No preview started before the commit may land after it.
        ++_previewVersion;
        _previewCancellation?.Cancel();

        RefusalMessage = null;
        State = DeskState.Committing;
        RefreshCommands();

        try
        {
            var outcome = await Runner.RunAsync(() => _desk.CommitAsync(summary.Preview, summary.Request), OperationKind.Commit);
            Summary = null;

            if (!outcome.Completed)
            {
                // It may or may not have been recorded; the inputs stay as typed. The desk's own notice carries the
                // text, so it is shown once and survives the next operation (S4a review).
                CommitNotice = ErrorMessages.CommitFailed;
                Runner.ErrorMessage = null;
                State = DeskState.Failed;
                return;
            }

            var result = outcome.Value!;
            switch (result.Refusal)
            {
                case null:
                    await ShowIssuedAsync(result);
                    break;

                case CollectionRefusal.PreviewStale or CollectionRefusal.ConcurrentChange:
                    await ShowStaleAsync(summary, result.Refusal.Value);
                    break;

                default:
                    RefusalMessage = result.Refusal.Value.OperatorText();
                    State = DeskState.Refused;
                    break;
            }
        }
        finally
        {
            _committing = false;
            RefreshCommands();

            if (_inputsChangedDuringCommit && State == DeskState.Failed)
            {
                // The preview on screen answers inputs that have since changed: nothing to confirm from it,
                // and no preview now that would move the desk out of Failed (S3b review).
                _previewRequest = null;
                RefreshCommands();
            }
            else if (_inputsChangedDuringCommit && State != DeskState.Issued)
            {
                PreviewInFlight = RefreshPreviewAsync();
            }

            _inputsChangedDuringCommit = false;
        }
    }

    private async Task ShowIssuedAsync(CollectionResult result)
    {
        IssuedText = $"Recibo locatario N° {result.LocatarioNumber} · Recibo propietario N° {result.PropietarioNumber}";
        State = DeskState.Issued;

        // Nothing prints (spec Requirement 12); the recibos are read back as issued and shown. Not through the
        // runner: its generic "try again" would invite a second payment for one that is recorded.
        IssuedPayment? payment = null;
        try
        {
            payment = await _reader.GetByCollectionAsync(result.CollectionId!.Value);
        }
        catch (Exception)
        {
            // Deliberately discarded, as in OperationRunner: the text never reaches the screen.
        }

        if (payment is null)
        {
            _unshownLocatarioNumber = result.LocatarioNumber!.Value;
            IssuedNotice = DeskTexts.RecibosNotShown(result.LocatarioNumber!.Value, result.PropietarioNumber!.Value);
        }
        else
        {
            Recibo = new ReciboViewModel(payment, _printing);
        }
    }

    /// <summary>One fresh preview of the same request, the difference, and no retry (spec Requirement 10).</summary>
    private async Task ShowStaleAsync(DeskSummary confirmed, CollectionRefusal refusal)
    {
        StaleMessage = refusal.OperatorText();

        // Inside latest-wins like any preview: if something newer started meanwhile, it wins.
        var version = ++_previewVersion;
        _previewCancellation?.Cancel();
        _previewCancellation = new CancellationTokenSource();
        var token = _previewCancellation.Token;

        var fresh = await Runner.RunAsync(() => _desk.PreviewAsync(confirmed.Request, token));
        if (version != _previewVersion)
        {
            return;
        }

        if (!fresh.Completed)
        {
            // The rejected pair must not be offered again as if nothing happened.
            Preview = null;
            _previewRequest = null;
            State = DeskState.Stale;
            return;
        }

        Differences = PreviewDifference.Between(confirmed.Preview, fresh.Value!);
        ApplyPreview(fresh.Value!, confirmed.Request);
        State = DeskState.Stale;
    }

    private void RefreshCommands()
    {
        ContinueCommand.NotifyCanExecuteChanged();
        CommitCommand.NotifyCanExecuteChanged();
        BackToDataCommand.NotifyCanExecuteChanged();
        ChangeAccountCommand.NotifyCanExecuteChanged();
        Picker.ChooseCommand.NotifyCanExecuteChanged();

        // Whether the preview on screen still answers the inputs moves with the commands.
        OnPropertyChanged(nameof(AmountMatches));
        OnPropertyChanged(nameof(AmountCheckText));
    }

    private void OnRunnerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OperationRunner.IsBusy))
        {
            RefreshCommands();
        }
    }
}
