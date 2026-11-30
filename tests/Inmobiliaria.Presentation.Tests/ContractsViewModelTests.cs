using Inmobiliaria.Domain.Leasing;
using Inmobiliaria.Domain.Parties;
using Inmobiliaria.Presentation.Contracts;
using Inmobiliaria.Presentation.Tests.Fakes;

namespace Inmobiliaria.Presentation.Tests;

/// <summary>
/// gestion-de-alquileres spec Requirement 6 and task 12.3d on the list's logic, with the port faked: the five state filters,
/// a cancelled contract apart from the ended ones, and the end and rent of each row.
/// </summary>
public class ContractsViewModelTests
{
    private static ContractListing Listing(string tenant, ContractStatus status, bool cancelled = false, DateOnly? actualEnd = null) => new(
        Guid.NewGuid(), tenant, "Ruiz, Elena", "Pellegrini 722", status, new DateOnly(2025, 3, 1), new DateOnly(2027, 2, 28), false, cancelled,
        428_025m, actualEnd);

    private static readonly ContractListing Vigente = Listing("Ocampo, Martín", ContractStatus.Active);
    private static readonly ContractListing EnRescision = Listing("Sosa, Ana", ContractStatus.PendingTermination);
    private static readonly ContractListing Finalizado = Listing("Pérez, Juan", ContractStatus.Ended, actualEnd: new DateOnly(2026, 10, 31));
    private static readonly ContractListing Cancelado = Listing("Molina, Sofía", ContractStatus.Ended, cancelled: true, actualEnd: new DateOnly(2026, 9, 1));

    private static async Task<ContractsViewModel> LoadedAsync(FakeContractRegistry? port = null)
    {
        port ??= new FakeContractRegistry();
        port.Contracts.AddRange([Vigente, EnRescision, Finalizado, Cancelado]);
        var viewModel = new ContractsViewModel(port);
        await viewModel.LoadCommand.ExecuteAsync(null);
        return viewModel;
    }

    [Fact]
    public async Task Todos_ListsEveryContract_CancelledIncluded()
    {
        var viewModel = await LoadedAsync();

        Assert.Equal(ContractListFilter.All, viewModel.Filter);
        Assert.Equal(4, viewModel.Contracts.Count);
        Assert.Equal("4 contratos", viewModel.CountText);
        Assert.False(viewModel.IsEmpty);
    }

    /// <summary>Task 12.3d: Cancelados holds only the ones cancelled by mistake, and Finalizados never shows them.</summary>
    [Theory]
    [InlineData(ContractListFilter.Active, "Ocampo, Martín")]
    [InlineData(ContractListFilter.PendingTermination, "Sosa, Ana")]
    [InlineData(ContractListFilter.Ended, "Pérez, Juan")]
    [InlineData(ContractListFilter.Cancelled, "Molina, Sofía")]
    public async Task EachFilter_ListsOnlyItsContracts(ContractListFilter filter, string tenant)
    {
        var viewModel = await LoadedAsync();

        viewModel.Filter = filter;

        Assert.Equal(tenant, Assert.Single(viewModel.Contracts).Tenants);
        Assert.Equal("1 contrato", viewModel.CountText);
    }

    /// <summary>Changing the filter asks the database nothing: what was loaded is filtered on the screen.</summary>
    [Fact]
    public async Task ChangingTheFilter_AsksThePortNothing()
    {
        var port = new FakeContractRegistry();
        var viewModel = await LoadedAsync(port);

        viewModel.Filter = ContractListFilter.Cancelled;
        viewModel.Filter = ContractListFilter.All;

        Assert.Single(port.Lists);
        Assert.Equal(4, viewModel.Contracts.Count);
    }

    [Fact]
    public async Task AFilterWithNothing_IsEmpty()
    {
        var port = new FakeContractRegistry();
        port.Contracts.Add(Vigente);
        var viewModel = new ContractsViewModel(port);
        await viewModel.LoadCommand.ExecuteAsync(null);

        viewModel.Filter = ContractListFilter.Cancelled;

        Assert.True(viewModel.IsEmpty);
        Assert.Equal("0 contratos", viewModel.CountText);
    }

