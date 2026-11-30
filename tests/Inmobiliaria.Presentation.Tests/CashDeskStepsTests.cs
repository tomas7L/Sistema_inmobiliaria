using Inmobiliaria.Domain.Collection;
using Inmobiliaria.Presentation.CashDesk;
using Inmobiliaria.Presentation.Tests.Fakes;
using static Inmobiliaria.Presentation.Tests.CashDeskTestKit;

namespace Inmobiliaria.Presentation.Tests;

/// <summary>
/// The desk's four steps as Mateo's canvas draws them (Caja, CajaCobro, CajaResumen, CajaRecibos and the error boards,
/// gestion-de-alquileres tasks 12.3e): which step shows, how the operator goes back, and what the step-two card says.
/// </summary>
public class CashDeskStepsTests
{
    private static async Task<CashDeskViewModel> SummaryAsync(CashDeskTestKit kit)
    {
        var desk = await kit.ChosenAsync();
        await TypeHandedAsync(desk, "598.260");
        await desk.ContinueCommand.ExecuteAsync(null);
        return desk;
    }

    [Fact]
    public async Task TheSteps_FollowThePayment_FromTheSearchToTheRecibos()
    {
        var kit = new CashDeskTestKit();
        var collectionId = Guid.NewGuid();
        kit.Reader.Payments[collectionId] = Issued(collectionId, 31001);
        kit.Desk.OnCommit = (_, _) => Task.FromResult(CollectionResult.Committed(collectionId, 31001));
        var desk = kit.Build();
        Assert.Equal(DeskStep.Account, desk.Step);

        await desk.ChooseAccountAsync(Account());
        Assert.Equal(DeskStep.Data, desk.Step);

        await TypeHandedAsync(desk, "598.260");
        await desk.ContinueCommand.ExecuteAsync(null);
        Assert.Equal(DeskStep.Confirm, desk.Step);

        await desk.CommitCommand.ExecuteAsync(null);
        Assert.Equal(DeskStep.Receipts, desk.Step);
    }

    /// <summary>"Volver y corregir": the summary goes, the typed amount stays, and the same figures can be continued again.</summary>
    [Fact]
    public async Task GoingBackFromTheSummary_WithdrawsIt_KeepsTheInputs_AndAllowsContinuingAgain()
    {
        var kit = new CashDeskTestKit();
        var desk = await SummaryAsync(kit);

        await desk.BackToDataCommand.ExecuteAsync(null);

        Assert.Equal(DeskStep.Data, desk.Step);
        Assert.Null(desk.Summary);
        Assert.Null(desk.PendingWork);
        Assert.Equal("598.260", desk.HandedAmountText);
        Assert.False(desk.CommitCommand.CanExecute(null));
        Assert.True(desk.ContinueCommand.CanExecute(null));
    }

    [Fact]
    public async Task GoingBack_IsOfferedOnlyFromTheSummary()
    {
        var kit = new CashDeskTestKit();
        var desk = await kit.ChosenAsync();

        Assert.False(desk.BackToDataCommand.CanExecute(null));
    }

    /// <summary>"Cambiar cuenta": back to the search with the account kept until another is chosen, which starts over.</summary>
    [Fact]
    public async Task ChangingTheAccount_ShowsTheSearch_AndChoosingAnotherStartsOver()
    {
        var kit = new CashDeskTestKit();
        var desk = await kit.ChosenAsync();
        await TypeHandedAsync(desk, "100");
        var first = desk.Account;

        desk.ChangeAccountCommand.Execute(null);
        Assert.Equal(DeskStep.Account, desk.Step);
        Assert.Same(first, desk.Account);

        var other = Account();
        await desk.ChooseAccountAsync(other);
        Assert.Equal(DeskStep.Data, desk.Step);
        Assert.Same(other, desk.Account);
        Assert.Equal(string.Empty, desk.HandedAmountText);
    }

    /// <summary>A summary on screen is confirmed or withdrawn first: the account cannot be changed under it.</summary>
    [Fact]
    public async Task ChangingTheAccount_IsNotOfferedOverASummary()
    {
        var kit = new CashDeskTestKit();
        var desk = await SummaryAsync(kit);

        Assert.False(desk.ChangeAccountCommand.CanExecute(null));
    }

