using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuotesApi.Collections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;
namespace QuotesApi.Tests;

public class TestWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly bool _useTestAuthentication;

    public TestWebApplicationFactory(bool useTestAuthentication = true)
    {
        _useTestAuthentication = useTestAuthentication;
    }

    public BlockingCollectionRepository BlockingRepository { get; } =
        new();

    // Each factory gets its own SQLite file so tests never share data.
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        $"quotes-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Jwt:RefreshTokenDays", "7");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ICollectionRepository>();

            services.AddSingleton<ICollectionRepository>(
                BlockingRepository);

            services.RemoveAll<DbContextOptions<QuotesDbContext>>();
            services.RemoveAll<QuotesDbContext>();
            services.AddDbContext<QuotesDbContext>(options =>
                options.UseSqlite($"Data Source={_databasePath}"));

            if (!_useTestAuthentication)
                return;

            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                    TestAuthHandler.SchemeName, _ => { });

            // Authorization policies are untouched; only the identity source changes.
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultScheme = TestAuthHandler.SchemeName;
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                options.DefaultForbidScheme = TestAuthHandler.SchemeName;
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        // Pooled connections keep the file open, so release them before deleting.
        SqliteConnection.ClearAllPools();

        try
        {
            File.Delete(_databasePath);
        }
        catch (IOException)
        {
            // Temp file cleanup is best-effort.
        }
    }
}