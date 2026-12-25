using System.Net;
using System.Text.Json;

namespace Suna.IntegrationTests;

public sealed class SportsTests(PostgresFixture postgres)
{
    private const string Catalog = """
        {
          "sports": [
            {"code":"futevolei","name":"Futevolei","availableLevels":["beginner","intermediate","advanced"]},
            {"code":"beach_tennis","name":"Beach tennis","availableLevels":["beginner","intermediate","advanced"]},
            {"code":"beach_volleyball","name":"Beach volleyball","availableLevels":["beginner","intermediate","advanced"]}
          ],
          "levels": [
            {"code":"beginner","name":"Beginner"},
            {"code":"intermediate","name":"Intermediate"},
            {"code":"advanced","name":"Advanced"}
          ]
        }
        """;

    [Theory]
    [InlineData(null)]
    [InlineData("Bearer malformed")]
    [InlineData("not a scheme")]
    public async Task Catalog_is_public_and_stable(string? authorization)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = factory.CreateClient();

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/sports");
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
            await AssertCatalog(response);
        }
    }

    [Theory]
    [InlineData("https://app.example.com", true)]
    [InlineData("https://evil.example.com", false)]
    public async Task Only_a_configured_origin_can_read_the_catalog(string origin, bool allowed)
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/sports");
        request.Headers.Add("Origin", origin);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task Catalog_has_the_default_rate_limit()
    {
        await using var factory = await postgres.CreateApiAsync();
        using var client = factory.CreateClient();

        for (var count = 0; count < 120; count++)
        {
            using var allowed = await client.GetAsync("/sports", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using var limited = await client.GetAsync("/sports", TestContext.Current.CancellationToken);
        await ErrorTests.AssertProblem(limited, HttpStatusCode.TooManyRequests, "rate_limited");
    }

    [Fact]
    public async Task Database_failure_shows_no_detail_in_the_response_or_the_logs()
    {
        // The database exists and has no table, so the query itself fails.
        await using var factory = await postgres.CreateApiOnEmptyDatabaseAsync();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/sports", TestContext.Current.CancellationToken);

        var body = await ErrorTests.AssertProblem(response, HttpStatusCode.InternalServerError, "internal_error");
        Assert.DoesNotContain("relation", body, StringComparison.Ordinal);
        Assert.Contains(factory.Logs, line => line.Contains("PostgresException", StringComparison.Ordinal));
        Assert.DoesNotContain(factory.Logs, line => line.Contains("does not exist", StringComparison.Ordinal));
    }

    private static async Task AssertCatalog(HttpResponseMessage response)
    {
        var actual = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var expected = JsonDocument.Parse(Catalog);

        // The compact text also proves the order of the arrays and of the fields.
        Assert.Equal(JsonSerializer.Serialize(expected.RootElement), actual);
    }
}
