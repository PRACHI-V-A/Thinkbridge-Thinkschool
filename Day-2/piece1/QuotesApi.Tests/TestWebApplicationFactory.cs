using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuotesApi.Collections;
using Microsoft.AspNetCore.Hosting;
namespace QuotesApi.Tests;

public class TestWebApplicationFactory
    : WebApplicationFactory<Program>
{
    public BlockingCollectionRepository BlockingRepository { get; } =
        new();

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ICollectionRepository>();

            services.AddSingleton<ICollectionRepository>(
                BlockingRepository);
        });
    }
}