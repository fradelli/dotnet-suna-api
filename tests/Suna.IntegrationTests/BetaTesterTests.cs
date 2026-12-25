using System.Net;
using Suna.Api.Commands;

namespace Suna.IntegrationTests;

public sealed class BetaTesterTests(PostgresFixture postgres)
{
    private const string Email = "ana@example.com";

    [Fact]
    public async Task Revoked_invitation_ends_the_sessions_and_the_links_until_a_new_invitation()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        Assert.Equal(0, (await RunAsync(factory, "invite", Email)).ExitCode);
        var signedIn = await client.SignInAsync(Email);
        var link = await client.GetLinkAsync(Email);

        Assert.Equal(0, (await RunAsync(factory, "revoke", Email)).ExitCode);

        Assert.Equal(HttpStatusCode.Unauthorized, await client.GetSessionStatusAsync(signedIn.AccessToken));
        using var refresh = await client.RefreshAsync(signedIn.RefreshToken);
        await ErrorTests.AssertProblem(refresh, HttpStatusCode.Unauthorized, "refresh_token_revoked");
        using var refused = await client.ConsumeAsync(link.Token);
        await ErrorTests.AssertProblem(refused, HttpStatusCode.Unauthorized, "invalid_magic_link_token");

        Assert.Equal(0, (await RunAsync(factory, "invite", Email)).ExitCode);

        using var old = await client.ConsumeAsync(link.Token);
        Assert.Equal(HttpStatusCode.Conflict, old.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await client.GetSessionStatusAsync(signedIn.AccessToken));
        await client.SignInAsync(Email);
    }

    [Fact]
    public async Task Data_is_found_and_deleted_only_after_the_confirmation()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync("other@example.com");
        await client.InviteAsync(Email);

        foreach (var email in new[] { "other@example.com", Email })
        {
            var signedIn = await client.SignInAsync(email);
            using var profile = await client.SendAsync(
                HttpMethod.Post,
                "/players/me",
                signedIn.AccessToken,
                new { displayName = "Ana", mainSportCode = "futevolei", mainSportLevel = "beginner" });
            Assert.Equal(HttpStatusCode.Created, profile.StatusCode);
            using var google = await client.SignInWithGoogleAsync(factory.Google.Issue(email, subject: email));
            Assert.Equal(HttpStatusCode.OK, google.StatusCode);
        }

        const string found =
            "Invitations: 1\nMagic links: 1\nAccounts: 1\nExternal identities: 1\nSessions: 2\nPlayer profiles: 1\n";

        Assert.EndsWith(found, (await RunAsync(factory, "locate", Email)).Output, StringComparison.Ordinal);
        Assert.Equal(1, (await RunAsync(factory, "delete-data", $"{Email}\nno")).ExitCode);
        Assert.EndsWith(found, (await RunAsync(factory, "locate", Email)).Output, StringComparison.Ordinal);

        var deleted = await RunAsync(factory, "delete-data", $"{Email}\nDELETE");

        Assert.Equal(0, deleted.ExitCode);
        Assert.DoesNotContain(Email, deleted.Output, StringComparison.Ordinal);
        Assert.EndsWith(
            found.Replace('1', '0').Replace('2', '0'),
            (await RunAsync(factory, "locate", Email)).Output,
            StringComparison.Ordinal);
        Assert.EndsWith(found, (await RunAsync(factory, "locate", "other@example.com")).Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("unknown", "")]
    [InlineData("invite", "not an email")]
    [InlineData("revoke", "stranger@example.com")]
    public async Task Wrong_use_fails(string? action, string input)
    {
        await using var factory = await postgres.CreateApiAsync();

        Assert.Equal(1, (await RunAsync(factory, action, input)).ExitCode);
    }

    private static async Task<(int ExitCode, string Output)> RunAsync(ApiFactory factory, string? action, string input)
    {
        using var reader = new StringReader(input);
        await using var writer = new StringWriter { NewLine = "\n" };
        var exitCode = await BetaTesterCommand.RunAsync(factory.Services, action, reader, writer);

        return (exitCode, writer.ToString());
    }
}
