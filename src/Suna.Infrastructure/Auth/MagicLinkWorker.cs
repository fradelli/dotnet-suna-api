using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Suna.Application.Auth;

namespace Suna.Infrastructure.Auth;

/// <summary>
/// Runs the magic link requests one by one, in order, so the newest link is the one that works.
/// The requests live in memory: a restart loses the ones that wait, and the person asks again.
/// </summary>
internal sealed partial class MagicLinkWorker(IServiceScopeFactory scopes, ILogger<MagicLinkWorker> logger)
    : BackgroundService, IMagicLinkRequests
{
    private const int Capacity = 1000;

    private readonly Channel<string> _emails = Channel.CreateBounded<string>(Capacity);

    public bool TryAdd(string email) => _emails.Writer.TryWrite(email);

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        // The requests that already wait are sent before the process ends.
        _emails.Writer.TryComplete();

        if (ExecuteTask is { } execution)
        {
            await execution.WaitAsync(cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        await base.StopAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _emails.Reader.ReadAllAsync(stoppingToken))
        {
            await SendAsync(email, stoppingToken);
        }
    }

    private async Task SendAsync(string email, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<SendMagicLink>().ExecuteAsync(email, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The message can hold the email, so only the type is logged.
            LogFailure(exception.GetType().FullName);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Magic link was not sent: {ExceptionType}")]
    private partial void LogFailure(string? exceptionType);
}
