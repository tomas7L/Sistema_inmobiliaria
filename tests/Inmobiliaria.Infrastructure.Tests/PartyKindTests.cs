using Inmobiliaria.Domain.Leasing;
using Inmobiliaria.Domain.Parties;
using Inmobiliaria.Domain.Shared;
using Inmobiliaria.Domain.Units;
using Inmobiliaria.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Inmobiliaria.Infrastructure.Tests;

/// <summary>
/// personas-juridicas spec Tests 3, 6, 7 and 9 to 14 against real Postgres. The adjustment and index screens' names are in their
/// own test files, beside the seeds they need. All names and CUITs are fictional.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class PartyKindTests
{
    private const string BeforeKinds = "20261113165451_RevokeSupabaseApiRoles";
    private const string TenantName = "3 Hermanos S.R.L.";
    private const string LessorName = "Construcción Ñandú, Ríos y Cía. S.A.";
    private const string TenantCuit = "30111111118";
    private const string LessorCuit = "33111111117";
    private const string Phone = "03493 421234";

    private static readonly FixedClock Clock = new(DeskWorld.Today);

    private readonly PostgresFixture _fixture;

    public PartyKindTests(PostgresFixture fixture) => _fixture = fixture;

    private static PartyRegistry Registry(DeskWorld world) => new(world.NewContext());

    private static PartyDraft Company(string name, string cuit, string? email = null) =>
        new(null, null, null, cuit, email, Phone, null, PartyKind.Company, name);

    private static async Task<PartyListing> SavedAsync(Task<PartyResult> call)
    {
        var result = await call;
        Assert.True(result.Succeeded, $"Refused: {result.Refusal}.");
        return result.Party!;
    }

    private static async Task<(Guid Contract, Guid Tenant, Guid Lessor)> PartiesOfAsync(DeskWorld world, Guid account)
    {
        await using var read = world.NewContext();
        var contract = (await read.ContractAccounts.AsNoTracking().SingleAsync(a => a.Id == account)).ContractId;
        var parties = await read.ContractParties.AsNoTracking().Where(p => p.ContractId == contract).ToListAsync();
        return (contract, parties.Single(p => p.Role == PartyRole.Tenant).PartyId, parties.Single(p => p.Role == PartyRole.Lessor).PartyId);
    }

    /// <summary>A contract with rent owed whose tenant and lessor, loaded as persons, are corrected to companies.</summary>
    private static async Task<(Guid Account, Guid Contract, Guid Tenant, Guid Lessor)> SeedCompaniesAsync(DeskWorld world, string? tenantEmail = null)
    {
        var account = await world.SeedAccountAsync();
        await world.MaterialiseAsync(account, DeskWorld.Today);
        var (contract, tenant, lessor) = await PartiesOfAsync(world, account);
        await SavedAsync(Registry(world).CorrectAsync(tenant, Company(TenantName, TenantCuit, tenantEmail), false));
        await SavedAsync(Registry(world).CorrectAsync(lessor, Company(LessorName, LessorCuit), false));
        return (account, contract, tenant, lessor);
    }

    /// <summary>Test 3: the table itself keeps the kinds apart.</summary>
    [SkippableTheory]
    [InlineData("'Company', NULL, NULL, 'Norte S.A.', '30123456', '30111111118'")]
    [InlineData("'Company', 'Ana', NULL, 'Norte S.A.', NULL, '30111111118'")]
    [InlineData("'Company', NULL, 'Ríos', 'Norte S.A.', NULL, '30111111118'")]
    [InlineData("'Company', NULL, NULL, NULL, NULL, '30111111118'")]
    [InlineData("'Company', NULL, NULL, 'Norte S.A.', NULL, NULL")]
    [InlineData("'Person', 'Ana', 'Ríos', 'Norte S.A.', NULL, NULL")]
    [InlineData("'Person', NULL, 'Ríos', NULL, NULL, NULL")]
    [InlineData("'Person', 'Ana', NULL, NULL, NULL, NULL")]
    [InlineData("'Otro', 'Ana', 'Ríos', NULL, NULL, NULL")]
    public async Task TheDatabase_RefusesAPartyThatMixesTheKinds(string values)
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        await using var connection = await ReciboTestSupport.OpenAsync(world.Database.Context);

        var refused = await Assert.ThrowsAsync<PostgresException>(() => ReciboTestSupport.ExecAsync(
            connection, $"INSERT INTO parties (id, kind, first_name, last_name, business_name, dni, cuil) VALUES (gen_random_uuid(), {values})"));

        Assert.Equal("ck_parties_kind", refused.ConstraintName);
    }

    /// <summary>Test 6: one number, one holder, whatever its kind. The prefix of neither list is what lets both kinds type it.</summary>
    [SkippableFact]
    public async Task ACuit_IsUniqueAcrossBothKinds_AndTheRefusalNamesTheHolder()
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        await SavedAsync(Registry(world).CreateAsync(new PartyDraft("Juan", "Pérez", null, "25-11111111-4"), false));
        await SavedAsync(Registry(world).CreateAsync(Company("Norte S.A.", "50-11111111-9"), false));

        var company = await Registry(world).CreateAsync(Company("Sur S.A.", "25111111114"), false);
        var person = await Registry(world).CreateAsync(new PartyDraft("Ana", "Ríos", null, "50111111119"), false);

        Assert.Equal((PartyRefusal.CuilTaken, "Juan Pérez"), (company.Refusal, company.Holder?.FullName));
        Assert.Equal((PartyRefusal.CuilTaken, "Norte S.A."), (person.Refusal, person.Holder?.FullName));
        Assert.Equal(2, await world.CountAsync("SELECT count(*) FROM parties"));
    }

    /// <summary>Test 7: a row from before the prefix rule is listed and found, and refused only when saved again as it is.</summary>
    [SkippableFact]
    public async Task APersonStoredWithACompanysCuit_IsStillFound()
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        var id = Guid.NewGuid();
        await using (var seed = world.NewContext())
        {
            seed.Parties.Add(new Party(id, "Norte", "S.A.", null, TenantCuit));
            await seed.SaveChangesAsync();
        }

        Assert.Equal(id, Assert.Single(await Registry(world).SearchAsync("30-11111111-8")).Id);
        Assert.Equal(PartyRefusal.CuitOfACompany, (await Registry(world).CorrectAsync(id, new PartyDraft("Norte", "S.A.", null, TenantCuit), false)).Refusal);
        Assert.Equal("Norte S.A.", (await SavedAsync(Registry(world).CorrectAsync(id, Company("Norte S.A.", TenantCuit), false))).ListName);
    }

    /// <summary>Test 9: a company, with a comma in its name, and a person read back from the recibo as those two lessors.</summary>
    [SkippableFact]
    public async Task ARecibo_KeepsACompanyAndAPersonAsItsLessors()
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        var (account, contract, _, _) = await SeedCompaniesAsync(world);
        var ana = await SavedAsync(Registry(world).CreateAsync(new PartyDraft("Ana", "Ríos", "28111222"), false));
        await using (var connection = await ReciboTestSupport.OpenAsync(world.Database.Context))
        {
            await ReciboTestSupport.ExecAsync(
                connection, "INSERT INTO contract_parties (contract_id, party_id, role) VALUES (@c, @p, 'Lessor')", ("c", contract), ("p", ana.Id));
        }

        var paid = await DeskWorld.PayAsync(world.NewDesk(), account);
        Assert.True(paid.Succeeded, paid.Refusal?.ToString());
        var issued = (await new ReciboReader(world.NewContext()).GetByCollectionAsync(paid.CollectionId!.Value))!;

        foreach (var recibo in new[] { issued.Locatario.Recibo, issued.Propietario.Recibo })
        {
            Assert.Equal(TenantName, recibo.Header.Tenant);
            Assert.Equal([LessorName, "Ríos, Ana"], recibo.Header.Lessors);
        }
    }

    /// <summary>Test 10: every read that names a party names a company as typed.</summary>
    [SkippableFact]
    public async Task EveryRead_NamesACompanyAsTyped()
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        var (account, contract, tenant, _) = await SeedCompaniesAsync(world, "tres@example.com");
        InmobiliariaDbContext Context() => world.NewContext();

        var account_ = Assert.Single(await new AccountDirectory(Context(), Clock).SearchAsync("hermanos"));
        Assert.Equal((TenantName, LessorName), (account_.Tenants, account_.Lessors));

        var contracts = new ContractRegistry(Context(), Clock, DeskWorld.Terms);
        var listed = Assert.Single(await contracts.ListAsync(null, null));
        Assert.Equal((TenantName, LessorName), (listed.Tenants, listed.Lessors));
        Assert.Equal([LessorName, TenantName], (await contracts.DetailAsync(contract))!.Parties.Select(p => p.Name).Order(StringComparer.Ordinal).Reverse());

        await using (var mora = Context())
        {
            var owing = await new MoraWorklistQuery(mora, new AccountMaterialiser(mora)).GetAccountsInMoraAsync(DeskWorld.Today, DeskWorld.Terms);
            Assert.Equal(TenantName, Assert.Single(owing).Tenants);
        }

        Assert.Equal(TenantName, Assert.Single(await new GoLiveSetup(Context(), Clock).ListContractsAsync()).Tenants);
        Assert.Equal(TenantName, Assert.Single(await new UnitRegistry(Context()).ListAsync()).Covering!.TenantName);

        var board = await new TenantNoticeDesk(Context(), Clock, DeskWorld.Terms, new FakeNoticeSender()).ReadAsync();
        Assert.Equal(TenantName, Assert.Single(board.ToSend).Tenant);

        await SavedAsync(Registry(world).CorrectAsync(tenant, Company(TenantName, TenantCuit), false));
        var noEmail = await new TenantNoticeDesk(Context(), Clock, DeskWorld.Terms, new FakeNoticeSender()).ReadAsync();
        Assert.Equal(TenantName, Assert.Single(noEmail.NoEmail).Tenant);

        var paid = await DeskWorld.PayAsync(world.NewDesk(), account);
        Assert.True(paid.Succeeded, paid.Refusal?.ToString());
        Assert.Equal(TenantName, Assert.Single(await new ReciboReader(Context()).RecentAsync(5)).Tenant);
    }

    /// <summary>Test 11.</summary>
    [SkippableFact]
    public async Task ACompany_IsFoundByNameAndCuit_AndListedInItsPlace()
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        await SavedAsync(Registry(world).CreateAsync(new PartyDraft("Ana", "Díaz", "28111222"), false));
        var company = await SavedAsync(Registry(world).CreateAsync(Company(LessorName, LessorCuit), false));
        await SavedAsync(Registry(world).CreateAsync(new PartyDraft("Juan", "Bravo", "30123456"), false));

        Assert.Equal(company.Id, Assert.Single(await Registry(world).SearchAsync("nandu")).Id);
        Assert.Equal(company.Id, Assert.Single(await Registry(world).SearchAsync("33-11111111-7")).Id);
        Assert.Equal(["Bravo, Juan", LessorName, "Díaz, Ana"], (await Registry(world).SearchAsync(null)).Select(p => p.ListName));
    }

    /// <summary>Test 12, and the contract form's warning for a tenant without an email names the company.</summary>
    [SkippableFact]
    public async Task ACompany_HoldsAnyRoleOnAContract()
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        var tenant = await SavedAsync(Registry(world).CreateAsync(Company(TenantName, TenantCuit), false));
        var lessor = await SavedAsync(Registry(world).CreateAsync(Company(LessorName, LessorCuit), false));
        var codebtor = await SavedAsync(Registry(world).CreateAsync(Company("Sur S.A.", "34111111113"), false));
        var unit = new PropertyUnit(Guid.NewGuid(), new Address("Alem", "1258", "Sunchales", "Santa Fe", "2322"));
        await using (var seed = world.NewContext())
        {
            seed.Units.Add(unit);
            await seed.SaveChangesAsync();
        }

        var draft = new ContractDraft
        {
            TenantId = tenant.Id,
            LessorIds = [lessor.Id],
            CodebtorIds = [codebtor.Id],
            Shares = [new UnitShare(unit.Id, 100m)],
            StartDate = DeskWorld.FirstOfMonth(DeskWorld.Today),
            NominalEndDate = DeskWorld.FirstOfMonth(DeskWorld.Today).AddYears(2).AddDays(-1),
            MonthlyRent = 450_000m,
            HonorariosPercentage = 8m,
        };
        ContractRegistry Contracts() => new(world.NewContext(), Clock, DeskWorld.Terms);

        var warned = await Contracts().CreateAsync(draft, acceptWarnings: false);
        Assert.Equal(TenantName, Assert.Single(warned.Warnings, w => w.Kind == ContractWarningKind.TenantWithoutEmail).Person);
        var created = await Contracts().CreateAsync(draft, acceptWarnings: true);
        Assert.True(created.Succeeded, created.Refusal?.ToString());

        var roles = (await Registry(world).SearchAsync(null)).ToDictionary(p => p.Id, p => p.ActiveRoles.Single());
        Assert.Equal((PartyRole.Tenant, PartyRole.Lessor, PartyRole.Codebtor), (roles[tenant.Id], roles[lessor.Id], roles[codebtor.Id]));
    }

    /// <summary>Test 13: a wrong kind is corrected both ways on the same party; a number of the other kind is refused.</summary>
    [SkippableFact]
    public async Task CorrectingTheKind_KeepsThePartyOnItsContract_AndLeavesTheIssuedReciboAlone()
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        var account = await world.SeedAccountAsync();
        await world.MaterialiseAsync(account, DeskWorld.Today);
        var (contract, tenant, _) = await PartiesOfAsync(world, account);
        var paid = await DeskWorld.PayAsync(world.NewDesk(), account);
        Assert.True(paid.Succeeded, paid.Refusal?.ToString());
        async Task<string> ShownAsync() =>
            (await new ContractRegistry(world.NewContext(), Clock, DeskWorld.Terms).ListAsync(null, null)).Single(c => c.Id == contract).Tenants;

        Assert.Equal(PartyRefusal.CuilOfAPerson, (await Registry(world).CorrectAsync(tenant, Company(TenantName, "20111111112"), false)).Refusal);
        Assert.Equal("Perez, Maria", await ShownAsync());

        Assert.Equal(tenant, (await SavedAsync(Registry(world).CorrectAsync(tenant, Company(TenantName, TenantCuit), false))).Id);
        Assert.Equal(TenantName, await ShownAsync());

        Assert.Equal(tenant, (await SavedAsync(Registry(world).CorrectAsync(tenant, new PartyDraft("María", "Pérez", "30123456"), false))).Id);
        Assert.Equal("Pérez, María", await ShownAsync());

        Assert.Equal(2, await world.CountAsync("SELECT count(*) FROM parties"));
        Assert.Equal("Perez, Maria", (await new ReciboReader(world.NewContext()).GetByCollectionAsync(paid.CollectionId!.Value))!.Locatario.Recibo.Header.Tenant);
    }

    private static async Task<List<string>> RowsAsync(DeskWorld world)
    {
        await using var read = world.NewContext();
        return await read.Database
            .SqlQuery<string>($"SELECT concat_ws('|', id, first_name, last_name, coalesce(dni, '-'), coalesce(cuil, '-'), coalesce(email, '-'), coalesce(phone_number, '-'), coalesce(domicile, '-')) AS \"Value\" FROM parties ORDER BY id")
            .ToListAsync();
    }

    /// <summary>Test 14: persons written before the kinds existed become persons, with every value as it was.</summary>
    [SkippableFact]
    public async Task TheMigration_MakesEveryoneAPerson_AndChangesNoValue()
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        var migrator = world.Database.Context.GetService<IMigrator>();
        await migrator.MigrateAsync(BeforeKinds);
        await using (var connection = await ReciboTestSupport.OpenAsync(world.Database.Context))
        {
            await ReciboTestSupport.ExecAsync(connection, """
                INSERT INTO parties (id, first_name, last_name, dni, cuil, email, phone_number, domicile) VALUES
                (gen_random_uuid(), 'Juan', 'Pérez', '30123456', '20111111112', 'juan@example.com', '03493 421234', 'Alem 1'),
                (gen_random_uuid(), 'Norte', 'S.A.', NULL, '30111111118', NULL, NULL, NULL),
                (gen_random_uuid(), 'Hans', 'Müller', NULL, NULL, NULL, NULL, NULL)
                """);
        }

        var before = await RowsAsync(world);
        await migrator.MigrateAsync();

        Assert.Equal(3, before.Count);
        Assert.Equal(before, await RowsAsync(world));
        Assert.Equal(3, await world.CountAsync("SELECT count(*) FROM parties WHERE kind = 'Person' AND business_name IS NULL"));
        await migrator.MigrateAsync(BeforeKinds);
        Assert.Equal(before, await RowsAsync(world));
    }

    /// <summary>Design §3.1: rolling back over a company is refused before anything changes.</summary>
    [SkippableFact]
    public async Task RollingBack_OverACompany_IsRefused()
    {
        Skip.If(!_fixture.IsDockerAvailable, _fixture.SkipReason);
        await using var world = await DeskWorld.CreateAsync(_fixture);
        await SavedAsync(Registry(world).CreateAsync(Company("Norte S.A.", TenantCuit), false));

        var refused = await Assert.ThrowsAsync<PostgresException>(() => world.Database.Context.GetService<IMigrator>().MigrateAsync(BeforeKinds));

        Assert.Contains("cannot be rolled back", refused.MessageText);
        Assert.Equal(1, await world.CountAsync("SELECT count(*) FROM parties WHERE kind = 'Company'"));
    }
}