    /// <summary>"Cobrar otra cuenta" after the recibos: the search again.</summary>
    [Fact]
    public async Task AfterTheRecibos_ChangingTheAccountShowsTheSearch()
    {
        var kit = new CashDeskTestKit();
        var collectionId = Guid.NewGuid();
        kit.Reader.Payments[collectionId] = Issued(collectionId, 31001);
        kit.Desk.OnCommit = (_, _) => Task.FromResult(CollectionResult.Committed(collectionId, 31001));
        var desk = await SummaryAsync(kit);
        await desk.CommitCommand.ExecuteAsync(null);

        desk.ChangeAccountCommand.Execute(null);

        Assert.Equal(DeskStep.Account, desk.Step);
    }

    /// <summary>The canvas shows "La cuenta cambió" and a refused commit on the data step, where the amount is corrected.</summary>
    [Theory]
    [InlineData(CollectionRefusal.PreviewStale)]
    [InlineData(CollectionRefusal.PeriodAlreadySettled)]
    public async Task AStaleOrRefusedCommit_ReturnsToTheDataStep(CollectionRefusal refusal)
    {
        var kit = new CashDeskTestKit();
        kit.Desk.OnCommit = (_, _) => Task.FromResult(CollectionResult.Refused(refusal));
        var desk = await SummaryAsync(kit);

        await desk.CommitCommand.ExecuteAsync(null);

        Assert.Equal(DeskStep.Data, desk.Step);
    }

    [Fact]
    public async Task TheAmountCheck_SaysNothingUntilAnAmountIsTyped_ThenWhetherItMatches()
    {
        var kit = new CashDeskTestKit();
        var desk = await kit.ChosenAsync();
        Assert.Null(desk.AmountCheckText);
        Assert.Null(desk.AmountMatches);

        await TypeHandedAsync(desk, "500.000");
        Assert.Equal("No coincide con el saldo del período", desk.AmountCheckText);
        Assert.False(desk.AmountMatches);

        await TypeHandedAsync(desk, "598.260");
        Assert.Equal("Coincide con el saldo del período", desk.AmountCheckText);
        Assert.True(desk.AmountMatches);

        await TypeHandedAsync(desk, "abc");
        Assert.Null(desk.AmountCheckText);
    }

    /// <summary>After "La cuenta cambió" the amount is measured against the new balance, named with its figure.</summary>
    [Fact]
    public async Task AfterAStaleCommit_TheAmountCheckNamesTheNewBalance()
    {
        var kit = new CashDeskTestKit();
        kit.Desk.OnCommit = (_, _) =>
        {
            kit.LedgerFigure = 605_000m;
            return Task.FromResult(CollectionResult.Refused(CollectionRefusal.PreviewStale));
        };
        var desk = await SummaryAsync(kit);

        await desk.CommitCommand.ExecuteAsync(null);

        Assert.Equal("No coincide con el nuevo saldo ($ 605.000)", desk.AmountCheckText);
        Assert.False(desk.AmountMatches);
    }

    [Fact]
    public async Task TheChosenAccount_ShowsItsInitials()
    {
        var kit = new CashDeskTestKit();
        var desk = await kit.ChosenAsync();

        Assert.Equal("MP", desk.AccountInitials);
    }

    [Theory]
    [InlineData("Fernández, Lucía", "LF")]
    [InlineData("Fernández, Lucía; Paz, Juan", "LF")]
    [InlineData("Del Lago SA", "DL")]
    [InlineData("ñandú, ángel", "ÁÑ")]
    [InlineData("", "")]
    public void Initials_AreTheFirstTenantsFirstNameThenSurname(string tenants, string initials)
    {
        Assert.Equal(initials, DeskTexts.Initials(tenants));
    }

    [Fact]
    public async Task TheSearch_SaysHowManyAccountsItFound()
    {
        var directory = new FakeAccountDirectory { Listings = [Account(), Account()] };
        var picker = new AccountPickerViewModel(directory, _ => Task.CompletedTask);
        Assert.Null(picker.ResultsText);

        picker.SearchText = "perez";
        await picker.SearchCommand.ExecuteAsync(null);
        Assert.Equal("2 cuentas encontradas", picker.ResultsText);

        directory.Listings = [Account()];
        await picker.SearchCommand.ExecuteAsync(null);
        Assert.Equal("1 cuenta encontrada", picker.ResultsText);

        directory.Listings = [];
        await picker.SearchCommand.ExecuteAsync(null);
        Assert.Null(picker.ResultsText);
    }
}
