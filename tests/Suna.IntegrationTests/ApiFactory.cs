using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Suna.Application.Auth;
using Suna.Infrastructure.Auth;

namespace Suna.IntegrationTests;

/// <summary>Runs the API in memory. Port 1 refuses connections, so the database is down by default.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=suna;Username=suna;Password=top-secret";

    public Dictionary<string, string> Settings { get; } = new()
    {
        ["Auth:GoogleClientId"] = TestGoogle.ClientId,
        ["Auth:Secret"] = "top-secret-of-the-tests-with-32-characters",
        ["Auth:WebAppUrl"] = "https://app.example.com",
        ["Cors:AllowedOrigins:0"] = "https://app.example.com",
        ["Cors:VercelPreview:ProjectSlug"] = "suna-web",
        ["Cors:VercelPreview:TeamSlug"] = "team",
        ["Database:ConnectionString"] = UnreachableDatabase,
        ["Email:FromAddress"] = "no-reply@example.com",
        ["Email:Host"] = "127.0.0.1",
    };

    public TestClock Clock { get; } = new();

    public TestGoogle Google => field ??= new TestGoogle(Clock);

    public TestInbox Inbox { get; } = new();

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
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton(provider => new GoogleSigningKeys(
                Google,
                Clock,
                provider.GetRequiredService<ILogger<GoogleSigningKeys>>()));
            services.AddSingleton<IMagicLinkSender>(Inbox);
            services.AddSingleton<ILoggerProvider>(new LogCollector(Logs));
        });
    }
}
