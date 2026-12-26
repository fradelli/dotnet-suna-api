using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Suna.Api.Errors;
using Suna.Application.Auth;
using Suna.Application.Errors;

namespace Suna.Api.Auth;

/// <summary>Reads the bearer token and checks its session. A failure answers with Problem Details.</summary>
internal sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    AuthenticateSession authenticate,
    IProblemDetailsService problemDetails)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Bearer";

    private const string Prefix = SchemeName + " ";

    private ApplicationError _error = AuthErrors.InvalidAccessToken;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authorization = Request.Headers.Authorization.ToString();

        if (!authorization.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var result = await authenticate.ExecuteAsync(
            authorization[Prefix.Length..].Trim(),
            allowForbiddenAccount: Context.GetEndpoint()?.Metadata.GetMetadata<AllowForbiddenAccountAttribute>() is not null,
            Context.RequestAborted);

        if (!result.IsSuccess)
        {
            _error = result.Error;

            return AuthenticateResult.Fail(result.Error.Code);
        }

        Context.Features.Set(result.Value);

        return AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(SchemeName)), SchemeName));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        // A second call returns the result that the first one kept, and fills the error.
        await HandleAuthenticateOnceSafeAsync();

        Response.StatusCode = _error.Kind.GetStatus();
        Response.Headers[HeaderNames.WWWAuthenticate] = SchemeName;

        var problem = new ProblemDetailsContext { HttpContext = Context };
        problem.ProblemDetails.Status = Response.StatusCode;
        problem.ProblemDetails.Detail = _error.Message;
        problem.ProblemDetails.Extensions[ProblemMetadata.CodeKey] = _error.Code;
        await problemDetails.WriteAsync(problem);
    }
}
