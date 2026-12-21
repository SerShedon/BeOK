using BeOk.Energy.Api.Configuration;
using BeOk.Energy.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Extensions;

public static class WebApplicationExtensions
{
    public static async Task ConfigureBeOkAsync(this WebApplication app)
    {
        app.UseCors(CorsOptions.PolicyName);
        app.UseAuthentication();
        app.UseMiddleware<UserProvisioningMiddleware>();
        app.UseAuthorization();
        app.MapControllers();

        if (!app.Environment.IsEnvironment("Testing"))
        {
            await app.ApplyDatabaseMigrationsAsync();
        }
    }

    private static async Task ApplyDatabaseMigrationsAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BeOkDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
