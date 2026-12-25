using System.ComponentModel.DataAnnotations;
using Suna.Application.Auth;

namespace Suna.Api.Commands;

/// <summary>
/// Manages the invited emails from a terminal. It asks for the email instead of taking an argument, and never
/// prints it, so the email stays out of the shell history and of the logs.
/// </summary>
internal static class BetaTesterCommand
{
    public const string Command = "beta-testers";

    private const string Usage = "Use: beta-testers invite | revoke | locate | delete-data";
    private const string Confirmation = "DELETE";

    public static async Task<int> RunAsync(IServiceProvider services, string? action, TextReader input, TextWriter output)
    {
        if (action is not ("invite" or "revoke" or "locate" or "delete-data"))
        {
            await output.WriteLineAsync(Usage);

            return 1;
        }

        await output.WriteLineAsync("Tester email:");
        var email = await input.ReadLineAsync();

        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email.Trim()))
        {
            await output.WriteLineAsync("The email is not valid.");

            return 1;
        }

        await using var scope = services.CreateAsyncScope();
        var testers = scope.ServiceProvider.GetRequiredService<BetaTesters>();

        return action switch
        {
            "invite" => await InviteAsync(testers, email, output),
            "revoke" => await RevokeAsync(testers, email, output),
            "locate" => await LocateAsync(testers, email, output),
            _ => await DeleteDataAsync(testers, email, input, output),
        };
    }

    private static async Task<int> InviteAsync(BetaTesters testers, string email, TextWriter output)
    {
        await testers.InviteAsync(email, CancellationToken.None);
        await output.WriteLineAsync("The invitation is active.");

        return 0;
    }

    private static async Task<int> RevokeAsync(BetaTesters testers, string email, TextWriter output)
    {
        var revoked = await testers.RevokeAsync(email, CancellationToken.None);
        await output.WriteLineAsync(revoked
            ? "The invitation, the unused links, and the sessions ended."
            : "This email has no invitation.");

        return revoked ? 0 : 1;
    }

    private static async Task<int> LocateAsync(BetaTesters testers, string email, TextWriter output)
    {
        var data = await testers.LocateAsync(email, CancellationToken.None);
        await output.WriteLineAsync($"Invitations: {data.Invitations}");
        await output.WriteLineAsync($"Magic links: {data.MagicLinks}");
        await output.WriteLineAsync($"Accounts: {data.Accounts}");
        await output.WriteLineAsync($"External identities: {data.ExternalIdentities}");
        await output.WriteLineAsync($"Sessions: {data.Sessions}");
        await output.WriteLineAsync($"Player profiles: {data.PlayerProfiles}");

        return 0;
    }

    private static async Task<int> DeleteDataAsync(
        BetaTesters testers,
        string email,
        TextReader input,
        TextWriter output)
    {
        await output.WriteLineAsync($"This cannot be undone. Type {Confirmation} to delete the data:");

        if (await input.ReadLineAsync() != Confirmation)
        {
            await output.WriteLineAsync("Nothing was deleted.");

            return 1;
        }

        await testers.DeleteDataAsync(email, CancellationToken.None);
        await output.WriteLineAsync("The data was deleted.");

        return 0;
    }
}
