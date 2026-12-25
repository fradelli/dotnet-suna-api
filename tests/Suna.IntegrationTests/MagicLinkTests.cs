using System.Net;
using System.Text.Json;

namespace Suna.IntegrationTests;

public sealed class MagicLinkTests(PostgresFixture postgres)
{
    private const string Email = "ana@example.com";

    [Fact]
    public async Task Invited_email_signs_in_and_the_refresh_token_is_only_in_the_cookie()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(" Ana@Example.com ");
        var link = await client.GetLinkAsync("ANA@example.com");
        using var response = await client.ConsumeAsync(link.Token);
        var signedIn = await AuthClient.ReadAsync(response);

        Assert.Equal(Email, link.Email);
        Assert.Equal(
            ["account", "session", "accessToken", "accessTokenExpiresAt"],
            signedIn.Body.EnumerateObject().Select(property => property.Name));
        Assert.Equal(Email, signedIn.Body.GetProperty("account").GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.Null, signedIn.Body.GetProperty("account").GetProperty("displayName").ValueKind);

        // The frontend refuses a date with an offset.
        Assert.EndsWith("Z", signedIn.Body.GetProperty("accessTokenExpiresAt").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain(signedIn.RefreshToken, signedIn.Body.GetRawText(), StringComparison.Ordinal);
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString(), StringComparison.Ordinal);

        foreach (var attribute in new[] { "path=/auth/refresh", "secure", "samesite=lax", "httponly", "expires=" })
        {
            Assert.Contains(attribute, signedIn.SetCookie, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Email_without_an_invitation_gets_the_same_answer_and_no_link()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);

        using var stranger = await client.RequestLinkAsync("stranger@example.com");
        using var invited = await client.RequestLinkAsync(Email);
        factory.Inbox.IsDown = true;
        using var undelivered = await client.RequestLinkAsync(Email);

        foreach (var response in new[] { stranger, invited, undelivered })
        {
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
            Assert.Equal(
                """{"status":"accepted"}""",
                await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        // The worker keeps the order, so a link for the stranger would arrive first.
        Assert.Equal(Email, (await factory.Inbox.ReadAsync()).Email);
    }

    [Fact]
    public async Task Failed_delivery_does_not_stop_the_next_one()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        factory.Inbox.IsDown = true;
        await client.GetLinkAsync(Email);
        factory.Inbox.IsDown = false;

        await client.SignInAsync(Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not an email")]
    public async Task Malformed_email_is_a_validation_problem(string email)
    {
        await using var factory = new ApiFactory();
        using var client = new AuthClient(factory);
        using var response = await client.RequestLinkAsync(email);

        await ErrorTests.AssertProblem(response, HttpStatusCode.BadRequest, "validation_error");
    }

    [Fact]
    public async Task Link_works_once_even_with_two_clicks_at_the_same_time()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var link = await client.GetLinkAsync(Email);

        var responses = await RowLock.MeetAsync(
            factory,
            "SELECT id FROM beta_invitations FOR UPDATE",
            () => client.ConsumeAsync(link.Token),
            () => client.ConsumeAsync(link.Token));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        await ErrorTests.AssertProblem(
            responses.Single(response => response.StatusCode != HttpStatusCode.OK),
            HttpStatusCode.Conflict,
            "magic_link_already_used");
    }

    [Theory]
    [InlineData(14, true)]
    [InlineData(15, false)]
    public async Task Link_works_for_15_minutes(int minutes, bool works)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var link = await client.GetLinkAsync(Email);
        factory.Clock.Advance(TimeSpan.FromMinutes(minutes));
        using var response = await client.ConsumeAsync(link.Token);

        if (works)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        else
        {
            await ErrorTests.AssertProblem(response, HttpStatusCode.Gone, "magic_link_expired");
        }
    }

    [Fact]
    public async Task New_link_cancels_the_previous_one()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var older = await client.GetLinkAsync(Email);
        var newer = await client.GetLinkAsync(Email);

        using var refused = await client.ConsumeAsync(older.Token);
        await ErrorTests.AssertProblem(refused, HttpStatusCode.Conflict, "magic_link_superseded");
        using var accepted = await client.ConsumeAsync(newer.Token);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }

    [Fact]
    public async Task Unknown_link_is_refused()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        using var response = await client.ConsumeAsync(new string('a', 43));

        await ErrorTests.AssertProblem(response, HttpStatusCode.Unauthorized, "invalid_magic_link_token");
    }

    [Fact]
    public async Task Second_sign_in_opens_the_same_account()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        await client.InviteAsync(Email);
        var first = await client.SignInAsync(Email);
        var second = await client.SignInAsync(Email);

        Assert.Equal(GetId(first, "account"), GetId(second, "account"));
        Assert.NotEqual(GetId(first, "session"), GetId(second, "session"));
    }

    [Fact]
    public async Task Link_requests_have_their_own_rate_limit()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);

        for (var count = 0; count < 5; count++)
        {
            using var allowed = await client.RequestLinkAsync(Email);
            Assert.Equal(HttpStatusCode.Accepted, allowed.StatusCode);
        }

        using var limited = await client.RequestLinkAsync(Email);
        await ErrorTests.AssertProblem(limited, HttpStatusCode.TooManyRequests, "rate_limited");
    }

    [Fact]
    public async Task Sign_ins_have_their_own_rate_limit()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var unknown = new string('a', 43);

        for (var count = 0; count < 10; count++)
        {
            using var allowed = await client.ConsumeAsync(unknown);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using var limited = await client.ConsumeAsync(unknown);
        await ErrorTests.AssertProblem(limited, HttpStatusCode.TooManyRequests, "rate_limited");
    }

    private static string? GetId(SignedIn signedIn, string property) =>
        signedIn.Body.GetProperty(property).GetProperty("id").GetString();
}
