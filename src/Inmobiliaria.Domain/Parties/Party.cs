namespace Inmobiliaria.Domain.Parties;

/// <summary>
/// One identity record per person or company, independent of any role they hold on any
/// contract. DNI and CUIL are natural keys, both optional (a foreign tenant may have
/// neither an Argentine DNI on file yet). No role or contract data is stored here.
/// </summary>
public sealed class Party
{
    public Guid Id { get; }

    public PartyKind Kind { get; private set; }

    /// <summary>Null for a company, like <see cref="LastName"/> and <see cref="Dni"/>.</summary>
    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }

    /// <summary>A company's <i>razón social</i>; null for a person.</summary>
    public string? BusinessName { get; private set; }
    public string? Dni { get; private set; }
    public string? Cuil { get; private set; }
    public string? Email { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Domicile { get; private set; }

    /// <summary>"Surname, Name", or the business name.</summary>
    public string ListName => PartyName.Of(Kind, FirstName, LastName, BusinessName).Listed;

    /// <summary>"Name Surname", or the business name.</summary>
    public string FullName => PartyName.Of(Kind, FirstName, LastName, BusinessName).Full;

    /// <summary>EF Core materialization only: the public constructor refuses a row without a first name, as a company's is.</summary>
    private Party()
    {
    }

    /// <summary>A person. A company is made by <see cref="Company"/>.</summary>
    public Party(
        Guid id,
        string firstName,
        string lastName,
        string? dni = null,
        string? cuil = null,
        string? email = null,
        string? phoneNumber = null,
        string? domicile = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);

        Id = id;
        FirstName = firstName;
        LastName = lastName;
        Dni = dni;
        Cuil = cuil;
        Email = email;
        PhoneNumber = phoneNumber;
        Domicile = domicile;
    }

    /// <summary>A company: a business name and a CUIT, and never a first name, a last name or a DNI.</summary>
    public static Party Company(
        Guid id,
        string businessName,
        string cuit,
        string? email = null,
        string? phoneNumber = null,
        string? domicile = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(businessName);
        ArgumentException.ThrowIfNullOrWhiteSpace(cuit);

        return new Party(id, businessName, cuit, email, phoneNumber, domicile);
    }

    private Party(Guid id, string businessName, string cuit, string? email, string? phoneNumber, string? domicile)
    {
        Id = id;
        Kind = PartyKind.Company;
        BusinessName = businessName;
        Cuil = cuit;
        Email = email;
        PhoneNumber = phoneNumber;
        Domicile = domicile;
    }

    public void UpdateContactInfo(string? email, string? phoneNumber, string? domicile)
    {
        Email = email;
        PhoneNumber = phoneNumber;
        Domicile = domicile;
    }

    /// <summary>
    /// Corrects name, DNI and CUIL in place (gestion-de-alquileres spec Decision 29). The constructor keeps storing
    /// what it is given; this path stores identifiers normalized and refuses an invalid one, as the registry has
    /// already checked them by then. A company corrected this way becomes a person: same record, same contracts.
    /// </summary>
    public void CorrectIdentity(string firstName, string lastName, string? dni, string? cuil)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);

        var normalizedDni = PartyIdentifiers.NormalizeDni(dni);
        if (normalizedDni is not null && !PartyIdentifiers.IsValidDni(normalizedDni))
        {
            throw new ArgumentException("Not a valid DNI.", nameof(dni));
        }

        var normalizedCuil = PartyIdentifiers.NormalizeCuil(cuil);
        if (normalizedCuil is not null && !PartyIdentifiers.IsValidCuil(normalizedCuil))
        {
            throw new ArgumentException("Not a valid CUIL.", nameof(cuil));
        }

        Kind = PartyKind.Person;
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        BusinessName = null;
        Dni = normalizedDni;
        Cuil = normalizedCuil;
    }

    /// <summary>
    /// Corrects a company's business name and CUIT in place. A person corrected this way becomes a company, keeping the same
    /// record and so its contracts (personas-juridicas spec Decision 12).
    /// </summary>
    public void CorrectAsCompany(string businessName, string cuit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(businessName);

        var normalizedCuit = PartyIdentifiers.NormalizeCuil(cuit);
        if (!PartyIdentifiers.IsValidCuil(normalizedCuit))
        {
            throw new ArgumentException("Not a valid CUIT.", nameof(cuit));
        }

        Kind = PartyKind.Company;
        FirstName = null;
        LastName = null;
        BusinessName = businessName.Trim();
        Dni = null;
        Cuil = normalizedCuit;
    }
}
