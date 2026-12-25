namespace Suna.Application.Auth;

public interface IMagicLinkSender
{
    Task SendAsync(string email, string token, CancellationToken cancellationToken);
}
