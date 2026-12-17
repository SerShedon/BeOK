using BeOk.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddBeOkApi(builder.Configuration);

var app = builder.Build();
await app.ConfigureBeOkAsync();

app.Run();

public partial class Program { }
