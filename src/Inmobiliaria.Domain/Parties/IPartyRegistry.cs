namespace Inmobiliaria.Domain.Parties;

/// <summary>
/// What the Personas screen and the contract form do with persons (gestion-de-alquileres spec Requirements 1 to 3,
/// design §2.1): find them, create one and correct one. Anything an operator can cause comes back as a
/// <see cref="PartyRefusal"/>, never as an exception.
/// </summary>
public interface IPartyRegistry
{
    /// <summary>
    /// Everyone when <paramref name="text"/> is blank; otherwise the persons matching it by part of a name, ignoring
    /// case and accents, or by DNI or CUIL, ignoring dots and dashes.
    /// </summary>
    Task<IReadOnlyList<PartyListing>> SearchAsync(string? text, CancellationToken ct = default);

    /// <param name="acceptNoIdentifier">The operator accepted that a person with neither identifier cannot be checked for duplicates.</param>
    Task<PartyResult> CreateAsync(PartyDraft draft, bool acceptNoIdentifier, CancellationToken ct = default);

    /// <summary>Corrects a person in place. No history is kept, and issued recibos keep what they printed (spec Decision 29).</summary>
    /// <param name="acceptNoIdentifier">As in <see cref="CreateAsync"/>, since the checks of creating apply here too.</param>
    Task<PartyResult> CorrectAsync(Guid partyId, PartyDraft draft, bool acceptNoIdentifier, CancellationToken ct = default);
}

public sealed record PartyListing(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Dni,
    string? Cuil,
    string? Email,
    string? PhoneNumber,
    string? Domicile)
{
    public PartyKind Kind { get; init; } = PartyKind.Person;

    /// <summary>A company's business name; null for a person.</summary>
    public string? BusinessName { get; init; }

    /// <summary>The roles this person holds on contracts in force, without repeats, in the enum's order. Filled by a search, and empty on what a write returns.</summary>
    public IReadOnlyList<PartyRole> ActiveRoles { get; init; } = [];

    /// <summary>A record compares a list by reference, so two identical listings would read as different without this.</summary>
    public bool Equals(PartyListing? other) =>
        other is not null
        && Id == other.Id
        && Kind == other.Kind
        && BusinessName == other.BusinessName
        && FirstName == other.FirstName
        && LastName == other.LastName
        && Dni == other.Dni
        && Cuil == other.Cuil
        && Email == other.Email
        && PhoneNumber == other.PhoneNumber
        && Domicile == other.Domicile
        && ActiveRoles.SequenceEqual(other.ActiveRoles);

    public override int GetHashCode() =>
        HashCode.Combine(HashCode.Combine(Kind, BusinessName), Id, FirstName, LastName, Dni, Cuil, Email, HashCode.Combine(PhoneNumber, Domicile));

    /// <summary>"Surname, Name", or the business name.</summary>
    public string ListName => PartyName.Of(Kind, FirstName, LastName, BusinessName).Listed;

    /// <summary>"Name Surname", or the business name.</summary>
    public string FullName => PartyName.Of(Kind, FirstName, LastName, BusinessName).Full;

    /// <summary>A person with neither identifier shows a warning (spec Decision 28).</summary>
    public bool HasNoIdentifier => Dni is null && Cuil is null;

    public static PartyListing Of(Party party)
    {
        ArgumentNullException.ThrowIfNull(party);

        return new PartyListing(
            party.Id, party.FirstName, party.LastName, party.Dni, party.Cuil, party.Email, party.PhoneNumber, party.Domicile)
        {
            Kind = party.Kind,
            BusinessName = party.BusinessName,
        };
    }
}

public enum PartyRefusal
{
    NameMissing,

    /// <summary>A name with something other than letters, space, apostrophe, hyphen and dot, or with no letter.</summary>
    NameInvalid,

    NameTooLong,

    BusinessNameMissing,

    /// <summary>A business name with no letter, or with a semicolon or a line break.</summary>
    BusinessNameInvalid,

    BusinessNameTooLong,
    DniInvalid,

    /// <summary>Eleven digits with a check digit that does not match.</summary>
    CuilInvalid,

    /// <summary>Not eleven digits.</summary>
    CuilWrongLength,

    /// <summary>A company without a CUIT.</summary>
    CuitMissing,

    /// <summary>A person given a number whose prefix is a company's.</summary>
    CuitOfACompany,

    /// <summary>A company given a number whose prefix is a person's.</summary>
    CuilOfAPerson,

    PhoneInvalid,
    EmailInvalid,
    DomicileTooLong,

