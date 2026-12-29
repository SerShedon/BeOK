using BeOk.Energy.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace BeOk.Energy.Api.Tests;

public sealed class PostgresApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .Build();

    private ApiFactory? _factory;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var options = new DbContextOptionsBuilder<BeOkDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using (var db = new BeOkDbContext(options))
        {
            await db.Database.MigrateAsync();
        }

        _factory = new ApiFactory(_postgres.GetConnectionString());
        Client = _factory.CreateClient();
    }

    public HttpClient WithClock(TimeProvider clock) =>
        _factory!.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton(clock))).CreateClient();

    public BeOkDbContext OpenDatabase() => new(new DbContextOptionsBuilder<BeOkDbContext>()
        .UseNpgsql(_postgres.GetConnectionString()).Options);

    public async Task<int> CountActivePlansAsync()
    {
        var options = new DbContextOptionsBuilder<BeOkDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;
        await using var db = new BeOkDbContext(options);
        return await db.RecoveryPlans.CountAsync(plan => plan.IsActive);
    }

    public async Task ResetAsync()
    {
        var options = new DbContextOptionsBuilder<BeOkDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using var db = new BeOkDbContext(options);
        await db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE recovery_checkins, recovery_plans, energy_events, users CASCADE");
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }

    private sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:BeOk", connectionString);
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:BeOk"] = connectionString,
                });
            });
        }
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresApiCollection : ICollectionFixture<PostgresApiFixture>
{
    public const string Name = "PostgreSQL API tests";
}
