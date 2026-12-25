using System.Threading.Channels;
using Suna.Application.Auth;

namespace Suna.IntegrationTests;

public sealed record SentLink(string Email, string Token);

/// <summary>Receives the magic links instead of an SMTP server.</summary>
public sealed class TestInbox : IMagicLinkSender
{
    private readonly Channel<SentLink> _links = Channel.CreateUnbounded<SentLink>();

    public bool IsDown { get; set; }

    public async Task SendAsync(string email, string token, CancellationToken cancellationToken)
    {
        await _links.Writer.WriteAsync(new SentLink(email, token), cancellationToken);

        if (IsDown)
        {
            throw new InvalidOperationException($"Could not deliver to {email}.");
        }
    }

    /// <summary>Waits for the next link, because a background worker sends it.</summary>
    public async Task<SentLink> ReadAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));

        return await _links.Reader.ReadAsync(timeout.Token);
    }
}
