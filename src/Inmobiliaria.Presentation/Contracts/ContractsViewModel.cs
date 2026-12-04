using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Inmobiliaria.Domain.Leasing;
using Inmobiliaria.Presentation.Common;

namespace Inmobiliaria.Presentation.Contracts;

/// <summary>The list's state filters (task 12.3d). Cancelled ones are apart from the ended ones, though both read Ended.</summary>
public enum ContractListFilter
{
    All,
    Active,
    PendingTermination,
    Ended,
    Cancelled,
}

/// <summary>
/// The contract list (gestion-de-alquileres spec Requirement 6, task 12.3d): by tenant, lessor and unit through the port, by
/// state on the screen, flagging a contract past its end without ending it. Both roles.
/// </summary>
public sealed partial class ContractsViewModel : ObservableObject
{
    private readonly IContractRegistry _contracts;
    private readonly Func<Guid, ContractDetailViewModel>? _buildDetail;
    private readonly Func<ContractFormViewModel>? _buildForm;
    private readonly Func<ContractDetail, ContractFormViewModel>? _buildEdit;
    private IReadOnlyList<ContractListing> _loaded = [];

    /// <param name="contracts">The port.</param>
    /// <param name="openDetail">Builds one contract's detail; without it, no contract is offered to open.</param>
    /// <param name="newForm">Builds the form of a new contract; without it, "Nuevo contrato" is not offered.</param>
    /// <param name="editForm">Builds the form on a contract that exists; without it, "Editar" is not offered.</param>
    public ContractsViewModel(
        IContractRegistry contracts, Func<Guid, ContractDetailViewModel>? openDetail = null, Func<ContractFormViewModel>? newForm = null,
        Func<ContractDetail, ContractFormViewModel>? editForm = null)
    {
        ArgumentNullException.ThrowIfNull(contracts);

        _contracts = contracts;
        _buildDetail = openDetail;
        _buildForm = newForm;
        _buildEdit = editForm;
        EditCommand = new AsyncRelayCommand(EditAsync, () => _buildEdit is not null && OpenDetail is { IsEditOffered: true } && !Runner.IsBusy);
        CloseEditCommand = new AsyncRelayCommand(CloseEditAsync, () => !Runner.IsBusy);
        CancelInsteadCommand = new AsyncRelayCommand(CancelInsteadAsync, () => OpenDetail is { IsCancelOffered: true } && !Runner.IsBusy);
        NewCommand = new AsyncRelayCommand(NewAsync, () => _buildForm is not null && !Runner.IsBusy);
        LoadCommand = new AsyncRelayCommand(LoadAsync, () => !Runner.IsBusy);
        OpenCommand = new AsyncRelayCommand<ContractRow>(OpenAsync, row => _buildDetail is not null && row is not null && !Runner.IsBusy);
        BackCommand = new AsyncRelayCommand(BackAsync, () => !Runner.IsBusy);
        Live = new LiveSearch(LoadAsync, () => Runner.IsBusy);
        Runner.PropertyChanged += OnRunnerChanged;
    }

    public OperationRunner Runner { get; } = new();

    /// <summary>The search while typing (see <see cref="LiveSearch"/>).</summary>
    public LiveSearch Live { get; }

    /// <summary>The rows the filter lets through.</summary>
    public ObservableCollection<ContractRow> Contracts { get; } = [];

    public IAsyncRelayCommand LoadCommand { get; }

    /// <summary>"Abrir": the row's detail in place of the list.</summary>
    public IAsyncRelayCommand<ContractRow> OpenCommand { get; }

    /// <summary>"Volver a contratos": the list again, read anew so a change made in the detail or the form shows.</summary>
    public IAsyncRelayCommand BackCommand { get; }

    /// <summary>"Nuevo contrato": the form in place of the list.</summary>
    public IAsyncRelayCommand NewCommand { get; }

    /// <summary>The detail's "Editar": the form on the open contract, over its detail (canvas "Editar contrato").</summary>
    public IAsyncRelayCommand EditCommand { get; }

