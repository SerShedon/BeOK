using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Extensions;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

var browserTests = Environment.GetEnvironmentVariable("BEOK_BROWSER_TESTS") == "1";
var port = browserTests && ushort.TryParse(Environment.GetEnvironmentVariable("BEOK_TEST_PORT"), out var custom)
    ? custom : browserTests ? 15200 : 5199;
var origin = $"http://127.0.0.1:{port}";
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    EnvironmentName = "Testing",
    WebRootPath = browserTests ? $"obj/browser-tests-{port}" : "dist",
});
if (!File.Exists(Path.Combine(builder.Environment.WebRootPath, "index.html")))
{
    throw new InvalidOperationException("Run npm run demo from src/energy/frontend.");
}

await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
await postgres.StartAsync();

// Do not inherit connection strings or Kestrel endpoints from the developer's environment.
builder.Configuration.Sources.Clear();
builder.Configuration.AddInMemoryCollection();
builder.Configuration["ConnectionStrings:BeOk"] = postgres.GetConnectionString();
builder.Configuration["Cors:AllowedOrigins:0"] = origin;
builder.WebHost.UseUrls(origin);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddBeOkApi(builder.Configuration, builder.Environment);
builder.Services.AddControllers().AddApplicationPart(typeof(BeOkDbContext).Assembly);

await using var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BeOkDbContext>();
    await db.Database.MigrateAsync();
    await DemoData.SeedAsync(db, DateTimeOffset.UtcNow);
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api") &&
        !DemoData.Profiles.Contains(context.Request.Headers["X-Test-User"].ToString()))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }
    await next();
});
await app.ConfigureBeOkAsync();
await app.StartAsync();
Console.WriteLine($"BeOK demo: {origin} — Ctrl+C to stop and discard all demo data");
await app.WaitForShutdownAsync();
