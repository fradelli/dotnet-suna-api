using Suna.Domain.Auth;

namespace Suna.Application.Auth;

/// <summary>A session with the tokens that the browser needs. The refresh token goes only in the cookie.</summary>
public sealed record SignedInSession(
    Account Account,
    Guid SessionId,
    AccessToken AccessToken,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

/// <summary>The account and the session of the current request.</summary>
public sealed record CurrentSession(Account Account, Guid SessionId);
