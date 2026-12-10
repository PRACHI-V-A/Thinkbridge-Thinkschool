using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuotesApi.Collections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;
using QuotesApi.Common;
using Microsoft.AspNetCore.TestHost;
namespace QuotesApi.Tests;

public class TestWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly bool _useTestAuthentication;
    private readonly bool _useBlockingCollectionRepository;
    private readonly IClock _clock;
    private readonly string _connectionString;
    private readonly SqliteConnection _keepAliveConnection;

    public TestWebApplicationFactory(
        bool useTestAuthentication = false,
        bool useBlockingCollectionRepository = false,
        IClock? clockOverride = null)
    {
        _useTestAuthentication = useTestAuthentication;
        _useBlockingCollectionRepository = useBlockingCollectionRepository;
        _clock = clockOverride ?? new FakeClock
        {
            UtcNow = DateTimeOffset.UtcNow
        };
        _connectionString =
            $"Data Source=quotes-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False";
        _keepAliveConnection = new SqliteConnection(_connectionString);
        _keepAliveConnection.Open();
    }

    public BlockingCollectionRepository BlockingRepository { get; } =
        new();

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Jwt:RefreshTokenDays", "7");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<QuotesDbContext>>();
            services.RemoveAll<QuotesDbContext>();
            services.AddDbContext<QuotesDbContext>(options =>
                options.UseSqlite(_connectionString));

            if (_useBlockingCollectionRepository)
            {
                services.RemoveAll<ICollectionRepository>();
                services.AddSingleton<ICollectionRepository>(
                    BlockingRepository);
            }

            services.RemoveAll<IClock>();
            services.AddSingleton(_clock);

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
        _keepAliveConnection.Dispose();
    }
}