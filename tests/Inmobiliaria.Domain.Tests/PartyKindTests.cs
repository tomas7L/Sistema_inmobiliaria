using Inmobiliaria.Domain.Parties;

namespace Inmobiliaria.Domain.Tests;

/// <summary>
/// personas-juridicas spec Tests 1, 2, 5 and 8 as pure rules, and the entity behind Test 13. Every CUIT is fictional and carries its
/// right check digit, so a refusal can only come from the rule under test.
/// </summary>
public class PartyKindTests
{
    private const string CompanyCuit = "30-11111111-8";
    private const string PersonCuil = "20-11111111-2";
    private const string Phone = "03493 421234";

    private static PartyDraft Company(string? name = "Norte S.A.", string? cuit = CompanyCuit, string? phone = Phone, string? email = null) =>
        new(null, null, null, cuit, email, phone, null, PartyKind.Company, name);

    private static PartyDraft Person(string first, string last, string? cuil = null, string? dni = null) =>
        new(first, last, dni, cuil, null, Phone);

    private static PartyListing Stored(string first, string last) => new(Guid.NewGuid(), first, last, null, null, null, Phone, null);

    /// <summary>Test 1.</summary>
    [Fact]
    public void ACompany_NeedsItsNameItsCuitAndAContact_AllToldAtOnce()
    {
        Assert.Empty(PartyDraftRules.Problems(Company()));
        Assert.Empty(PartyDraftRules.Problems(Company(phone: null, email: "norte@example.com")));
        Assert.Equal(
            [
                new PartyProblem(PartyField.BusinessName, PartyRefusal.BusinessNameMissing),
                new PartyProblem(PartyField.Cuil, PartyRefusal.CuitMissing),
                new PartyProblem(PartyField.Contact, PartyRefusal.ContactMissing),
            ],
            PartyDraftRules.Problems(Company(" ", null, null)));
        Assert.Equal(PartyRefusal.CuitMissing, PartyDraftRules.Check(Company(cuit: null), acceptNoIdentifier: true));
    }

    /// <summary>Test 1: the CUIT keeps the check-digit rule a person's number has.</summary>
    [Theory]
    [InlineData("30-11111111-7", PartyRefusal.CuilInvalid)]
    [InlineData("30-1111111-8", PartyRefusal.CuilWrongLength)]
    public void ACompanysCuit_IsCheckedLikeAPersons(string cuit, PartyRefusal refusal)
    {
        Assert.Equal([new PartyProblem(PartyField.Cuil, refusal)], PartyDraftRules.Problems(Company(cuit: cuit)));
    }

    /// <summary>Test 2.</summary>
    [Theory]
    [InlineData("3 Hermanos S.R.L.", true)]
    [InlineData("Ríos & Cía. (en formación)", true)]
    [InlineData("Ríos, Hijos S.A.", true)]
    [InlineData("Ríos; Hijos S.A.", false)]
    [InlineData("Ríos\nHijos S.A.", false)]
    [InlineData("Ríos\u2028Hijos S.A.", false)]
    [InlineData("123", false)]
    public void ABusinessName_TakesAnythingButASemicolonOrALineBreak(string name, bool accepted)
    {
        PartyProblem[] expected = accepted ? [] : [new PartyProblem(PartyField.BusinessName, PartyRefusal.BusinessNameInvalid)];

        Assert.Equal(expected, PartyDraftRules.Problems(Company(name)));
    }

    /// <summary>Test 2.</summary>
    [Fact]
    public void ABusinessNameOf120CharactersPasses_And121DoNot()
    {
        Assert.Empty(PartyDraftRules.Problems(Company(new string('a', 120))));
        Assert.Equal(
            [new PartyProblem(PartyField.BusinessName, PartyRefusal.BusinessNameTooLong)],
            PartyDraftRules.Problems(Company(new string('a', 121))));
    }

    /// <summary>Test 5: only the other kind's known prefixes are refused; one of neither list passes for both.</summary>
    [Theory]
    [InlineData("20111111112", true, false)]
    [InlineData("23111111111", true, false)]
    [InlineData("24111111118", true, false)]
    [InlineData("27111111117", true, false)]
    [InlineData("30111111118", false, true)]
    [InlineData("33111111117", false, true)]
    [InlineData("34111111113", false, true)]
    [InlineData("25111111114", true, true)]
    [InlineData("50111111119", true, true)]
    public void TheCuitMatchesTheKind(string cuit, bool forAPerson, bool forACompany)
    {
        PartyProblem[] person = forAPerson ? [] : [new PartyProblem(PartyField.Cuil, PartyRefusal.CuitOfACompany)];
        PartyProblem[] company = forACompany ? [] : [new PartyProblem(PartyField.Cuil, PartyRefusal.CuilOfAPerson)];

        Assert.Equal(person, PartyDraftRules.Problems(Person("Juan", "Pérez", cuit)));
        Assert.Equal(company, PartyDraftRules.Problems(Company(cuit: cuit)));
    }

    /// <summary>Test 8.</summary>
    [Theory]
    [InlineData("Norte", "S.A.", true)]
    [InlineData("Norte", "SA", true)]
    [InlineData("Norte", "S. A.", true)]
    [InlineData("Norte", "s.r.l.", true)]
    [InlineData("Norte", "SAS", true)]
    [InlineData("Norte SA", "Sunchales", true)]
    [InlineData("Ana", "Norte SA", true)]
    [InlineData("María", "Sá", true)]
    [InlineData("Ana", "Sasso", false)]
    [InlineData("Rosa", "Casas", false)]
    [InlineData("Teresa", "Orsa", false)]
    [InlineData("Ana", "Sa Pérez", false)]
    public void APersonNamedLikeACompany_Warns(string first, string last, bool warns)
    {
        PartyWarning[] expected = warns ? [PartyWarning.LooksLikeCompany] : [];

        Assert.Equal(expected, PartyDraftRules.Warnings(Person(first, last)));
        Assert.Empty(PartyDraftRules.Warnings(Company($"{first} {last}")));
    }

