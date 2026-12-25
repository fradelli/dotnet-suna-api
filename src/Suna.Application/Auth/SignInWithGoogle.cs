using Suna.Application.Results;
using Suna.Domain.Auth;

namespace Suna.Application.Auth;

/// <summary>
/// Turns a Google credential into a session. The first sign-in links Google to the account of the same email,
/// and creates the account when there is none.
/// </summary>
public sealed class SignInWithGoogle(
    IGoogleIdTokenVerifier verifier,
    IAuthTransaction transaction,
    IMagicLinkStore links,
    ISessionStore sessions,
    IExternalIdentityStore identities,
    SessionOpener opener,
    TimeProvider clock)
{
    public async Task<Result<SignedInSession>> ExecuteAsync(string credential, CancellationToken cancellationToken)
    {
        var verified = await verifier.VerifyAsync(credential, cancellationToken);

        if (!verified.IsSuccess)
        {
            return verified.Error;
        }

        // SU-BR-066
        if (!verified.Value.IsEmailVerified)
        {
            return AuthErrors.InvalidGoogleCredential;
        }

        return await transaction.RunAsync(() => SignInAsync(verified.Value, cancellationToken), cancellationToken);
    }

    private async Task<Result<SignedInSession>> SignInAsync(GoogleIdentity google, CancellationToken cancellationToken)
    {
        var email = EmailNormalizer.Normalize(google.Email);

        // The lock also makes two first sign-ins of the email run one after the other.
        if (!await IsInvitedAsync(email, cancellationToken))
        {
            return AuthErrors.InvalidGoogleCredential;
        }

        if (await identities.FindAccountAsync(IdentityProvider.Google, google.Subject, cancellationToken) is { } linked)
        {
            // The person can change the email in Google, and the invitation of the account can end meanwhile.
            return linked.Email == email || await IsInvitedAsync(linked.Email, cancellationToken)
                ? opener.Open(linked, SessionSource.Google, clock.GetUtcNow())
                : AuthErrors.InvalidGoogleCredential;
        }

        return await LinkAsync(google, email, cancellationToken);
    }

    private async Task<Result<SignedInSession>> LinkAsync(
        GoogleIdentity google,
        string email,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var account = await sessions.FindAccountAsync(email, cancellationToken);

        if (account is null)
        {
            account = new Account(Guid.CreateVersion7(), email, now, google.Name);
            sessions.Add(account);
        }
        else if (await identities.IsLinkedAsync(account.Id, IdentityProvider.Google, cancellationToken))
        {
            return AuthErrors.ExternalIdentityConflict;
        }

        var opened = opener.Open(account, SessionSource.Google, now);

        if (opened.IsSuccess)
        {
            identities.Add(new ExternalIdentity(
                Guid.CreateVersion7(),
                account.Id,
                IdentityProvider.Google,
                google.Subject,
                now));
        }

        return opened;
    }

    private async Task<bool> IsInvitedAsync(string email, CancellationToken cancellationToken) =>
        await links.LockInvitationAsync(email, cancellationToken) is { IsActive: true };
}
