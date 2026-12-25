using System.ComponentModel.DataAnnotations;
using Suna.Application.Auth;
using Suna.Domain.Auth;

namespace Suna.Api.Contracts;

public sealed record RequestMagicLinkRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public required string Email { get; init; }
}

/// <param name="Status">Always <c>accepted</c>, whatever the email is.</param>
internal sealed record RequestMagicLinkResponse([property: Required] string Status)
{
    public static RequestMagicLinkResponse Accepted { get; } = new("accepted");
}

public sealed record ConsumeMagicLinkRequest
{
    [Required]
    [StringLength(256, MinimumLength = 32)]
    public required string Token { get; init; }
}

public sealed record SignInWithGoogleRequest
{
    /// <summary>The ID token that Google gives to the web app.</summary>
    [Required]
    [StringLength(4096, MinimumLength = 10)]
    public required string Credential { get; init; }
}

internal sealed record AccountResponse(
    [property: Required] Guid Id,
    [property: Required] string Email,
    [property: Required] string? DisplayName)
{
    public static AccountResponse From(Account account) => new(account.Id, account.Email, account.DisplayName);
}

internal sealed record SessionResponse([property: Required] Guid Id);

internal sealed record CurrentSessionResponse(
    [property: Required] AccountResponse Account,
    [property: Required] SessionResponse Session)
{
    public static CurrentSessionResponse From(CurrentSession current) =>
        new(AccountResponse.From(current.Account), new SessionResponse(current.SessionId));
}

internal sealed record SignedInResponse(
    [property: Required] AccountResponse Account,
    [property: Required] SessionResponse Session,
    [property: Required] string AccessToken,
    [property: Required] DateTime AccessTokenExpiresAt)
{
    public static SignedInResponse From(SignedInSession signedIn) => new(
        AccountResponse.From(signedIn.Account),
        new SessionResponse(signedIn.SessionId),
        signedIn.AccessToken.Value,
        signedIn.AccessToken.ExpiresAt.UtcDateTime);
}
