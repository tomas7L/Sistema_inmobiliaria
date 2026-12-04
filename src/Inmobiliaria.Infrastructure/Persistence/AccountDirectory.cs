using Inmobiliaria.Domain.Accounts;
using Inmobiliaria.Domain.Collection;

namespace Inmobiliaria.Infrastructure.Persistence;

/// <summary>
/// The only implementation of <see cref="IAccountDirectory"/> (ui-de-cobranza design section 5.1). It reads
/// every account through <see cref="AccountListings"/>, the same text the mora worklist shows, and never
/// materialises accruals (unlike <see cref="MoraWorklistQuery"/>): a search writes nothing. The text match is
/// <see cref="AccountSearch"/>, in memory, and also finds the tenants' and lessors' DNIs, which no listing shows.
/// </summary>
public sealed class AccountDirectory : IAccountDirectory
{
    private readonly InmobiliariaDbContext _context;
    private readonly IAgencyClock _clock;

    public AccountDirectory(InmobiliariaDbContext context, IAgencyClock clock)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(clock);

        _context = context;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AccountListing>> SearchAsync(string text, CancellationToken ct = default)
    {
        if (!AccountSearch.IsSearchable(text))
        {
            return [];
        }

        // A contract loaded by mistake is not offered for collection; one that ended for any other reason stays, since it can owe.
        var entries = (await AccountListings.ReadAllAsync(_context, _clock.Today, ct)).Where(e => !e.LoadedByMistake);

        return AccountSearch.Select(
                entries,
                text,
                e => [e.Listing.Tenants, e.Listing.Lessors, e.Listing.Units, e.Listing.ContractShortId, .. e.Dnis],
                e => e.Listing.Tenants,
                e => e.Listing.AccountId.ToString("N"))
            .Select(e => e.Listing)
            .ToList();
    }

    public async Task<AccountListing?> FindAsync(Guid accountId, CancellationToken ct = default) =>
        (await AccountListings.ReadAllAsync(_context, _clock.Today, ct))
            .Where(e => !e.LoadedByMistake && e.Listing.AccountId == accountId)
            .Select(e => e.Listing)
            .SingleOrDefault();
}
