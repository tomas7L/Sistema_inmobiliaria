using Inmobiliaria.Domain.Parties;
using Inmobiliaria.Presentation.Parties;
using Inmobiliaria.Presentation.Tests.Fakes;

namespace Inmobiliaria.Presentation.Tests;

/// <summary>
/// personas-juridicas spec Tests 4, 8 and 13 on the Personas form, with the port faked. All names and CUITs are fictional.
/// </summary>
public class PartyKindFormTests
{
    private const string CompanyCuit = "30111111118";
    private const string PersonCuil = "20111111112";
    private const string Phone = "03493 421234";

    private static readonly PartyListing Maria = new(Guid.NewGuid(), "María", "Sá", null, PersonCuil, null, Phone, null);

    private static readonly PartyListing Norte = new(Guid.NewGuid(), null, null, null, CompanyCuit, null, Phone, "Alem 1")
    {
        Kind = PartyKind.Company,
        BusinessName = "Norte S.A.",
    };

    private static async Task<PartiesViewModel> NewFormAsync(FakePartyRegistry port)
    {
        var viewModel = new PartiesViewModel(port);
        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.NewCommand.Execute(null);
        return viewModel;
    }

    private static async Task<PartiesViewModel> EditingAsync(FakePartyRegistry port, PartyListing party)
    {
        port.Persons = [party];
        var viewModel = await NewFormAsync(port);
        viewModel.EditCommand.Execute(viewModel.Persons.Single());
        return viewModel;
    }

    private static Task SaveAsync(PartiesViewModel viewModel) => viewModel.SaveCommand.ExecuteAsync(null);

    private static string Both(PartyWarning warning, PartyRefusal refusal) => $"{warning.OperatorText()} {refusal.OperatorText()}";

    [Fact]
    public async Task TheForm_StartsAsAPerson_AlsoAfterACompany()
    {
        var viewModel = await EditingAsync(new FakePartyRegistry(), Norte);

        Assert.Equal((PartyKind.Company, "Norte S.A.", CompanyCuit), (viewModel.Kind, viewModel.BusinessName, viewModel.Cuil));
        Assert.False(viewModel.HasChanges);

        viewModel.NewCommand.Execute(null);

        Assert.Equal((PartyKind.Person, string.Empty), (viewModel.Kind, viewModel.BusinessName));
    }

    /// <summary>Test 4.</summary>
    [Fact]
    public async Task ChangingTheKind_KeepsWhatBothShare_AndSendsOnlyTheChosenKindsFields()
    {
        var port = new FakePartyRegistry();
        var viewModel = await NewFormAsync(port);
        viewModel.FirstName = "Norte";
        viewModel.LastName = "S.A.";
        viewModel.Dni = "30123456";
        viewModel.Cuil = CompanyCuit;
        viewModel.Email = "norte@example.com";
        viewModel.PhoneNumber = Phone;
        viewModel.Domicile = "Alem 1";

        viewModel.Kind = PartyKind.Company;
        viewModel.BusinessName = "3 Hermanos S.R.L.";

        Assert.Equal((CompanyCuit, "norte@example.com", Phone, "Alem 1"), (viewModel.Cuil, viewModel.Email, viewModel.PhoneNumber, viewModel.Domicile));
        await SaveAsync(viewModel);

        Assert.Equal(
            new PartyDraft(null, null, null, CompanyCuit, "norte@example.com", Phone, "Alem 1", PartyKind.Company, "3 Hermanos S.R.L."),
            Assert.Single(port.Created).Draft.Normalized());
        Assert.Equal(PartiesTexts.Created("3 Hermanos S.R.L."), viewModel.Saved!.Text);
    }

    /// <summary>The errors on screen belong to the kind that was chosen when saving.</summary>
    [Fact]
    public async Task ACompanysErrors_AreBesideItsFields_AndChangingTheKindClearsThem()
    {
        var port = new FakePartyRegistry();
        var viewModel = await NewFormAsync(port);
        viewModel.Kind = PartyKind.Company;

        await SaveAsync(viewModel);

        Assert.Equal(PartyRefusal.BusinessNameMissing.OperatorText(), viewModel.Errors[PartyField.BusinessName]);
        Assert.Equal(PartyRefusal.CuitMissing.OperatorText(), viewModel.Errors[PartyField.Cuil]);
        Assert.Equal(PartyRefusal.ContactMissing.OperatorText(), viewModel.Errors[PartyField.Contact]);
        Assert.Empty(port.Created);

        viewModel.Kind = PartyKind.Person;

        Assert.Equal(0, viewModel.Errors.Count);
    }

