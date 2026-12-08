
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuotesApi.Data;
using QuotesApi.Models;
namespace QuotesApi;
using QuotesApi.Common;

using QuotesApi.Collections;

public static class QuoteExtensions
{
    // Configure SQLite and Dependency Injection
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("QuotesDb");

        services.AddDbContext<QuotesDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<ICollectionRepository, CollectionRepository>();
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }

    public static async Task ApplyMigrationsAsync(
    this WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();

    var dbContext = scope.ServiceProvider
        .GetRequiredService<QuotesDbContext>();

    await dbContext.Database.MigrateAsync();
}

    // Register all Quote API endpoints
    public static IEndpointRouteBuilder MapQuoteEndpoints(
        this IEndpointRouteBuilder app)
    {
        // GET: Retrieve quotes with pagination
        app.MapGet("/api/quotes", async (
            int? page,
            int? size,
            IQuoteRepository repository,
            CancellationToken cancellationToken) =>
        {
            int currentPage = page ?? 1;
            int pageSize = size ?? 10;

            var errors = new Dictionary<string, string[]>();

            if (currentPage < 1)
                errors["page"] = ["Page must be at least 1."];

            if (pageSize < 1 || pageSize > 100)
                errors["size"] = ["Size must be between 1 and 100."];

            if (errors.Count > 0)
                return (IResult)Results.ValidationProblem(errors);

            var quotes = await repository.GetPageAsync(
                currentPage, pageSize, cancellationToken);

            return (IResult)Results.Ok(quotes);
        });

        // POST: Create a quote
        app.MapPost("/api/quotes", async (
            CreateQuoteRequest request,
            IQuoteRepository repository,
            CancellationToken cancellationToken) =>
        {
            var errors = new Dictionary<string, string[]>();

            if (string.IsNullOrWhiteSpace(request.Author))
                errors["author"] = ["Author is required."];

            if (string.IsNullOrWhiteSpace(request.Text))
                errors["text"] = ["Quote text is required."];

            if (errors.Count > 0)
                return (IResult)Results.ValidationProblem(errors);

            var quote = new Quote
            {
                Author = request.Author!.Trim(),
                Text = request.Text!.Trim()
            };

            var createdQuote = await repository.AddAsync(
                quote, cancellationToken);

            return (IResult)Results.Created(
                $"/api/quotes/{createdQuote.Id}", createdQuote);
        });

        // GET: Retrieve a quote by ID
        app.MapGet("/api/quotes/{id:int}", async (
            int id,
            IQuoteRepository repository,
            CancellationToken cancellationToken) =>
        {
            var quote = await repository.GetByIdAsync(
                id, cancellationToken);

            if (quote is null)
                return (IResult)Results.NotFound();

            return (IResult)Results.Ok(quote);
        });

        // DELETE: Delete a quote by ID
        app.MapDelete("/api/quotes/{id:int}", async (
            int id,
            IQuoteRepository repository,
            CancellationToken cancellationToken) =>
        {
            var deleted = await repository.DeleteAsync(
                id, cancellationToken);

            if (!deleted)
                return (IResult)Results.NotFound();

            return (IResult)Results.NoContent();
        });

        return app;
    }
}
