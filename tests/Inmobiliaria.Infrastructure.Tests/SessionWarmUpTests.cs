using System.Data.Common;
using Inmobiliaria.Infrastructure.Access;
using Inmobiliaria.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Inmobiliaria.Infrastructure.Tests;

/// <summary>
/// The background read after login (<see cref="SessionWarmUp"/>), with no database: whatever goes wrong, it never throws,
/// it reports the failure once and it disposes the context it created. Its read against a real database, as each role, is
/// in <see cref="AccountDirectoryTests"/>.
/// </summary>
public sealed class SessionWarmUpTests
{
    private sealed class ConnectionRefusedException : Exception
    {
    }

    private sealed class RefuseConnectionInterceptor : DbConnectionInterceptor
    {
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
            DbConnection connection, ConnectionEventData eventData, InterceptionResult result,
            CancellationToken cancellationToken = default) =>
            throw new ConnectionRefusedException();
    }

    private sealed class RefusingFactory : ISessionDbContextFactory
    {
        public List<InmobiliariaDbContext> Created { get; } = [];

        public InmobiliariaDbContext Create()
        {
            var options = new DbContextOptionsBuilder<InmobiliariaDbContext>()
                .UseNpgsql("Host=localhost;Database=never;Username=never;Password=never")
                .AddInterceptors(new RefuseConnectionInterceptor())
                .Options;

            var context = new InmobiliariaDbContext(options);
            Created.Add(context);
            return context;
        }

        public void UsePassword(string newPassword) => throw new NotSupportedException();

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    [Fact]
    public async Task AFailedWarmUp_NeverThrows_ReportsTheFailureOnce_AndDisposesItsContext()
    {
        var factory = new RefusingFactory();
        var failures = new List<Exception>();

        await SessionWarmUp.RunAsync(factory, new FixedClock(new DateOnly(2026, 12, 4)), failures.Add);

        Assert.IsType<ConnectionRefusedException>(Assert.Single(failures));
        var context = Assert.Single(factory.Created);
        Assert.Throws<ObjectDisposedException>(() => context.Model);
    }

    [Fact]
    public async Task AFactoryThatCannotCreate_IsReportedToo()
    {
        var failures = new List<Exception>();

        await SessionWarmUp.RunAsync(new ClosedFactory(), new FixedClock(new DateOnly(2026, 12, 4)), failures.Add);

        Assert.IsType<ObjectDisposedException>(Assert.Single(failures));
    }

    /// <summary>A session that already ended, as when the operator logs out before the warm-up starts.</summary>
    private sealed class ClosedFactory : ISessionDbContextFactory
    {
        public InmobiliariaDbContext Create() => throw new ObjectDisposedException(nameof(ClosedFactory));

        public void UsePassword(string newPassword) => throw new NotSupportedException();

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