    /// <summary>Test 8: with an identifier, one warning; accepted, the person is written as typed.</summary>
    [Fact]
    public async Task ARealSurname_IsSavedAfterOneConfirmation()
    {
        var port = new FakePartyRegistry();
        var viewModel = await NewFormAsync(port);
        (viewModel.FirstName, viewModel.LastName, viewModel.Cuil, viewModel.PhoneNumber) = ("María", "Sá", PersonCuil, Phone);

        await SaveAsync(viewModel);

        Assert.Equal(PartyWarning.LooksLikeCompany.OperatorText(), viewModel.Warning);
        Assert.Empty(port.Created);

        await viewModel.AcceptWarningCommand.ExecuteAsync(null);

        var (draft, accepted) = Assert.Single(port.Created);
        Assert.Equal(("María", "Sá", PartyKind.Person, false), (draft.FirstName, draft.LastName, draft.Kind, accepted));
        Assert.Null(viewModel.Warning);
    }

    /// <summary>Design D8: the missing identifiers are told in the same warning, and one confirmation covers both.</summary>
    [Fact]
    public async Task WithoutIdentifiers_OneConfirmationCoversBothWarnings()
    {
        var port = new FakePartyRegistry { OnCreate = RefusingUnaccepted };
        var viewModel = await NewFormAsync(port);
        (viewModel.FirstName, viewModel.LastName, viewModel.PhoneNumber) = ("Norte", "S.A.", Phone);

        await SaveAsync(viewModel);

        Assert.Equal(Both(PartyWarning.LooksLikeCompany, PartyRefusal.NoIdentifierNotAccepted), viewModel.Warning);
        Assert.Empty(port.Created);

        await viewModel.AcceptWarningCommand.ExecuteAsync(null);

        Assert.True(Assert.Single(port.Created).Accepted);
        Assert.NotNull(viewModel.Saved);
    }

    /// <summary>The same, when the name of someone saved is corrected: the acceptance reaches the write through the confirmation.</summary>
    [Fact]
    public async Task WithoutIdentifiers_TheAcceptanceAlsoCoversACorrection()
    {
        var port = new FakePartyRegistry { OnCorrect = (_, draft, accepted) => RefusingUnaccepted(draft, accepted) };
        var viewModel = await EditingAsync(port, Maria with { Cuil = null });
        viewModel.FirstName = "Mariana";

        await SaveAsync(viewModel);
        Assert.Equal(Both(PartyWarning.LooksLikeCompany, PartyRefusal.NoIdentifierNotAccepted), viewModel.Warning);
        await viewModel.AcceptWarningCommand.ExecuteAsync(null);
        await viewModel.ConfirmCommand.ExecuteAsync(null);

        Assert.True(Assert.Single(port.Corrected).Accepted);
    }

    /// <summary>An acceptance covers only what it was asked about: another draft without identifiers asks again.</summary>
    [Fact]
    public async Task AnAcceptance_DoesNotCarryOverToTheNextSave()
    {
        var port = new FakePartyRegistry { OnCreate = RefusingUnaccepted };
        var viewModel = await NewFormAsync(port);
        (viewModel.FirstName, viewModel.LastName, viewModel.PhoneNumber) = ("Norte", "S.A.", Phone);
        await SaveAsync(viewModel);
        await viewModel.AcceptWarningCommand.ExecuteAsync(null);

        viewModel.NewCommand.Execute(null);
        (viewModel.FirstName, viewModel.LastName, viewModel.PhoneNumber) = ("Hans", "Müller", Phone);
        await SaveAsync(viewModel);

        Assert.False(port.Created[^1].Accepted);
        Assert.Equal(PartyRefusal.NoIdentifierNotAccepted.OperatorText(), viewModel.Warning);
    }

    /// <summary>Test 8: a name already confirmed is not questioned when other data is corrected.</summary>
    [Fact]
    public async Task CorrectingThePhone_OfAPersonNamedLikeACompany_DoesNotWarn()
    {
        var port = new FakePartyRegistry();
        var viewModel = await EditingAsync(port, Maria);
        viewModel.PhoneNumber = "03493 429999";

        await SaveAsync(viewModel);

        Assert.Null(viewModel.Warning);
        Assert.Single(port.Corrected);
    }