    /// <summary>Task 12.3d: each row carries its end and its rent; an ended contract shows the day it really ended.</summary>
    [Fact]
    public async Task EachRow_ShowsItsEndAndRent()
    {
        var viewModel = await LoadedAsync();

        var vigente = viewModel.Contracts.Single(r => r.Id == Vigente.Id);
        var finalizado = viewModel.Contracts.Single(r => r.Id == Finalizado.Id);
        var cancelado = viewModel.Contracts.Single(r => r.Id == Cancelado.Id);

        Assert.Equal("28/02/2027", vigente.EndText);
        Assert.Equal("$ 428.025", vigente.RentText);
        Assert.Equal("31/10/2026", finalizado.EndText);
        Assert.Equal("Finalizado", finalizado.StatusText);
        Assert.Equal("Cancelado por error de carga", cancelado.StatusText);

        // Task 12.3d, seen 2026-11-20: a cancelled contract never ran, so the day it was cancelled is not its end.
        Assert.Equal("—", cancelado.EndText);
    }

    /// <summary>The search goes to the port with every state, so the filter can then be changed without asking again.</summary>
    [Fact]
    public async Task Searching_AsksThePortForEveryState()
    {
        var port = new FakeContractRegistry();
        var viewModel = new ContractsViewModel(port) { SearchText = "ocampo", Filter = ContractListFilter.Ended };

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(("ocampo", (ContractStatus?)null), Assert.Single(port.Lists));
    }

    /// <summary>"Abrir" puts the contract's detail in place of the list, read at once (canvas "Contratos" and "Detalle del contrato").</summary>
    [Fact]
    public async Task Opening_ShowsTheDetailOfThatContract_ReadAtOnce()
    {
        var port = new FakeContractRegistry { Detail = DetailOf(Vigente) };
        port.Contracts.Add(Vigente);
        var opened = new List<Guid>();
        var viewModel = new ContractsViewModel(port, id =>
        {
            opened.Add(id);
            return new ContractDetailViewModel(port, new FakeAdjustmentDesk(), id, new FakeClock(new DateOnly(2026, 11, 19)));
        });
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.OpenCommand.ExecuteAsync(viewModel.Contracts[0]);

        Assert.Equal([Vigente.Id], opened);
        Assert.True(viewModel.IsDetailOpen);
        Assert.Equal(Vigente.Id, viewModel.OpenDetail!.Detail!.Id);
    }

    /// <summary>Task 12.3d: "Ir a Contratos" at the desk opens the detail of that contract, as choosing its row would.</summary>
    [Fact]
    public async Task OpeningByItsId_ShowsTheDetailOfThatContract()
    {
        var port = new FakeContractRegistry { Detail = DetailOf(Vigente) };
        port.Contracts.Add(Vigente);
        var viewModel = new ContractsViewModel(port, id => new ContractDetailViewModel(port, new FakeAdjustmentDesk(), id, new FakeClock(new DateOnly(2026, 11, 19))));

        await viewModel.OpenContractAsync(Vigente.Id);

        Assert.True(viewModel.IsDetailOpen);
        Assert.Equal(Vigente.Id, viewModel.OpenDetail!.Detail!.Id);
    }

