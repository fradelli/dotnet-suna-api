using System.Net.Http.Json;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Suna.Infrastructure.Auth;
using Suna.Infrastructure.Email;

namespace Suna.IntegrationTests;

public sealed class EmailTests
{
    [Fact]
    public async Task Link_arrives_by_smtp()
    {
        const int smtpPort = 1025;
        const int httpPort = 8025;
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var server = new ContainerBuilder("axllent/mailpit:v1.35.1")
            .WithPortBinding(smtpPort, assignRandomHostPort: true)
            .WithPortBinding(httpPort, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(httpPort)))
            .Build();
        await server.StartAsync(cancellationToken);

        var sender = new SmtpMagicLinkSender(
            new LocalEnvironment(),
            Options.Create(new AuthOptions { WebAppUrl = "https://app.example.com" }),
            Options.Create(new EmailOptions
            {
                Host = server.Hostname,
                Port = server.GetMappedPublicPort(smtpPort),
                FromAddress = "no-reply@example.com",
            }));
        await sender.SendAsync("ana@example.com", "token-1_2", cancellationToken);

        using var http = new HttpClient
        {
            BaseAddress = new Uri($"http://{server.Hostname}:{server.GetMappedPublicPort(httpPort)}"),
        };
        var message = await http.GetFromJsonAsync<JsonElement>("/api/v1/message/latest", cancellationToken);
        const string link = "https://app.example.com/sign-in/magic-link?token=token-1_2";

        Assert.Equal("ana@example.com", message.GetProperty("To")[0].GetProperty("Address").GetString());
        Assert.Equal("Seu link para entrar na Suna", message.GetProperty("Subject").GetString());
        Assert.Contains(link, message.GetProperty("Text").GetString(), StringComparison.Ordinal);
        Assert.Contains($"href=\"{link}\"", message.GetProperty("HTML").GetString(), StringComparison.Ordinal);
        Assert.Contains("única vez", message.GetProperty("Text").GetString(), StringComparison.Ordinal);
    }

    private sealed class LocalEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Suna";

        public string ContentRootPath { get; set; } = string.Empty;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