    /// <summary>"Volver al contrato" from the form: the detail again, read anew so what was saved shows.</summary>
    public IAsyncRelayCommand CloseEditCommand { get; }

    /// <summary>"Cancelar contrato" in the lock's banner (canvas "Editar contrato"): the form closes and the cancelling screen opens.</summary>
    public IAsyncRelayCommand CancelInsteadCommand { get; }

    /// <summary>The form of a new contract, open in place of the list, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFormOpen), nameof(IsListShown))]
    private ContractFormViewModel? _openForm;

    public bool IsFormOpen => OpenForm is not null;

    /// <summary>"Contrato guardado: …", on the list after a save, until the next contract is opened or started.</summary>
    [ObservableProperty]
    private string? _savedMessage;

    /// <summary>What the save means for the cash desk, under <see cref="SavedMessage"/>.</summary>
    [ObservableProperty]
    private string? _savedDetail;

    /// <summary>The list shows while neither a contract nor the form is open.</summary>
    public bool IsListShown => !IsDetailOpen && !IsFormOpen;

    /// <summary>The contract open in place of the list, or null while the list shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDetailOpen), nameof(IsListShown))]
    private ContractDetailViewModel? _openDetail;

    public bool IsDetailOpen => OpenDetail is not null;

    [ObservableProperty]
    private string _searchText = string.Empty;

    /// <summary>Which states to show. Changing it filters what was loaded and asks the database nothing.</summary>
    [ObservableProperty]
    private ContractListFilter _filter = ContractListFilter.All;

    public string CountText => Contracts.Count == 1 ? "1 contrato" : $"{Contracts.Count} contratos";

    public bool IsEmpty => Contracts.Count == 0;

    partial void OnFilterChanged(ContractListFilter value) => Show();

    /// <summary>Every state is asked for, so the filter can then change on the screen alone.</summary>
    partial void OnSearchTextChanged(string value) => _ = Live.TypedAsync();

    private async Task LoadAsync()
    {
        Live.Cancel();
        var text = SearchText;
        var outcome = await Runner.RunAsync(() => _contracts.ListAsync(text, null));

        // Typed on while it ran: the search for the newer text brings the right answer.
        if (!outcome.Completed || SearchText != text)
        {
            return;
        }

        _loaded = outcome.Value!;
        Show();
    }

    private Task OpenAsync(ContractRow? row) => row is null ? Task.CompletedTask : OpenContractAsync(row.Id);

    /// <summary>Opens a contract's detail, as choosing its row does; the desk's "Ir a Contratos" opens one by its id (12.3d).</summary>
    public async Task OpenContractAsync(Guid contractId)
    {
        if (_buildDetail is null)
        {
            return;
        }

        ForgetSaved();
        OpenForm = null;

        var detail = _buildDetail(contractId);
        OpenDetail = detail;
        await detail.LoadCommand.ExecuteAsync(null);
    }

    private async Task BackAsync()
    {
        OpenDetail = null;
        OpenForm = null;
        await LoadAsync();
    }

    private async Task EditAsync()
    {
        if (_buildEdit is null || OpenDetail?.Detail is not { } detail)
        {
            return;
        }

        ForgetSaved();
        var form = _buildEdit(detail);
        OpenForm = form;
        await form.LoadCommand.ExecuteAsync(null);
    }

    private async Task CloseEditAsync()
    {
        OpenForm = null;
        if (OpenDetail is { } detail)
        {
            await detail.LoadCommand.ExecuteAsync(null);
        }
    }

    private Task CancelInsteadAsync()
    {
        OpenForm = null;
        OpenDetail?.OpenCancelCommand.Execute(null);
        return Task.CompletedTask;
    }

    /// <summary>"Editar" follows the contract open: offered once it is read, and only where its state offers it.</summary>
    partial void OnOpenDetailChanged(ContractDetailViewModel? oldValue, ContractDetailViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.PropertyChanged -= OnDetailChanged;
        }

