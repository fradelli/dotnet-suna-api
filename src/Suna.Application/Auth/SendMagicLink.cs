using Suna.Domain.Auth;

namespace Suna.Application.Auth;

/// <summary>Creates a link for an invited email, cancels the previous one, and sends it.</summary>
public sealed class SendMagicLink(
    IAuthTransaction transaction,
    IMagicLinkStore links,
    IMagicLinkSender sender,
    TimeProvider clock)
{
    public async Task ExecuteAsync(string email, CancellationToken cancellationToken)
    {
        var address = EmailNormalizer.Normalize(email);
        var token = OpaqueToken.Create();

        var created = await transaction.RunAsync(
            async () =>
            {
                if (await links.LockInvitationAsync(address, cancellationToken) is not { IsActive: true })
                {
                    return false;
                }

                var now = clock.GetUtcNow();
                await links.CancelAsync(address, now, cancellationToken);
                links.Add(new MagicLink(Guid.CreateVersion7(), address, OpaqueToken.Hash(token), now));

                return true;
            },
            cancellationToken);

        if (created)
        {
            await sender.SendAsync(address, token, cancellationToken);
        }
    }
}
