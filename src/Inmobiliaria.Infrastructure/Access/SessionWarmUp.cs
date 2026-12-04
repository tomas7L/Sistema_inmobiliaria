using Inmobiliaria.Domain.Accounts;
using Inmobiliaria.Infrastructure.Persistence;

namespace Inmobiliaria.Infrastructure.Access;

/// <summary>
/// The read done in the background right after login, so the operator's first search does not pay for preparing the
/// database layer. Measured against the test database on 2026-12-04, the first cash-desk search took 1.6 s: about 0.8 s
/// building the EF model and 0.4 s compiling its queries, both once per run, and only 0.36 s in the queries themselves.
/// The connection was not the cost: the one login opens stays in the pool. This reads every account listing, as the
/// desk's search does, through its own context, and writes nothing.
/// </summary>
public static class SessionWarmUp
{
    /// <summary>
    /// Never throws. A failure is handed to <paramref name="onFailure"/> and nothing else happens: the operator asked for
    /// nothing, and the next real read reports its own failure on the screen. That holds only while
    /// <paramref name="onFailure"/> does not throw itself, so a caller guards it.
    /// </summary>
    public static async Task RunAsync(
        ISessionDbContextFactory factory, IAgencyClock clock, Action<Exception> onFailure, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(onFailure);

        try
        {
            await using var context = factory.Create();
            await AccountListings.ReadAllAsync(context, clock.Today, ct);
        }
        catch (Exception exception)
        {
            onFailure(exception);
        }
    }
}
