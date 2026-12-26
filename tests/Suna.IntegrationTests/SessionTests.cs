using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Suna.IntegrationTests;

public sealed class SessionTests(PostgresFixture postgres)
{
    private const string Email = "ana@example.com";

    [Fact]
    public async Task Access_token_shows_the_account_and_the_session()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);
        using var response = await client.SendAsync(HttpMethod.Get, "/auth/me", signedIn.AccessToken);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["account", "session"], body.EnumerateObject().Select(property => property.Name));
        Assert.Equal(
            signedIn.Body.GetProperty("session").GetRawText(),
            body.GetProperty("session").GetRawText());
    }

    [Theory]
    [InlineData("GET", "/auth/me")]
    [InlineData("POST", "/auth/sign-out")]
    [InlineData("POST", "/auth/sign-out-all")]
    public async Task Protected_operation_needs_a_valid_access_token(string method, string path)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);

        // The changed character is in the signature, away from the last one, which carries unused bits.
        var forged = signedIn.AccessToken[..^5] + (signedIn.AccessToken[^5] == 'a' ? 'b' : 'a') + signedIn.AccessToken[^4..];

        foreach (var token in new[] { null, "malformed", forged })
        {
            using var response = await client.SendAsync(new HttpMethod(method), path, token);
            await ErrorTests.AssertProblem(response, HttpStatusCode.Unauthorized, "invalid_access_token");
        }

        factory.Clock.Advance(TimeSpan.FromMinutes(15));
        using var expired = await client.SendAsync(new HttpMethod(method), path, signedIn.AccessToken);
        await ErrorTests.AssertProblem(expired, HttpStatusCode.Unauthorized, "invalid_access_token");
    }

    [Fact]
    public async Task Refresh_replaces_the_token_and_keeps_the_session()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);
        using var response = await client.RefreshAsync(signedIn.RefreshToken);
        var refreshed = await AuthClient.ReadAsync(response);

        Assert.NotEqual(signedIn.RefreshToken, refreshed.RefreshToken);
        Assert.Equal(
            signedIn.Body.GetProperty("session").GetRawText(),
            refreshed.Body.GetProperty("session").GetRawText());
        Assert.Equal(HttpStatusCode.OK, await client.GetSessionStatusAsync(refreshed.AccessToken));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown")]
    public async Task Unknown_refresh_token_is_refused(string? token)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        using var response = await client.RefreshAsync(token);

        await ErrorTests.AssertProblem(response, HttpStatusCode.Unauthorized, "invalid_refresh_token");
    }

    [Fact]
    public async Task Renewals_at_the_same_time_receive_the_same_token()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);
        var responses = await RowLock.MeetAsync(
            factory,
            "SELECT id FROM sessions FOR UPDATE",
            () => client.RefreshAsync(signedIn.RefreshToken),
            () => client.RefreshAsync(signedIn.RefreshToken));
        var tokens = new HashSet<string>();

        foreach (var response in responses)
        {
            tokens.Add((await AuthClient.ReadAsync(response)).RefreshToken);
        }

        using var next = await client.RefreshAsync(Assert.Single(tokens));
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Renewal_that_waits_for_a_revocation_is_refused(bool sendsAccessToken)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);

        var responses = await RowLock.MeetAsync(
            factory,
            "UPDATE sessions SET revoked_at = now() RETURNING id",
            () => client.RefreshAsync(signedIn.RefreshToken, sendsAccessToken ? signedIn.AccessToken : null));

        await ErrorTests.AssertProblem(responses.Single(), HttpStatusCode.Unauthorized, "refresh_token_revoked");
    }

    [Fact]
    public async Task Renewals_have_their_own_rate_limit()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);

        for (var count = 0; count < 30; count++)
        {
            using var allowed = await client.RefreshAsync("unknown");
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using var limited = await client.RefreshAsync("unknown");
        await ErrorTests.AssertProblem(limited, HttpStatusCode.TooManyRequests, "rate_limited");
    }

    [Fact]
    public async Task Cookie_works_between_two_sites_only_when_configured()
    {
        await using var factory = await postgres.CreateApiAsync(("Auth:CrossSiteCookie", "true"));
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);

        Assert.Contains("samesite=none", signedIn.SetCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", signedIn.SetCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Replaced_token_gives_the_token_in_use_for_30_seconds()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);
        var second = await RefreshAsync(client, signedIn.RefreshToken);
        var third = await RefreshAsync(client, second.RefreshToken);
        factory.Clock.Advance(TimeSpan.FromSeconds(25));

        Assert.Equal(third.RefreshToken, (await RefreshAsync(client, signedIn.RefreshToken)).RefreshToken);
    }

    [Fact]
    public async Task Token_reused_after_30_seconds_ends_the_session()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);
        var refreshed = await RefreshAsync(client, signedIn.RefreshToken);
        factory.Clock.Advance(TimeSpan.FromSeconds(30));

        using var reused = await client.RefreshAsync(signedIn.RefreshToken);
        await ErrorTests.AssertProblem(reused, HttpStatusCode.Unauthorized, "refresh_token_reused");
        using var current = await client.RefreshAsync(refreshed.RefreshToken);
        await ErrorTests.AssertProblem(current, HttpStatusCode.Unauthorized, "refresh_token_revoked");
        using var me = await client.SendAsync(HttpMethod.Get, "/auth/me", refreshed.AccessToken);
        await ErrorTests.AssertProblem(me, HttpStatusCode.Unauthorized, "auth_session_inactive");
    }

    [Fact]
    public async Task Session_ends_after_14_idle_days()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);
        factory.Clock.Advance(TimeSpan.FromDays(13));
        var refreshed = await RefreshAsync(client, signedIn.RefreshToken);
        factory.Clock.Advance(TimeSpan.FromDays(14));
        using var response = await client.RefreshAsync(refreshed.RefreshToken);

        await ErrorTests.AssertProblem(response, HttpStatusCode.Unauthorized, "refresh_token_expired");
    }

    [Fact]
    public async Task Session_in_use_ends_after_30_days()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = (await SignInAsync(client)).RefreshToken;

        for (var day = 0; day < 29; day += 1)
        {
            factory.Clock.Advance(TimeSpan.FromDays(1));
            token = (await RefreshAsync(client, token)).RefreshToken;
        }

        factory.Clock.Advance(TimeSpan.FromDays(1));
        using var response = await client.RefreshAsync(token);

        await ErrorTests.AssertProblem(response, HttpStatusCode.Unauthorized, "refresh_token_expired");
    }

    [Fact]
    public async Task Sign_out_ends_only_the_session_in_use_and_clears_the_cookie()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var phone = await SignInAsync(client);
        var laptop = await client.SignInAsync(Email);
        using var response = await client.SendAsync(HttpMethod.Post, "/auth/sign-out", phone.AccessToken);

        AssertSignedOut(response);
        Assert.Equal(HttpStatusCode.Unauthorized, await client.GetSessionStatusAsync(phone.AccessToken));
        Assert.Equal(HttpStatusCode.OK, await client.GetSessionStatusAsync(laptop.AccessToken));
        using var refresh = await client.RefreshAsync(phone.RefreshToken);
        await ErrorTests.AssertProblem(refresh, HttpStatusCode.Unauthorized, "refresh_token_revoked");
    }

    [Fact]
    public async Task Sign_out_all_ends_every_session_of_the_account_only()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync("other@example.com");
        var other = await client.SignInAsync("other@example.com");
        var phone = await SignInAsync(client);
        var laptop = await client.SignInAsync(Email);
        using var response = await client.SendAsync(HttpMethod.Post, "/auth/sign-out-all", laptop.AccessToken);

        AssertSignedOut(response);
        Assert.Equal(HttpStatusCode.Unauthorized, await client.GetSessionStatusAsync(phone.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, await client.GetSessionStatusAsync(laptop.AccessToken));
        Assert.Equal(HttpStatusCode.OK, await client.GetSessionStatusAsync(other.AccessToken));
    }

    [Fact]
    public async Task Blocked_account_is_refused_everywhere()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var signedIn = await SignInAsync(client);
        var link = await client.GetLinkAsync(Email);
        await SetStatusAsync(factory, "blocked");

        using var me = await client.SendAsync(HttpMethod.Get, "/auth/me", signedIn.AccessToken);
        using var refresh = await client.RefreshAsync(signedIn.RefreshToken);
        using var consume = await client.ConsumeAsync(link.Token);

        foreach (var response in new[] { me, refresh, consume })
        {
            await ErrorTests.AssertProblem(response, HttpStatusCode.Forbidden, "account_auth_forbidden");
        }
    }

    // SU-BR-010
    [Theory]
    [InlineData("blocked", "/auth/sign-out", HttpStatusCode.OK)]
    [InlineData("disabled", "/auth/sign-out", HttpStatusCode.OK)]
    [InlineData("blocked", "/auth/sign-out-all", HttpStatusCode.Unauthorized)]
    public async Task Account_that_cannot_sign_in_can_still_sign_out(string status, string path, HttpStatusCode otherSession)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var phone = await SignInAsync(client);
        var laptop = await client.SignInAsync(Email);
        await SetStatusAsync(factory, status);

        using var response = await client.SendAsync(HttpMethod.Post, path, phone.AccessToken);
        AssertSignedOut(response);

        await SetStatusAsync(factory, "active");
        Assert.Equal(HttpStatusCode.Unauthorized, await client.GetSessionStatusAsync(phone.AccessToken));
        Assert.Equal(otherSession, await client.GetSessionStatusAsync(laptop.AccessToken));
    }

    [Fact]
    public async Task Database_and_logs_hold_no_token_and_the_logs_hold_no_email()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var link = await client.GetLinkAsync(Email);
        using var consumed = await client.ConsumeAsync(link.Token);
        var signedIn = await AuthClient.ReadAsync(consumed);
        using var used = await client.ConsumeAsync(link.Token);
        var refreshed = await RefreshAsync(client, signedIn.RefreshToken);
        factory.Clock.Advance(TimeSpan.FromMinutes(1));
        using var reused = await client.RefreshAsync(signedIn.RefreshToken);
        using var me = await client.SendAsync(HttpMethod.Get, "/auth/me", refreshed.AccessToken);
        factory.Inbox.IsDown = true;
        await client.GetLinkAsync(Email);
        await WaitForLogAsync(factory, "Magic link was not sent");

        string[] secrets =
        [
            link.Token, signedIn.AccessToken, signedIn.RefreshToken, refreshed.AccessToken, refreshed.RefreshToken,
        ];

        Assert.Contains(factory.Logs, line => line.Contains("/auth/refresh", StringComparison.Ordinal));
        Assert.DoesNotContain(
            factory.Logs,
            line => secrets.Append(Email).Any(value => line.Contains(value, StringComparison.OrdinalIgnoreCase)));

        await using var read = factory.Services.GetRequiredService<NpgsqlDataSource>().CreateCommand(
            """
            SELECT concat(
                (SELECT json_agg(t) FROM magic_links t),
                (SELECT json_agg(t) FROM sessions t),
                (SELECT json_agg(t) FROM refresh_tokens t))
            """);
        var rows = (string)(await read.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
        Assert.Contains("token_hash", rows, StringComparison.Ordinal);
        Assert.DoesNotContain(secrets, value => rows.Contains(value, StringComparison.Ordinal));
    }

    private static async Task SetStatusAsync(ApiFactory factory, string status)
    {
        await using var update = factory.Services.GetRequiredService<NpgsqlDataSource>()
            .CreateCommand("UPDATE accounts SET status = $1");
        update.Parameters.AddWithValue(status);
        await update.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task WaitForLogAsync(ApiFactory factory, string text)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (factory.Logs.Any(line => line.Contains(text, StringComparison.Ordinal)))
            {
                return;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        Assert.Fail($"No log has \"{text}\".");
    }

    private static async Task<SignedIn> SignInAsync(AuthClient client)
    {
        await client.InviteAsync(Email);

        return await client.SignInAsync(Email);
    }

    private static async Task<SignedIn> RefreshAsync(AuthClient client, string token)
    {
        using var response = await client.RefreshAsync(token);

        return await AuthClient.ReadAsync(response);
    }

    private static void AssertSignedOut(HttpResponseMessage response)
    {
        var cookie = response.Headers.GetValues("Set-Cookie").Single();

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.StartsWith("suna_refresh_token=; expires=Thu, 01 Jan 1970", cookie, StringComparison.Ordinal);
        Assert.Contains("path=/auth/refresh", cookie, StringComparison.Ordinal);
    }
}
