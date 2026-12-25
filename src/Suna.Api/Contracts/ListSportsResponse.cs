using System.ComponentModel.DataAnnotations;
using Suna.Domain.Sports;

namespace Suna.Api.Contracts;

internal sealed record ListSportsResponse(
    [property: Required] IReadOnlyList<SportResponse> Sports,
    [property: Required] IReadOnlyList<PlayerLevelResponse> Levels);

internal sealed record SportResponse(
    [property: Required] SportCode Code,
    [property: Required] string Name,
    [property: Required] IReadOnlyList<PlayerLevel> AvailableLevels);

internal sealed record PlayerLevelResponse([property: Required] PlayerLevel Code, [property: Required] string Name);
