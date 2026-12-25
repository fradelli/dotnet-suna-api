using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Suna.IntegrationTests;

/// <summary>Runs the API in memory. Port 1 refuses connections, so the database is down by default.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=suna;Username=suna;Password=top-secret";

    public Dictionary<string, string> Settings { get; } = new()
    {
        ["Cors:AllowedOrigins:0"] = "https://app.example.com",
        ["Cors:VercelPreview:ProjectSlug"] = "suna-web",
        ["Cors:VercelPreview:TeamSlug"] = "team",
        ["Database:ConnectionString"] = UnreachableDatabase,
    };

    public ConcurrentQueue<string> Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Staging");

        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(FailureController).Assembly);
            services.AddSingleton<ILoggerProvider>(new LogCollector(Logs));
        });
    }
}
