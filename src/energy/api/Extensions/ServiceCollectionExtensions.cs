using BeOk.Energy.Api.Configuration;
using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBeOkApi(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddControllers();
        services.AddBeOkDatabase(configuration);
        services.AddBeOkCors(configuration);
        services.AddBeOkAuthentication(configuration, environment);
        services.AddScoped<IUserProvisioningService, UserProvisioningService>();
        services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
        services.AddScoped<IEnergyEventService, EnergyEventService>();
        services.AddScoped<IEnergyInsightsService, EnergyInsightsService>();
        services.AddScoped<DailyStateService>();
        services.AddScoped<IRecoveryPlanService, RecoveryPlanService>();
        services.AddHealthChecks().AddDbContextCheck<BeOkDbContext>();

        return services;
    }

    private static IServiceCollection AddBeOkDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringNames.BeOk);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{ConnectionStringNames.BeOk}' is required.");
        }

        services.AddDbContext<BeOkDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }

    private static IServiceCollection AddBeOkCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var corsOptions = configuration
            .GetSection(CorsOptions.SectionName)
            .Get<CorsOptions>();

        if (corsOptions?.AllowedOrigins is not { Length: > 0 })
        {
            throw new InvalidOperationException(
                $"At least one origin must be configured in '{CorsOptions.SectionName}:AllowedOrigins'.");
        }

        services.AddOptions<CorsOptions>()
            .BindConfiguration(CorsOptions.SectionName)
            .Validate(options => options.AllowedOrigins.Length > 0,
                $"At least one origin must be configured in '{CorsOptions.SectionName}:AllowedOrigins'.")
            .ValidateOnStart();

        services.AddCors(options => options.AddPolicy(CorsOptions.PolicyName, policy =>
            policy
                .WithOrigins(corsOptions.AllowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()));

        return services;
    }
}
