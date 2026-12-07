using QuotesApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

await app.ApplyMigrationsAsync();

app.MapQuoteEndpoints();

app.Run();