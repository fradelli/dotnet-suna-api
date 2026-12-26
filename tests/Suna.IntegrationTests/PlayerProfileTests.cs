using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Suna.IntegrationTests;

public sealed class PlayerProfileTests(PostgresFixture postgres)
{
    private const string Email = "ana@example.com";
    private const string Path = "/players/me";

    private const string Missing =
        """{"state":"missing","isComplete":false,"missingFields":["displayName","mainSportCode","mainSportLevel"]}""";

    private static readonly object _ana =
        new { displayName = " Ana ", mainSportCode = "futevolei", mainSportLevel = "advanced" };

    [Fact]
    public async Task Account_without_a_profile_is_told_what_is_missing()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);

        using var response = await client.SendAsync(HttpMethod.Get, Path, token);

        Assert.Equal($$"""{"profile":null,"completion":{{Missing}}}""", (await ReadAsync(response)).GetRawText());
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Created_profile_is_complete_and_can_be_read()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);

        using var created = await client.SendAsync(HttpMethod.Post, Path, token, _ana);
        var body = await ReadAsync(created, HttpStatusCode.Created);
        var profile = body.GetProperty("profile");

        const string complete = """{"state":"complete","isComplete":true,"missingFields":[]}""";
        Assert.Equal("Ana", profile.GetProperty("displayName").GetString());
        Assert.Equal(
            """{"sportCode":"futevolei","level":"advanced"}""",
            profile.GetProperty("mainSport").GetRawText());
        Assert.Equal(complete, profile.GetProperty("completion").GetRawText());
        Assert.Equal(complete, body.GetProperty("completion").GetRawText());

        Assert.EndsWith("Z", profile.GetProperty("createdAt").GetString(), StringComparison.Ordinal);
        Assert.Equal(body.GetRawText(), (await GetAsync(client, token)).GetRawText());
    }

    [Fact]
    public async Task Second_creation_is_refused_and_the_first_profile_stays()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);
        using var first = await client.SendAsync(HttpMethod.Post, Path, token, _ana);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var second = await client.SendAsync(
            HttpMethod.Post,
            Path,
            token,
            new { displayName = "Bia", mainSportCode = "beach_tennis", mainSportLevel = "beginner" });

        await ErrorTests.AssertProblem(second, HttpStatusCode.Conflict, "conflict");
        Assert.Equal("Ana", await GetNameAsync(client, token));
        Assert.DoesNotContain(factory.Logs, line => line.Contains("Bia", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Two_creations_at_the_same_time_leave_one_profile()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);
        Task<HttpResponseMessage> Create() => client.SendAsync(HttpMethod.Post, Path, token, _ana);

        // An insert needs the account row for its foreign key, so both wait here with no profile saved.
        var responses = await RowLock.MeetAsync(factory, "SELECT id FROM accounts FOR UPDATE", Create, Create);

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).Order());
        Assert.Equal(1L, await RunSqlAsync(factory, "SELECT count(*) FROM player_profiles"));
    }

    [Fact]
    public async Task Change_keeps_the_fields_that_it_does_not_have()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);
        using var created = await client.SendAsync(HttpMethod.Post, Path, token, _ana);
        var before = (await ReadAsync(created, HttpStatusCode.Created)).GetProperty("profile");
        factory.Clock.Advance(TimeSpan.FromMinutes(1));

        using var response = await client.SendAsync(HttpMethod.Patch, Path, token, new { displayName = " Ana Lima " });
        await ReadAsync(response);

        var after = (await GetAsync(client, token)).GetProperty("profile");
        Assert.Equal("Ana Lima", after.GetProperty("displayName").GetString());
        Assert.Equal(before.GetProperty("mainSport").GetRawText(), after.GetProperty("mainSport").GetRawText());
        Assert.True(after.GetProperty("updatedAt").GetDateTime() > after.GetProperty("createdAt").GetDateTime());
    }

    [Fact]
    public async Task New_main_sport_replaces_the_old_one_and_asks_for_its_level()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);
        using var created = await client.SendAsync(HttpMethod.Post, Path, token, _ana);

        using var sport = await client.SendAsync(HttpMethod.Patch, Path, token, new { mainSportCode = "beach_tennis" });
        await ReadAsync(sport);
        var incomplete = await GetAsync(client, token);

        Assert.Equal(
            """{"sportCode":"beach_tennis","level":null}""",
            incomplete.GetProperty("profile").GetProperty("mainSport").GetRawText());
        Assert.Equal(
            """{"state":"incomplete","isComplete":false,"missingFields":["mainSportLevel"]}""",
            incomplete.GetProperty("completion").GetRawText());

        using var level = await client.SendAsync(HttpMethod.Patch, Path, token, new { mainSportLevel = "beginner" });

        Assert.True((await ReadAsync(level)).GetProperty("completion").GetProperty("isComplete").GetBoolean());
    }

    [Fact]
    public async Task Change_decides_with_the_profile_that_another_request_just_saved()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);
        using var created = await client.SendAsync(HttpMethod.Post, Path, token, _ana);

        // Meanwhile, the sport becomes the one that the request sends, so its level stays.
        var responses = await RowLock.MeetAsync(
            factory,
            """
            UPDATE player_profiles SET main_sport_code = 'beach_tennis', main_sport_level = 'beginner' RETURNING id
            """,
            () => client.SendAsync(HttpMethod.Patch, Path, token, new { mainSportCode = "beach_tennis" }));

        await ReadAsync(responses.Single());
        Assert.Equal(
            """{"sportCode":"beach_tennis","level":"beginner"}""",
            (await GetAsync(client, token)).GetProperty("profile").GetProperty("mainSport").GetRawText());
    }

    [Fact]
    public async Task Change_without_a_profile_is_refused()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);

        using var response = await client.SendAsync(HttpMethod.Patch, Path, token, new { displayName = "Ana" });

        await ErrorTests.AssertProblem(response, HttpStatusCode.NotFound, "resource_not_found");
        Assert.Equal(0L, await RunSqlAsync(factory, "SELECT count(*) FROM player_profiles"));
    }

    [Fact]
    public async Task Each_account_reads_and_changes_only_its_own_profile()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var ana = await SignInAsync(client, Email);
        var bia = await SignInAsync(client, "bia@example.com");
        using var first = await client.SendAsync(HttpMethod.Post, Path, ana, _ana);

        Assert.Equal(JsonValueKind.Null, (await GetAsync(client, bia)).GetProperty("profile").ValueKind);
        using var refused = await client.SendAsync(HttpMethod.Patch, Path, bia, new { displayName = "Bia" });
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);

        using var second = await client.SendAsync(
            HttpMethod.Post,
            Path,
            bia,
            new { displayName = "Bia", mainSportCode = "beach_volleyball", mainSportLevel = "beginner" });
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        using var changed = await client.SendAsync(HttpMethod.Patch, Path, bia, new { displayName = "Bia Reis" });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);

        Assert.Equal("Ana", await GetNameAsync(client, ana));
        Assert.Equal("Bia Reis", await GetNameAsync(client, bia));
    }

    [Fact]
    public async Task Request_without_a_session_is_refused()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);

        foreach (var (method, body) in new[] { (HttpMethod.Get, null), (HttpMethod.Post, _ana), (HttpMethod.Patch, _ana) })
        {
            using var response = await client.SendAsync(method, Path, accessToken: null, body);
            await ErrorTests.AssertProblem(response, HttpStatusCode.Unauthorized, "invalid_access_token");
        }
    }

    [Fact]
    public async Task Name_and_sport_outside_the_rules_are_refused()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);

        foreach (var name in new[] { null, "", " A ", new string('a', 81), "A\0na" })
        {
            var body = new { displayName = name, mainSportCode = "futevolei", mainSportLevel = "beginner" };
            await AssertInvalidAsync(client, HttpMethod.Post, token, body);
        }

        // A list of codes is not a code, although the usual .NET converter joins it into one value.
        foreach (var sport in new[] { "padel", "FUTEVOLEI", "futevolei, beach_tennis", "beach_tennis,beach_volleyball", "1", "" })
        {
            var body = new { displayName = "Ana", mainSportCode = sport, mainSportLevel = "beginner" };
            await AssertInvalidAsync(client, HttpMethod.Post, token, body);
        }

        foreach (var level in new[] { "expert", "Beginner", "intermediate, advanced" })
        {
            var body = new { displayName = "Ana", mainSportCode = "futevolei", mainSportLevel = level };
            await AssertInvalidAsync(client, HttpMethod.Post, token, body);
        }

        await AssertInvalidAsync(client, HttpMethod.Post, token, new { displayName = "Ana", mainSportCode = "futevolei" });
        await AssertInvalidAsync(client, HttpMethod.Post, token, new { displayName = "Ana", mainSportLevel = "beginner" });
        Assert.Equal(0L, await RunSqlAsync(factory, "SELECT count(*) FROM player_profiles"));

        using var created = await client.SendAsync(HttpMethod.Post, Path, token, _ana);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        foreach (var body in new object[]
        {
            new { },
            new { displayName = " A " },
            new { displayName = new string('a', 81) },
            new { displayName = "A\0na" },
            new { mainSportCode = "padel" },
            new { mainSportCode = 1 },
            new { mainSportCode = "futevolei, beach_tennis" },
            new { mainSportLevel = "intermediate, advanced" },
        })
        {
            await AssertInvalidAsync(client, HttpMethod.Patch, token, body);
        }

        // The limits themselves are valid, and the outer spaces do not count.
        foreach (var name in new[] { "Lu", new string('a', 80) })
        {
            using var response = await client.SendAsync(HttpMethod.Patch, Path, token, new { displayName = $"  {name}  " });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(name, await GetNameAsync(client, token));
        }
    }

    [Fact]
    public async Task Invalid_field_is_named_as_in_the_request()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = new AuthClient(factory);
        var token = await SignInAsync(client, Email);

        foreach (var (method, body, paths) in new (HttpMethod, object, string[])[]
        {
            (HttpMethod.Post, new { }, ["displayName", "mainSportCode", "mainSportLevel"]),
            (HttpMethod.Post, new { displayName = "A", mainSportCode = "futevolei" }, ["displayName", "mainSportLevel"]),
            (HttpMethod.Post, new { displayName = "Ana", mainSportCode = "padel", mainSportLevel = "beginner" }, ["mainSportCode"]),
            (HttpMethod.Patch, new { displayName = "A" }, ["displayName"]),
            (HttpMethod.Patch, new { mainSportLevel = "expert" }, ["mainSportLevel"]),
            (HttpMethod.Patch, new { }, [""]),
        })
        {
            using var response = await client.SendAsync(method, Path, token, body);
            var problem = await ErrorTests.AssertProblem(response, HttpStatusCode.BadRequest, "validation_error");

            Assert.Equal(paths, ErrorTests.GetIssuePaths(problem).Order());
        }
    }

    private static async Task AssertInvalidAsync(AuthClient client, HttpMethod method, string token, object body)
    {
        using var response = await client.SendAsync(method, Path, token, body);
        await ErrorTests.AssertProblem(response, HttpStatusCode.BadRequest, "validation_error");
    }

    private static async Task<string> SignInAsync(AuthClient client, string email)
    {
        await client.InviteAsync(email);

        return (await client.SignInAsync(email)).AccessToken;
    }

    private static async Task<JsonElement> GetAsync(AuthClient client, string token)
    {
        using var response = await client.SendAsync(HttpMethod.Get, Path, token);

        return await ReadAsync(response);
    }

    private static async Task<string?> GetNameAsync(AuthClient client, string token) =>
        (await GetAsync(client, token)).GetProperty("profile").GetProperty("displayName").GetString();

    private static async Task<JsonElement> ReadAsync(
        HttpResponseMessage response,
        HttpStatusCode status = HttpStatusCode.OK)
    {
        Assert.Equal(status, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    private static async Task<object?> RunSqlAsync(ApiFactory factory, string sql)
    {
        await using var command = factory.Services.GetRequiredService<NpgsqlDataSource>().CreateCommand(sql);

        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }
}