    /// <summary>Test 13: a company loaded as a person is corrected on the same party, showing the old and new kind and name.</summary>
    [Fact]
    public async Task APersonBecomesACompany_AfterConfirmingKindAndName()
    {
        var port = new FakePartyRegistry();
        var stored = new PartyListing(Guid.NewGuid(), "Norte", "S.A.", "30123456", null, null, Phone, null);
        var viewModel = await EditingAsync(port, stored);
        viewModel.Kind = PartyKind.Company;
        viewModel.BusinessName = "Norte S.A.";
        viewModel.Cuil = CompanyCuit;

        await SaveAsync(viewModel);

        const string none = PartiesViewModel.AbsentValue;
        Assert.Equal(
            [
                new PartyChange("Tipo", "Persona", "Persona jurídica"),
                new PartyChange("Razón social", none, "Norte S.A."),
                new PartyChange("Nombre", "Norte", none),
                new PartyChange("Apellido", "S.A.", none),
                new PartyChange("DNI", "30123456", none),
                new PartyChange("CUIL o CUIT", none, CompanyCuit),
            ],
            viewModel.Pending!.Changes);
        Assert.Empty(port.Corrected);

        await viewModel.ConfirmCommand.ExecuteAsync(null);

        var (id, draft, _) = Assert.Single(port.Corrected);
        Assert.Equal((stored.Id, PartyKind.Company, "Norte S.A."), (id, draft.Kind, draft.BusinessName));
        Assert.Empty(port.Created);
    }

    /// <summary>Test 13, the other way.</summary>
    [Fact]
    public async Task ACompanyBecomesAPerson_AfterConfirming()
    {
        var port = new FakePartyRegistry();
        var viewModel = await EditingAsync(port, Norte);
        viewModel.Kind = PartyKind.Person;
        (viewModel.FirstName, viewModel.LastName, viewModel.Cuil) = ("Juan", "Pérez", PersonCuil);

        await SaveAsync(viewModel);
        Assert.Contains(new PartyChange("Tipo", "Persona jurídica", "Persona"), viewModel.Pending!.Changes);
        await viewModel.ConfirmCommand.ExecuteAsync(null);

        Assert.Equal((Norte.Id, PartyKind.Person), (port.Corrected.Single().Id, port.Corrected.Single().Draft.Kind));
    }

    /// <summary>Requirement 6: the kind cannot be changed against the number.</summary>
    [Fact]
    public async Task ChangingTheKind_KeepingAPersonsCuil_IsRefusedBesideIt()
    {
        var port = new FakePartyRegistry();
        var viewModel = await EditingAsync(port, Maria);
        viewModel.Kind = PartyKind.Company;
        viewModel.BusinessName = "Norte S.A.";

        await SaveAsync(viewModel);

        Assert.Equal(PartyRefusal.CuilOfAPerson.OperatorText(), viewModel.Errors[PartyField.Cuil]);
        Assert.Null(viewModel.Pending);
        Assert.Empty(port.Corrected);
    }

    /// <summary>Requirement 6: a business name asks to confirm; changing it again, or the kind, withdraws the question.</summary>
    [Fact]
    public async Task ACorrectedBusinessName_IsConfirmed_AndAnyEditWithdrawsTheQuestion()
    {
        var port = new FakePartyRegistry();
        var viewModel = await EditingAsync(port, Norte);

        viewModel.BusinessName = " Norte S.A. ";
        Assert.False(viewModel.HasChanges);
        viewModel.BusinessName = "NORTE S.A.";
        Assert.True(viewModel.HasChanges);

        await SaveAsync(viewModel);
        Assert.Equal([new PartyChange("Razón social", "Norte S.A.", "NORTE S.A.")], viewModel.Pending!.Changes);

        viewModel.BusinessName = "NORTE SA";
        Assert.Null(viewModel.Pending);
        await SaveAsync(viewModel);
        viewModel.Kind = PartyKind.Person;
        Assert.Null(viewModel.Pending);
        Assert.Empty(port.Corrected);
    }

    /// <summary>A company's contact data is corrected without a question, as a person's is.</summary>
    [Fact]
    public async Task ACompanysPhone_IsCorrectedWithoutAsking()
    {
        var port = new FakePartyRegistry();
        var viewModel = await EditingAsync(port, Norte);
        viewModel.PhoneNumber = "03493 429999";

        await SaveAsync(viewModel);

        Assert.Equal((PartyKind.Company, "Norte S.A."), (port.Corrected.Single().Draft.Kind, port.Corrected.Single().Draft.BusinessName));
        Assert.Equal(PartiesTexts.ContactSaved, viewModel.Saved!.Text);
    }

    [Fact]
    public async Task TheHint_SpeaksOfTheChosenKind()
    {
        var viewModel = await EditingAsync(new FakePartyRegistry(), Norte);
        Assert.Contains("razón social", viewModel.IdentityHint);

        viewModel.Kind = PartyKind.Person;
        Assert.Contains("apellido", viewModel.IdentityHint);
    }

    private static PartyResult RefusingUnaccepted(PartyDraft draft, bool accepted) => accepted
        ? PartyResult.Saved(new PartyListing(Guid.NewGuid(), draft.FirstName, draft.LastName, null, null, null, draft.PhoneNumber, null))
        : PartyResult.Refused(PartyRefusal.NoIdentifierNotAccepted);
}
