using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Suna.IntegrationTests;

public sealed class GoogleSignInTests(PostgresFixture postgres)
{
    private const string Email = "ana@example.com";

    [Fact]
    public async Task First_sign_in_creates_the_account_and_the_next_one_opens_it()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);

        var first = await SignInAsync(client, factory.Google.Issue("Ana@Example.com"));
        var second = await SignInAsync(client, factory.Google.Issue(Email, changes: ("name", "Other Name")));

        Assert.Equal(
            ["account", "session", "accessToken", "accessTokenExpiresAt"],
            first.Body.EnumerateObject().Select(property => property.Name));
        Assert.Equal(Email, first.Body.GetProperty("account").GetProperty("email").GetString());
        Assert.Equal("Ana Souza", first.Body.GetProperty("account").GetProperty("displayName").GetString());
        Assert.Equal(first.Body.GetProperty("account").GetRawText(), second.Body.GetProperty("account").GetRawText());
        Assert.Equal(HttpStatusCode.OK, await client.GetSessionStatusAsync(first.AccessToken));
        using var refreshed = await client.RefreshAsync(first.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.Equal("google", await ReadAsync(factory, "SELECT DISTINCT source FROM sessions"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Google_and_magic_link_open_the_same_account(bool googleFirst)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);

        var first = googleFirst ? await SignInAsync(client, factory.Google.Issue(Email)) : await client.SignInAsync(Email);
        var second = googleFirst ? await client.SignInAsync(Email) : await SignInAsync(client, factory.Google.Issue(Email));

        Assert.Equal(GetAccountId(first), GetAccountId(second));
    }

    [Theory]
    [InlineData("email_verified", false)]
    [InlineData("email_verified", "false")]
    [InlineData("email_verified", null)]
    [InlineData("aud", "other.apps.googleusercontent.com")]
    [InlineData("aud", null)]
    [InlineData("iss", "https://accounts.example.com")]
    [InlineData("exp", 1)]
    [InlineData("exp", null)]
    [InlineData("sub", " ")]
    [InlineData("email", "not an email")]
    [InlineData("email", null)]
    public async Task Wrong_claim_is_refused_and_creates_no_account(string claim, object? value)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);

        await AssertRefusedAsync(client, factory.Google.Issue(Email, changes: (claim, value)));

        Assert.Equal(0L, await ReadAsync(factory, "SELECT count(*) FROM accounts"));
    }

    [Fact]
    public async Task Token_works_until_it_expires()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var token = factory.Google.Issue(Email);

        factory.Clock.Advance(TimeSpan.FromMinutes(59));
        await SignInAsync(client, token);
        factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await AssertRefusedAsync(client, token);
    }

    [Fact]
    public async Task Token_that_google_did_not_sign_is_refused()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var valid = factory.Google.Issue(Email).Split('.');
        var other = factory.Google.Issue("other@example.com").Split('.');
        using var stranger = new TestGoogle(factory.Clock);

        await AssertRefusedAsync(client, "not a token at all");
        await AssertRefusedAsync(client, "aaaa.bbbb.cccc");
        await AssertRefusedAsync(client, $"{valid[0]}.{valid[1]}.{other[2]}");
        await AssertRefusedAsync(client, factory.Google.IssueWithPublicKeyAsSecret(Email));
        await AssertRefusedAsync(client, stranger.Issue(Email));
    }

    [Fact]
    public async Task Email_without_an_active_invitation_is_refused_and_creates_no_account()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);

        await AssertRefusedAsync(client, factory.Google.Issue(Email));
        Assert.Equal(0L, await ReadAsync(factory, "SELECT count(*) FROM accounts"));

        await client.InviteAsync(Email);
        await SignInAsync(client, factory.Google.Issue(Email));
        await RevokeAsync(client, Email);

        await AssertRefusedAsync(client, factory.Google.Issue(Email));
    }

    [Fact]
    public async Task Changed_google_email_opens_the_same_account_while_both_emails_are_invited()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var first = await SignInAsync(client, factory.Google.Issue(Email));
        var changed = factory.Google.Issue("new@example.com");

        await AssertRefusedAsync(client, changed);
        await client.InviteAsync("new@example.com");
        Assert.Equal(GetAccountId(first), GetAccountId(await SignInAsync(client, changed)));
        await RevokeAsync(client, Email);
        await AssertRefusedAsync(client, changed);
    }

    [Fact]
    public async Task Second_google_identity_is_refused_and_the_first_one_still_works()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        await SignInAsync(client, factory.Google.Issue(Email, "google-1"));

        using var refused = await client.SignInWithGoogleAsync(factory.Google.Issue(Email, "google-2"));

        await ErrorTests.AssertProblem(refused, HttpStatusCode.Conflict, "external_identity_conflict");
        await SignInAsync(client, factory.Google.Issue(Email, "google-1"));
        Assert.Equal("google-1", await ReadAsync(factory, "SELECT string_agg(subject, ',') FROM external_identities"));
    }

    [Theory]
    [InlineData("google-1", HttpStatusCode.OK)]
    [InlineData("google-2", HttpStatusCode.Conflict)]
    public async Task First_sign_ins_at_the_same_time_link_one_identity(string otherSubject, HttpStatusCode otherStatus)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var first = factory.Google.Issue(Email, "google-1");
        var other = factory.Google.Issue(Email, otherSubject);

        var responses = await RowLock.MeetAsync(
            factory,
            "SELECT id FROM beta_invitations FOR UPDATE",
            () => client.SignInWithGoogleAsync(first),
            () => client.SignInWithGoogleAsync(other));

        Assert.Equal([HttpStatusCode.OK, otherStatus], responses.Select(response => response.StatusCode).Order());
        Assert.Equal(1L, await ReadAsync(factory, "SELECT count(*) FROM accounts"));
        Assert.Equal(1L, await ReadAsync(factory, "SELECT count(*) FROM external_identities"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Blocked_account_is_refused_and_not_linked(bool linked)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        _ = linked ? await SignInAsync(client, factory.Google.Issue(Email)) : await client.SignInAsync(Email);
        await ReadAsync(factory, "UPDATE accounts SET status = 'blocked' RETURNING 1");

        using var refused = await client.SignInWithGoogleAsync(factory.Google.Issue(Email));

        await ErrorTests.AssertProblem(refused, HttpStatusCode.Forbidden, "account_auth_forbidden");
        Assert.Equal(linked ? 1L : 0L, await ReadAsync(factory, "SELECT count(*) FROM external_identities"));
    }

    [Fact]
    public async Task Keys_are_kept_and_read_again_when_google_changes_them()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        await SignInAsync(client, factory.Google.Issue(Email));
        await SignInAsync(client, factory.Google.Issue(Email));
        Assert.Equal(1, factory.Google.Downloads);

        factory.Google.ReplaceKey();
        await AssertRefusedAsync(client, factory.Google.Issue(Email));
        Assert.Equal(1, factory.Google.Downloads);
        factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await SignInAsync(client, factory.Google.Issue(Email));
        Assert.Equal(2, factory.Google.Downloads);

        factory.Clock.Advance(TimeSpan.FromHours(1));
        await SignInAsync(client, factory.Google.Issue(Email));
        Assert.Equal(3, factory.Google.Downloads);
    }

    [Fact]
    public async Task Google_outage_is_not_a_wrong_credential()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        factory.Google.IsDown = true;

        await AssertUnavailableAsync(client, factory.Google.Issue(Email));
        Assert.Contains(factory.Logs, line => line.Contains("keys of Google", StringComparison.Ordinal));

        // The next download waits for 5 seconds, whatever the tokens are.
        factory.Google.IsDown = false;
        await AssertUnavailableAsync(client, factory.Google.Issue(Email));
        Assert.Equal(1, factory.Google.Downloads);
        factory.Clock.Advance(TimeSpan.FromSeconds(5));
        await SignInAsync(client, factory.Google.Issue(Email));
        Assert.Equal(2, factory.Google.Downloads);
    }

    [Fact]
    public async Task Sign_ins_that_wait_for_google_share_one_failure()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        factory.Google.IsStuck = true;

        await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => AssertUnavailableAsync(client, factory.Google.Issue(Email))));

        Assert.Equal(1, factory.Google.Downloads);
    }

    [Fact]
    public async Task Known_key_works_for_6_hours_of_an_outage()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        await SignInAsync(client, factory.Google.Issue(Email));
        factory.Google.IsDown = true;

        factory.Clock.Advance(TimeSpan.FromHours(5));
        await SignInAsync(client, factory.Google.Issue(Email));
        Assert.Equal(2, factory.Google.Downloads);
        factory.Clock.Advance(TimeSpan.FromHours(1));
        await AssertUnavailableAsync(client, factory.Google.Issue(Email));
    }

    [Fact]
    public async Task Logs_hold_no_credential_and_no_email()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var valid = factory.Google.Issue(Email);
        var wrong = factory.Google.Issue(Email, changes: ("aud", "other"));
        await SignInAsync(client, valid);
        await AssertRefusedAsync(client, wrong);

        Assert.Contains(factory.Logs, line => line.Contains("/auth/google/sign-in", StringComparison.Ordinal));
        Assert.DoesNotContain(
            factory.Logs,
            line => new[] { valid, wrong, Email, "Ana Souza", "google-1" }
                .Any(value => line.Contains(value, StringComparison.OrdinalIgnoreCase)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    public async Task Malformed_credential_is_a_validation_problem(string credential)
    {
        await using var factory = new ApiFactory();
        using var client = new AuthClient(factory);
        using var response = await client.SignInWithGoogleAsync(credential);

        await ErrorTests.AssertProblem(response, HttpStatusCode.BadRequest, "validation_error");
    }

    [Fact]
    public async Task Google_sign_ins_have_their_own_rate_limit()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);

        for (var count = 0; count < 20; count++)
        {
            await AssertRefusedAsync(client, "not a token at all");
        }

        using var limited = await client.SignInWithGoogleAsync("not a token at all");
        await ErrorTests.AssertProblem(limited, HttpStatusCode.TooManyRequests, "rate_limited");
    }

    private static async Task<SignedIn> SignInAsync(AuthClient client, string credential)
    {
        using var response = await client.SignInWithGoogleAsync(credential);

        return await AuthClient.ReadAsync(response);
    }

    private static async Task AssertRefusedAsync(AuthClient client, string credential)
    {
        using var response = await client.SignInWithGoogleAsync(credential);

        await ErrorTests.AssertProblem(response, HttpStatusCode.Unauthorized, "invalid_google_credential");
    }

    private static async Task AssertUnavailableAsync(AuthClient client, string credential)
    {
        using var response = await client.SignInWithGoogleAsync(credential);

        await ErrorTests.AssertProblem(response, HttpStatusCode.ServiceUnavailable, "service_unavailable");
    }

    private static Task RevokeAsync(AuthClient client, string email) =>
        client.ManageTestersAsync(testers => testers.RevokeAsync(email, TestContext.Current.CancellationToken));

    private static string? GetAccountId(SignedIn signedIn) =>
        signedIn.Body.GetProperty("account").GetProperty("id").GetString();

    private static async Task<object?> ReadAsync(ApiFactory factory, string sql)
    {
        await using var command = factory.Services.GetRequiredService<NpgsqlDataSource>().CreateCommand(sql);

        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }
}