    /// <summary>Neither a phone nor an email (spec Decision 47).</summary>
    ContactMissing,

    DniTaken,
    CuilTaken,

    /// <summary>Neither identifier was given and the operator has not accepted it yet.</summary>
    NoIdentifierNotAccepted,

    /// <summary>The person being corrected is no longer there.</summary>
    PartyNotFound,
}

/// <param name="Party">The person written, on success.</param>
/// <param name="Holder">Who already holds the identifier, on <see cref="PartyRefusal.DniTaken"/> or <see cref="PartyRefusal.CuilTaken"/>.</param>
public sealed record PartyResult(PartyRefusal? Refusal, PartyListing? Party, PartyListing? Holder)
{
    public bool Succeeded => Refusal is null;

    public static PartyResult Saved(PartyListing party) => new(null, party, null);

    public static PartyResult Refused(PartyRefusal refusal, PartyListing? holder = null) => new(refusal, null, holder);
}

public static class PartyRefusalText
{
    /// <param name="refusal">The refusal.</param>
    /// <param name="holderName">Who holds the identifier, named by the two "taken" refusals.</param>
    public static string OperatorText(this PartyRefusal refusal, string? holderName = null) => refusal switch
    {
        PartyRefusal.NameMissing =>
            "Escriba el nombre y el apellido de la persona.",
        PartyRefusal.DniInvalid =>
            "El DNI debe tener entre 6 y 8 números.",
        PartyRefusal.NameInvalid =>
            "Use solo letras, espacios, apóstrofo, guion o punto.",
        PartyRefusal.NameTooLong =>
            $"Puede tener hasta {PartyDraftRules.MaximumNameLength} caracteres.",
        PartyRefusal.BusinessNameMissing =>
            "Escriba la razón social.",
        PartyRefusal.BusinessNameInvalid =>
            "Debe tener al menos una letra y no puede llevar punto y coma.",
        PartyRefusal.BusinessNameTooLong =>
            $"La razón social puede tener hasta {PartyDraftRules.MaximumBusinessNameLength} caracteres.",
        PartyRefusal.CuitMissing =>
            "Escriba el CUIT de la persona jurídica.",
        PartyRefusal.CuitOfACompany =>
            "Ese CUIT es de una persona jurídica. Revise el número o el tipo elegido.",
        PartyRefusal.CuilOfAPerson =>
            "Ese número es de una persona, no de una persona jurídica. Revise el número o el tipo elegido.",
        PartyRefusal.CuilInvalid =>
            "El último número del CUIL o CUIT no corresponde. Revíselo.",
        PartyRefusal.CuilWrongLength =>
            "El CUIL o CUIT tiene 11 números.",
        PartyRefusal.PhoneInvalid =>
            "Use números, espacios, guiones, paréntesis y un + al principio, con 8 a 15 números.",
        PartyRefusal.EmailInvalid =>
            "Escriba un email completo, como nombre@ejemplo.com.",
        PartyRefusal.DomicileTooLong =>
            $"Puede tener hasta {PartyDraftRules.MaximumDomicileLength} caracteres.",
        PartyRefusal.ContactMissing =>
            "Cargue un teléfono o un email: al menos uno de los dos.",
        PartyRefusal.DniTaken =>
            $"Ese DNI ya lo tiene {holderName ?? "otra persona"}.",
        PartyRefusal.CuilTaken =>
            $"Ese CUIL o CUIT ya lo tiene {holderName ?? "otra persona"}.",
        PartyRefusal.NoIdentifierNotAccepted =>
            "Sin DNI ni CUIL no se pueden detectar duplicados de esta persona. Confirme si quiere guardarla igual.",
        PartyRefusal.PartyNotFound =>
            "La persona ya no existe. Actualice la lista.",
        _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "A refusal without operator text."),
    };

    /// <param name="warning">The warning.</param>
    public static string OperatorText(this PartyWarning warning) => warning switch
    {
        PartyWarning.CuilDoesNotCarryDni =>
            "El CUIL o CUIT no contiene ese DNI. Revise los dos; si están bien, guárdela igual.",
        PartyWarning.DniWithoutCuil =>
            "Falta el CUIL o CUIT. Si no lo tiene a mano, guárdela igual.",
        PartyWarning.LooksLikeCompany =>
            "Por el nombre parece una persona jurídica. Si lo es, vuelva y elija ese tipo; si es una persona, guárdela igual.",
        _ => throw new ArgumentOutOfRangeException(nameof(warning), warning, "A warning without operator text."),
    };
}
