using BeOk.Energy.Api.Configuration;
using BeOk.Energy.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace BeOk.Energy.Api;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<BeOkDbContext>
{
    public BeOkDbContext CreateDbContext(string[] args)
    {
        var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environments.Development;
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environmentName}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString(ConnectionStringNames.BeOk)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringNames.BeOk}' is required.");

        var options = new DbContextOptionsBuilder<BeOkDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new BeOkDbContext(options);
    }
}
