using Inmobiliaria.Domain.Accounts;
using Inmobiliaria.Domain.Collection;
using Inmobiliaria.Domain.Leasing;

namespace Inmobiliaria.Presentation.Tests.Fakes;

/// <summary>A scriptable <see cref="IAccountDirectory"/> that records every search text.</summary>
internal sealed class FakeAccountDirectory : IAccountDirectory
{
    public List<AccountListing> Listings { get; set; } = [];

    public List<string> Searches { get; } = [];

    /// <summary>When set, every search throws it.</summary>
    public Exception? Failure { get; set; }

    /// <summary>When set, every search waits for it before answering.</summary>
    public Task? Gate { get; set; }

    public async Task<IReadOnlyList<AccountListing>> SearchAsync(string text, CancellationToken ct = default)
    {
        Searches.Add(text);
        if (Gate is not null)
        {
            await Gate;
        }

        return Failure is null ? Listings.ToList() : throw Failure;
    }

    public List<Guid> Finds { get; } = [];

    public Task<AccountListing?> FindAsync(Guid accountId, CancellationToken ct = default)
    {
        Finds.Add(accountId);
        return Task.FromResult(Listings.SingleOrDefault(l => l.AccountId == accountId));
    }
}

/// <summary>A scriptable <see cref="IDueAdjustmentQuery"/> that records the dates it was asked for.</summary>
internal sealed class FakeDueAdjustmentQuery : IDueAdjustmentQuery
{
    public List<DueAdjustment> Due { get; set; } = [];

    public List<DateOnly> Calls { get; } = [];

    /// <summary>When set, every call waits for it, so a test can act while the desk awaits the adjustments.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public async Task<IReadOnlyList<DueAdjustment>> GetDueAsync(DateOnly asOf, CancellationToken ct = default)
    {
        Calls.Add(asOf);
        if (Gate is { } gate)
        {
            await gate.Task.WaitAsync(ct);
        }

        return Due.ToList();
    }
}

/// <summary>A scriptable <see cref="IReciboReader"/>: payments by collection id.</summary>
internal sealed class FakeReciboReader : IReciboReader
{
    public Dictionary<Guid, IssuedPayment> Payments { get; } = [];

    public List<Guid> CollectionReads { get; } = [];

    /// <summary>When true, a read by collection throws, as a lost connection would.</summary>
    public bool Throws { get; set; }

    public Task<IssuedPayment?> FindByNumberAsync(long reciboNumber, CancellationToken ct = default) =>
        Task.FromResult(Payments.Values.FirstOrDefault(p =>
            p.Locatario.Recibo.Number == reciboNumber || p.Propietario.Recibo.Number == reciboNumber));

    public Task<IssuedPayment?> GetByCollectionAsync(Guid collectionId, CancellationToken ct = default)
    {
        CollectionReads.Add(collectionId);
        return Throws
            ? throw new InvalidOperationException("connection lost")
            : Task.FromResult(Payments.GetValueOrDefault(collectionId));
    }

    public List<RecentCollection> Recent { get; set; } = [];

    public List<int> RecentLimits { get; } = [];

    public Task<IReadOnlyList<RecentCollection>> RecentAsync(int limit, CancellationToken ct = default)
    {
        RecentLimits.Add(limit);
        return Task.FromResult<IReadOnlyList<RecentCollection>>(Recent.Take(limit).ToList());
    }

    /// <summary>What a tenant search returns; empty unless a test sets it.</summary>
    public TenantSearchResult TenantResult { get; set; } = new([], HasMore: false);

    /// <summary>Every (text, limit) a tenant search was asked for, in order.</summary>
    public List<(string Text, int Limit)> TenantSearches { get; } = [];

    public Task<TenantSearchResult> SearchByTenantAsync(string text, int limit, CancellationToken ct = default)
    {
        TenantSearches.Add((text, limit));
        return Task.FromResult(TenantResult);
    }
}

/// <summary>A clock the test sets, so "today" is never the machine's.</summary>
internal sealed class FakeClock(DateOnly today) : IAgencyClock
{
    public DateOnly Today { get; set; } = today;
}
