using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Suna.Api.Auth;
using Suna.Api.Contracts;
using Suna.Api.Errors;
using Suna.Api.Http;
using Suna.Application.Auth;
using Suna.Application.Results;

namespace Suna.Api.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("auth")]
[Tags("Auth")]
public sealed partial class AuthController(RefreshTokenCookie cookie, ILogger<AuthController> logger) : ControllerBase
{
    [Consumes("application/json")]
    [HttpPost("magic-link/request", Name = "requestMagicLink")]
    [EnableRateLimiting(RateLimits.RequestMagicLink)]
    [EndpointSummary("Request a magic link")]
    [EndpointDescription("The answer is the same for every email, also when no link is sent.")]
    [ProducesResponseType<RequestMagicLinkResponse>(StatusCodes.Status202Accepted, "application/json")]
    [ProducesError(typeof(AuthErrors), nameof(AuthErrors.TooManyPendingRequests))]
    public IActionResult RequestMagicLink(RequestMagicLinkRequest body, [FromServices] IMagicLinkRequests requests) =>
        requests.TryAdd(body.Email)
            ? Accepted(RequestMagicLinkResponse.Accepted)
            : this.ToProblem(AuthErrors.TooManyPendingRequests);

    [Consumes("application/json")]
    [HttpPost("magic-link/consume", Name = "consumeMagicLink")]
    [EnableRateLimiting(RateLimits.ConsumeMagicLink)]
    [EndpointSummary("Sign in with a magic link")]
    [ProducesResponseType<SignedInResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesError(
        typeof(AuthErrors),
        nameof(AuthErrors.InvalidMagicLink),
        nameof(AuthErrors.MagicLinkAlreadyUsed),
        nameof(AuthErrors.MagicLinkSuperseded),
        nameof(AuthErrors.MagicLinkExpired),
        nameof(AuthErrors.AccountForbidden))]
    public async Task<IActionResult> ConsumeMagicLink(
        ConsumeMagicLinkRequest body,
        [FromServices] ConsumeMagicLink consume,
        CancellationToken cancellationToken) =>
        SignedIn(await consume.ExecuteAsync(body.Token.Trim(), cancellationToken));

    [Consumes("application/json")]
    [HttpPost("google/sign-in", Name = "signInWithGoogle")]
    [EnableRateLimiting(RateLimits.GoogleSignIn)]
    [EndpointSummary("Sign in with Google")]
    [ProducesResponseType<SignedInResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesError(
        typeof(AuthErrors),
        nameof(AuthErrors.InvalidGoogleCredential),
        nameof(AuthErrors.ExternalIdentityConflict),
        nameof(AuthErrors.GoogleUnavailable),
        nameof(AuthErrors.AccountForbidden))]
    public async Task<IActionResult> SignInWithGoogle(
        SignInWithGoogleRequest body,
        [FromServices] SignInWithGoogle signIn,
        CancellationToken cancellationToken) =>
        SignedIn(await signIn.ExecuteAsync(body.Credential.Trim(), cancellationToken));

    [HttpPost("refresh", Name = "refreshSession")]
    [EnableRateLimiting(RateLimits.RefreshSession)]
    [EndpointSummary("Renew the session with the refresh cookie")]
    [ProducesResponseType<SignedInResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesError(
        typeof(AuthErrors),
        nameof(AuthErrors.InvalidRefreshToken),
        nameof(AuthErrors.RefreshTokenExpired),
        nameof(AuthErrors.RefreshTokenRevoked),
        nameof(AuthErrors.RefreshTokenReused),
        nameof(AuthErrors.AccountForbidden))]
    public async Task<IActionResult> Refresh(
        [FromServices] RefreshSession refresh,
        CancellationToken cancellationToken)
    {
        var result = await refresh.ExecuteAsync(RefreshTokenCookie.Read(Request) ?? string.Empty, cancellationToken);

        if (result.Error == AuthErrors.RefreshTokenReused)
        {
            LogReuse();
        }

        return SignedIn(result);
    }

    [Authorize]
    [HttpGet("me", Name = "getCurrentSession")]
    [EndpointSummary("Get the account and the session in use")]
    [ProducesResponseType<CurrentSessionResponse>(StatusCodes.Status200OK, "application/json")]
    public IActionResult GetCurrentSession() => Ok(CurrentSessionResponse.From(HttpContext.GetCurrentSession()));

    [AllowForbiddenAccount]
    [Authorize]
    [HttpPost("sign-out", Name = "signOut")]
    [EndpointSummary("End the session in use")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SignOutCurrent([FromServices] SignOut signOut, CancellationToken cancellationToken)
    {
        await signOut.ExecuteAsync(HttpContext.GetCurrentSession().SessionId, cancellationToken);
        cookie.Clear(Response);

        return NoContent();
    }

    [AllowForbiddenAccount]
    [Authorize]
    [HttpPost("sign-out-all", Name = "signOutAll")]
    [EndpointSummary("End every session of the account")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SignOutAll([FromServices] SignOut signOut, CancellationToken cancellationToken)
    {
        await signOut.ExecuteForAllAsync(HttpContext.GetCurrentSession().Account.Id, cancellationToken);
        cookie.Clear(Response);

        return NoContent();
    }

    private IActionResult SignedIn(Result<SignedInSession> result)
    {
        if (!result.IsSuccess)
        {
            return this.ToProblem(result.Error);
        }

        cookie.Write(Response, result.Value.RefreshToken, result.Value.RefreshTokenExpiresAt);

        return Ok(SignedInResponse.From(result.Value));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A replaced refresh token was used again, so its session ended")]
    private partial void LogReuse();
}
