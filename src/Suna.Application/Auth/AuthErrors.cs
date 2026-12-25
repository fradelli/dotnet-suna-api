using Suna.Application.Errors;

namespace Suna.Application.Auth;

/// <summary>The codes keep the names of the NestJS API, because the frontend branches on them.</summary>
public static class AuthErrors
{
    private const string InvalidCredentials = "Invalid authentication credentials.";

    public static ApplicationError InvalidMagicLink { get; } =
        new(ErrorKind.Unauthorized, "invalid_magic_link_token", "The magic link is invalid or expired.");

    public static ApplicationError MagicLinkAlreadyUsed { get; } =
        new(ErrorKind.Conflict, "magic_link_already_used", "The magic link has already been used.");

    public static ApplicationError MagicLinkSuperseded { get; } =
        new(ErrorKind.Conflict, "magic_link_superseded", "A newer request replaced the magic link.");

    public static ApplicationError MagicLinkExpired { get; } =
        new(ErrorKind.Gone, "magic_link_expired", "The magic link has expired.");

    public static ApplicationError InvalidGoogleCredential { get; } =
        new(ErrorKind.Unauthorized, "invalid_google_credential", InvalidCredentials);

    public static ApplicationError ExternalIdentityConflict { get; } =
        new(ErrorKind.Conflict, "external_identity_conflict", "The account already has another Google identity.");

    public static ApplicationError GoogleUnavailable { get; } =
        new(ErrorKind.Unavailable, ErrorCodes.ServiceUnavailable, "Google sign-in is not available now.");

    public static ApplicationError InvalidAccessToken { get; } =
        new(ErrorKind.Unauthorized, "invalid_access_token", InvalidCredentials);

    public static ApplicationError SessionInactive { get; } =
        new(ErrorKind.Unauthorized, "auth_session_inactive", InvalidCredentials);

    public static ApplicationError InvalidRefreshToken { get; } =
        new(ErrorKind.Unauthorized, "invalid_refresh_token", InvalidCredentials);

    public static ApplicationError RefreshTokenExpired { get; } =
        new(ErrorKind.Unauthorized, "refresh_token_expired", InvalidCredentials);

    public static ApplicationError RefreshTokenRevoked { get; } =
        new(ErrorKind.Unauthorized, "refresh_token_revoked", InvalidCredentials);

    public static ApplicationError RefreshTokenReused { get; } =
        new(ErrorKind.Unauthorized, "refresh_token_reused", InvalidCredentials);

    public static ApplicationError AccountForbidden { get; } =
        new(ErrorKind.Forbidden, "account_auth_forbidden", "The account cannot sign in.");

    public static ApplicationError TooManyPendingRequests { get; } =
        new(ErrorKind.Unavailable, ErrorCodes.ServiceUnavailable, "The API cannot accept the request now.");
}
