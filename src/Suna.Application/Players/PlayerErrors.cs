using Suna.Application.Errors;

namespace Suna.Application.Players;

public static class PlayerErrors
{
    public static ApplicationError ProfileAlreadyExists { get; } =
        new(ErrorKind.Conflict, ErrorCodes.Conflict, "The account already has a player profile.");

    public static ApplicationError ProfileNotFound { get; } =
        new(ErrorKind.NotFound, ErrorCodes.ResourceNotFound, "The account has no player profile.");
}
