using Microsoft.AspNetCore.Mvc;
using Suna.Api.Contracts;
using Suna.Application.Sports;
using Suna.Domain.Sports;

namespace Suna.Api.Controllers;

[ApiController]
[Route("sports")]
[Tags("Sports")]
public sealed class SportsController(ISportsCatalog catalog) : ControllerBase
{
    private static readonly PlayerLevel[] _levels = Enum.GetValues<PlayerLevel>();

    [HttpGet(Name = "listSports")]
    [EndpointSummary("List the sports and the player levels")]
    [ProducesResponseType<ListSportsResponse>(StatusCodes.Status200OK, "application/json")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var sports = await catalog.ListAsync(cancellationToken);

        return Ok(new ListSportsResponse(
            [.. sports.Select(sport => new SportResponse(sport.Code, sport.Name, _levels))],
            [.. _levels.Select(level => new PlayerLevelResponse(level, level.ToString()))]));
    }
}