        if (newValue is not null)
        {
            newValue.PropertyChanged += OnDetailChanged;
        }

        EditCommand.NotifyCanExecuteChanged();
        CancelInsteadCommand.NotifyCanExecuteChanged();
    }

    private void OnDetailChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ContractDetailViewModel.IsEditOffered))
        {
            EditCommand.NotifyCanExecuteChanged();
        }

        if (e.PropertyName == nameof(ContractDetailViewModel.IsCancelOffered))
        {
            CancelInsteadCommand.NotifyCanExecuteChanged();
        }
    }

    private async Task NewAsync()
    {
        if (_buildForm is null)
        {
            return;
        }

        ForgetSaved();
        var form = _buildForm();
        form.PropertyChanged += OnFormChanged;
        OpenForm = form;
        await form.LoadCommand.ExecuteAsync(null);
    }

    /// <summary>A contract saved: back to the list, read again, with the notice there (Tomás, 2026-11-17).</summary>
    private void OnFormChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ContractFormViewModel.Created) || sender is not ContractFormViewModel { Created: { } saved } form
            || !ReferenceEquals(form, OpenForm))
        {
            return;
        }

        form.PropertyChanged -= OnFormChanged;
        SavedMessage = $"Contrato guardado: {saved.Tenants}, en {saved.Units}.";
        SavedDetail = form.SavedText;
        BackCommand.Execute(null);
    }

    private void ForgetSaved()
    {
        SavedMessage = null;
        SavedDetail = null;
    }

    private void Show()
    {
        Contracts.Clear();
        foreach (var listing in _loaded.Where(Passes))
        {
            Contracts.Add(new ContractRow(listing));
        }

        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(IsEmpty));
    }

    private bool Passes(ContractListing listing) => Filter switch
    {
        ContractListFilter.Active => listing.Status == ContractStatus.Active,
        ContractListFilter.PendingTermination => listing.Status == ContractStatus.PendingTermination,
        ContractListFilter.Ended => listing.Status == ContractStatus.Ended && !listing.IsCancelled,
        ContractListFilter.Cancelled => listing.IsCancelled,
        _ => true,
    };

    private void OnRunnerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OperationRunner.IsBusy))
        {
            LoadCommand.NotifyCanExecuteChanged();
            OpenCommand.NotifyCanExecuteChanged();
            BackCommand.NotifyCanExecuteChanged();
            NewCommand.NotifyCanExecuteChanged();
            EditCommand.NotifyCanExecuteChanged();
            CloseEditCommand.NotifyCanExecuteChanged();
            CancelInsteadCommand.NotifyCanExecuteChanged();
        }
    }
}

/// <summary>One contract on the list.</summary>
public sealed class ContractRow
{
    public ContractRow(ContractListing listing)
    {
        ArgumentNullException.ThrowIfNull(listing);

        Listing = listing;
    }

    public ContractListing Listing { get; }

    public Guid Id => Listing.Id;

    public string Tenants => Listing.Tenants;

    public string Lessors => Listing.Lessors;

    public string Units => Listing.Units;

    public string StatusText => Formats.Status(Listing.Status, Listing.IsCancelled);

    /// <summary>Beside the state, which stays as it is: passing the end date does not end a contract.</summary>
    public string? PastEndFlag => Listing.IsPastEnd ? "Fecha de fin vencida" : null;

    /// <summary>
    /// The day it really ended, once it has; until then the day it says it ends. A cancelled contract never ran, so the day it
    /// was cancelled, which can fall before its start, is not shown as its end (task 12.3d, seen 2026-11-20).
    /// </summary>
    public string EndText => Listing.IsCancelled ? "—" : Formats.Date(Listing.ActualEndDate ?? Listing.NominalEndDate);

    /// <summary>The rent today, adjustments included.</summary>
    public string RentText => Formats.Money(Listing.MonthlyRent);
}