    /// <summary>Test 8: the name was confirmed when it was saved, so only a new name is questioned.</summary>
    [Fact]
    public void ASavedName_IsNotQuestionedAgain()
    {
        var stored = Stored("María", "Sá");

        Assert.Empty(PartyDraftRules.Warnings(Person("María", "Sá"), stored));
        Assert.Equal([PartyWarning.LooksLikeCompany], PartyDraftRules.Warnings(Person("Mariana", "Sá"), stored));
        Assert.Equal(
            [PartyWarning.LooksLikeCompany],
            PartyDraftRules.Warnings(Person("Norte", "S.A."), stored with { Kind = PartyKind.Company, FirstName = null, LastName = null, BusinessName = "Norte S.A." }));
    }

    [Fact]
    public void ItsWarning_ComesTogetherWithTheIdentifiers()
    {
        Assert.Equal(
            [PartyWarning.LooksLikeCompany, PartyWarning.DniWithoutCuil],
            PartyDraftRules.Warnings(Person("María", "Sá", dni: "30123456")));
    }

    /// <summary>Test 4's rule: what was typed for the kind not chosen is never sent.</summary>
    [Fact]
    public void TheFieldsOfTheOtherKind_AreDropped()
    {
        var mixed = new PartyDraft("Juan", "Pérez", "30123456", CompanyCuit, " ", Phone, "Alem 1", PartyKind.Company, " Norte S.A. ");

        Assert.Equal(
            new PartyDraft(null, null, null, "30111111118", null, Phone, "Alem 1", PartyKind.Company, "Norte S.A."), mixed.Normalized());
        Assert.Null((mixed with { Kind = PartyKind.Person }).Normalized().BusinessName);
    }

    [Fact]
    public void ACompanyIsNamedAsTyped_AndAPersonKeepsBothFormats()
    {
        var company = Party.Company(Guid.NewGuid(), "3 Hermanos S.R.L.", "30111111118");
        var person = new Party(Guid.NewGuid(), "Juan", "Pérez");

        Assert.Equal(("3 Hermanos S.R.L.", "3 Hermanos S.R.L."), (company.ListName, company.FullName));
        Assert.Equal(("Pérez, Juan", "Juan Pérez"), (person.ListName, person.FullName));
        Assert.Equal((company.ListName, company.FullName), (PartyListing.Of(company).ListName, PartyListing.Of(company).FullName));
        Assert.Equal((person.ListName, person.FullName), (PartyListing.Of(person).ListName, PartyListing.Of(person).FullName));
    }

    /// <summary>Test 13: the same party changes kind, both ways, and keeps nothing of the old one.</summary>
    [Fact]
    public void CorrectingTheKind_KeepsTheParty_AndClearsTheOldFields()
    {
        var party = new Party(Guid.NewGuid(), "Norte", "S.A.", "30123456", null, "norte@example.com");
        var id = party.Id;

        party.CorrectAsCompany(" Norte S.A. ", CompanyCuit);
        Assert.Equal(
            (id, PartyKind.Company, "Norte S.A.", (string?)null, (string?)null, (string?)null, "30111111118", "norte@example.com"),
            (party.Id, party.Kind, party.BusinessName, party.FirstName, party.LastName, party.Dni, party.Cuil, party.Email));

        party.CorrectIdentity("Juan", "Pérez", "30123456", PersonCuil);
        Assert.Equal(
            (id, PartyKind.Person, (string?)null, "Juan", "Pérez", "30123456", "20111111112"),
            (party.Id, party.Kind, party.BusinessName, party.FirstName, party.LastName, party.Dni, party.Cuil));
    }

    [Theory]
    [InlineData(" ", CompanyCuit)]
    [InlineData("Norte S.A.", "30-11111111-7")]
    [InlineData("Norte S.A.", " ")]
    public void CorrectAsCompany_RefusesWhatTheRulesRefuse_AndChangesNothing(string name, string cuit)
    {
        var party = new Party(Guid.NewGuid(), "Juan", "Pérez", "30123456");

        Assert.Throws<ArgumentException>(() => party.CorrectAsCompany(name, cuit));

        Assert.Equal((PartyKind.Person, "Juan", "30123456"), (party.Kind, party.FirstName, party.Dni));
    }

    /// <summary>Two listings that differ only in kind or business name are different: a list on screen must see the change.</summary>
    [Fact]
    public void AListingsEquality_CountsItsKindAndBusinessName()
    {
        var listing = PartyListing.Of(Party.Company(Guid.NewGuid(), "Norte S.A.", "30111111118"));

        Assert.Equal(listing, listing with { });
        Assert.NotEqual(listing, listing with { BusinessName = "Norte SA" });
        Assert.NotEqual(listing, listing with { Kind = PartyKind.Person });
    }

    [Fact]
    public void EachNewRefusal_HasItsOwnText()
    {
        var texts = Enum.GetValues<PartyRefusal>().Select(r => r.OperatorText()).ToList();

        Assert.All(texts, t => Assert.False(string.IsNullOrWhiteSpace(t)));
        Assert.NotEqual(PartyRefusal.CuitOfACompany.OperatorText(), PartyRefusal.CuilOfAPerson.OperatorText());
        Assert.Contains("persona jurídica", PartyWarning.LooksLikeCompany.OperatorText());
    }
}