    /// <summary>"Volver a contratos" closes the detail and reads the list again, so a change made there shows.</summary>
    [Fact]
    public async Task GoingBack_ClosesTheDetail_AndReadsTheListAgain()
    {
        var port = new FakeContractRegistry { Detail = DetailOf(Vigente) };
        port.Contracts.Add(Vigente);
        var viewModel = new ContractsViewModel(port, id => new ContractDetailViewModel(port, new FakeAdjustmentDesk(), id, new FakeClock(new DateOnly(2026, 11, 19))));
        await viewModel.LoadCommand.ExecuteAsync(null);
        await viewModel.OpenCommand.ExecuteAsync(viewModel.Contracts[0]);
        port.Contracts.Add(EnRescision);

        await viewModel.BackCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsDetailOpen);
        Assert.Null(viewModel.OpenDetail);
        Assert.Equal(2, viewModel.Contracts.Count);
    }

    /// <summary>Without a way to build the detail, nothing is offered to open.</summary>
    [Fact]
    public async Task WithoutADetail_OpeningIsNotOffered()
    {
        var viewModel = await LoadedAsync();

        Assert.False(viewModel.OpenCommand.CanExecute(viewModel.Contracts[0]));
    }

    private static ContractDetail DetailOf(ContractListing listing) => new(
        listing.Id, listing.Status, new DateOnly(2025, 3, 1), new DateOnly(2027, 2, 28), false, null, null, null, null, null, 428_025m, 10, 8m,
        null, [], [], null, []);

    /// <summary>"Nuevo contrato" puts the form in place of the list, already read, so its pickers offer the people at once.</summary>
    [Fact]
    public async Task New_OpensTheFormInPlaceOfTheList_ReadAtOnce()
    {
        var port = new FakeContractRegistry();
        var people = new FakePartyRegistry { Persons = [new PartyListing(Guid.NewGuid(), "Martín", "Ocampo", null, null, null, null, null)] };
        var viewModel = new ContractsViewModel(port, newForm: () => new ContractFormViewModel(
            port, false, new FakeClock(new DateOnly(2026, 11, 15)), new FakeIndexRegistry(), people));

        await viewModel.NewCommand.ExecuteAsync(null);
        viewModel.OpenForm!.TenantPicker.Query = "ocampo";

        Assert.True(viewModel.IsFormOpen);
        Assert.False(viewModel.IsListShown);
        Assert.Single(viewModel.OpenForm.TenantPicker.Suggestions);
    }

    /// <summary>"Volver a contratos" from the form closes it and reads the list again, so a contract just saved shows.</summary>
    [Fact]
    public async Task GoingBackFromTheForm_ClosesIt_AndReadsTheListAgain()
    {
        var port = new FakeContractRegistry();
        var viewModel = new ContractsViewModel(port, newForm: () => new ContractFormViewModel(
            port, false, new FakeClock(new DateOnly(2026, 11, 15)), new FakeIndexRegistry()));
        await viewModel.NewCommand.ExecuteAsync(null);
        port.Contracts.Add(Vigente);

        await viewModel.BackCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsFormOpen);
        Assert.Null(viewModel.OpenForm);
        Assert.True(viewModel.IsListShown);
        Assert.Single(viewModel.Contracts);
    }

    /// <summary>Without a way to build the form, "Nuevo contrato" is not offered.</summary>
    [Fact]
    public async Task WithoutAForm_NewIsNotOffered()
    {
        var viewModel = await LoadedAsync();

        Assert.False(viewModel.NewCommand.CanExecute(null));
    }

    /// <summary>
    /// Saving goes back to the list by itself, read again with the new contract, and says so there (Tomás, 2026-11-17: the
    /// notice at the top of the form went unseen from its buttons, at the foot).
    /// </summary>
    [Fact]
    public async Task SavingANewContract_GoesBackToTheList_AndSaysSo()
    {
        var port = new FakeContractRegistry();
        var viewModel = new ContractsViewModel(port, newForm: () => new ContractFormViewModel(
            port, false, new FakeClock(new DateOnly(2026, 11, 15)), new FakeIndexRegistry()));
        await viewModel.NewCommand.ExecuteAsync(null);
        port.Contracts.Add(Vigente);

        viewModel.OpenForm!.Created = Vigente;
        await viewModel.BackCommand.ExecutionTask!;

        Assert.True(viewModel.IsListShown);
        Assert.Single(viewModel.Contracts);
        Assert.Equal("Contrato guardado: Ocampo, Martín, en Pellegrini 722.", viewModel.SavedMessage);
    }

    /// <summary>The saved notice stays until the next contract is opened or a new one started.</summary>
    [Fact]
    public async Task TheSavedNotice_GoesWithTheNextStep()
    {
        var port = new FakeContractRegistry();
        var viewModel = new ContractsViewModel(port, newForm: () => new ContractFormViewModel(
            port, false, new FakeClock(new DateOnly(2026, 11, 15)), new FakeIndexRegistry()));
        await viewModel.NewCommand.ExecuteAsync(null);
        viewModel.OpenForm!.Created = Vigente;
        await viewModel.BackCommand.ExecutionTask!;

        await viewModel.NewCommand.ExecuteAsync(null);

        Assert.Null(viewModel.SavedMessage);
    }

    private static ContractsViewModel Editable(FakeContractRegistry port) => new(
        port,
        id => new ContractDetailViewModel(port, new FakeAdjustmentDesk(), id, new FakeClock(new DateOnly(2026, 11, 19))),
        editForm: detail => new ContractFormViewModel(port, false, new FakeClock(new DateOnly(2026, 11, 19)), new FakeIndexRegistry(), editing: detail));

    /// <summary>
    /// The detail's "Editar" opens the form on that contract, over the detail rather than the list; going back closes it and reads
    /// the contract again, so what was saved shows.
    /// </summary>
    [Fact]
    public async Task Editing_OpensTheFormOnTheContract_AndClosingReadsItAgain()
    {
        var port = new FakeContractRegistry { Detail = DetailOf(Vigente) };
        port.Contracts.Add(Vigente);
        var viewModel = Editable(port);
        await viewModel.LoadCommand.ExecuteAsync(null);
        await viewModel.OpenCommand.ExecuteAsync(viewModel.Contracts[0]);

        Assert.True(viewModel.EditCommand.CanExecute(null));
        await viewModel.EditCommand.ExecuteAsync(null);

        Assert.True(viewModel.OpenForm!.IsEditing);
        Assert.True(viewModel.IsDetailOpen);
        Assert.False(viewModel.IsListShown);

        port.Detail = DetailOf(Vigente) with { MonthlyRent = 999_000m };
        await viewModel.CloseEditCommand.ExecuteAsync(null);

        Assert.Null(viewModel.OpenForm);
        Assert.Equal(999_000m, viewModel.OpenDetail!.Detail!.MonthlyRent);
    }

    /// <summary>Canvas "Editar contrato": the lock's banner links to "Cancelar contrato", which leaves the form for that action's screen.</summary>
    [Fact]
    public async Task TheLocksLink_LeavesTheFormForCancelling()
    {
        var port = new FakeContractRegistry { Detail = DetailOf(Vigente) };
        port.Contracts.Add(Vigente);
        var viewModel = Editable(port);
        await viewModel.LoadCommand.ExecuteAsync(null);
        await viewModel.OpenCommand.ExecuteAsync(viewModel.Contracts[0]);
        await viewModel.EditCommand.ExecuteAsync(null);

        Assert.True(viewModel.CancelInsteadCommand.CanExecute(null));
        await viewModel.CancelInsteadCommand.ExecuteAsync(null);

        Assert.Null(viewModel.OpenForm);
        Assert.Equal(ContractAction.Cancel, viewModel.OpenDetail!.OpenAction);
    }

    /// <summary>A cancelled contract offers no "Editar" (task 12.3d), and without a way to build the form nothing is offered.</summary>
    [Fact]
    public async Task Editing_IsNotOffered_OnACancelledContract_OrWithoutAForm()
    {
        var port = new FakeContractRegistry { Detail = DetailOf(Cancelado) with { EndReason = EndReason.LoadedByMistake } };
        port.Contracts.Add(Cancelado);
        var viewModel = Editable(port);
        await viewModel.LoadCommand.ExecuteAsync(null);
        await viewModel.OpenCommand.ExecuteAsync(viewModel.Contracts[0]);

        Assert.False(viewModel.EditCommand.CanExecute(null));

        port.Detail = DetailOf(Vigente);
        var formless = new ContractsViewModel(port, id => new ContractDetailViewModel(port, new FakeAdjustmentDesk(), id, new FakeClock(new DateOnly(2026, 11, 19))));
        port.Contracts.Add(Vigente);
        await formless.LoadCommand.ExecuteAsync(null);
        await formless.OpenCommand.ExecuteAsync(formless.Contracts[0]);

        Assert.False(formless.EditCommand.CanExecute(null));
    }
}
