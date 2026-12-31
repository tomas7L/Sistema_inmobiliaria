namespace Inmobiliaria.Domain.Parties;

/// <summary>What a party is: a natural person, or a company (<i>persona jurídica</i>). Fixed texts in the database, so never renamed.</summary>
public enum PartyKind
{
    Person,
    Company,
}

/// <summary>
/// The one place that builds a party's shown name (personas-juridicas design D4). A person has two formats; a company is its
/// business name exactly as typed in both.
/// </summary>
/// <param name="Listed">"Surname, Name", as lists and recibos show a person.</param>
/// <param name="Full">"Name Surname", as sentences name a person.</param>
public readonly record struct PartyName(string Listed, string Full)
{
    public static PartyName Of(PartyKind kind, string? firstName, string? lastName, string? businessName) =>
        kind == PartyKind.Company
            ? new PartyName(businessName ?? string.Empty, businessName ?? string.Empty)
            : new PartyName($"{lastName}, {firstName}", $"{firstName} {lastName}");
}
