using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Suna.Api.Auth;
using Suna.Api.Contracts;
using Suna.Api.Errors;
using Suna.Application.Players;

namespace Suna.Api.Controllers;

/// <summary>The account always comes from the session, so no request can name another one.</summary>
[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("players/me")]
[Tags("Players")]
public sealed class PlayersController : ControllerBase
{
    private Guid AccountId => HttpContext.GetCurrentSession().Account.Id;

    [HttpGet(Name = "getCurrentPlayerProfile")]
    [EndpointSummary("Get the player profile of the account and what it still needs")]
    [ProducesResponseType<CurrentPlayerProfileResponse>(StatusCodes.Status200OK, "application/json")]
    public async Task<IActionResult> Get(
        [FromServices] IPlayerProfileStore profiles,
        CancellationToken cancellationToken) =>
        Ok(CurrentPlayerProfileResponse.From(await profiles.FindAsync(AccountId, cancellationToken)));

    [Consumes("application/json")]
    [HttpPost(Name = "createCurrentPlayerProfile")]
    [EndpointSummary("Create the player profile of the account")]
    [ProducesResponseType<CurrentPlayerProfileResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesError(typeof(PlayerErrors), nameof(PlayerErrors.ProfileAlreadyExists))]
    public async Task<IActionResult> Create(
        CreatePlayerProfileRequest body,
        [FromServices] CreatePlayerProfile create,
        CancellationToken cancellationToken)
    {
        var result = await create.ExecuteAsync(
            AccountId,
            body.DisplayName,
            body.MainSportCode!.Value,
            body.MainSportLevel!.Value,
            cancellationToken);

        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, CurrentPlayerProfileResponse.From(result.Value))
            : this.ToProblem(result.Error);
    }

    [Consumes("application/json")]
    [HttpPatch(Name = "updateCurrentPlayerProfile")]
    [EndpointSummary("Change the player profile of the account")]
    [ProducesResponseType<CurrentPlayerProfileResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesError(typeof(PlayerErrors), nameof(PlayerErrors.ProfileNotFound))]
    public async Task<IActionResult> Update(
        UpdatePlayerProfileRequest body,
        [FromServices] UpdatePlayerProfile update,
        CancellationToken cancellationToken)
    {
        var result = await update.ExecuteAsync(
            AccountId,
            body.DisplayName,
            body.MainSportCode,
            body.MainSportLevel,
            cancellationToken);

        return result.IsSuccess
            ? Ok(CurrentPlayerProfileResponse.From(result.Value))
            : this.ToProblem(result.Error);
    }
}
