using BeOk.Energy.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddBeOkApi(builder.Configuration, builder.Environment);
builder.AddBeOkObservability();

var app = builder.Build();
await app.ConfigureBeOkAsync();

app.Run();

public partial class Program { }
