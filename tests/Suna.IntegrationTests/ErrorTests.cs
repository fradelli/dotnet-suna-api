using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Suna.IntegrationTests;

public sealed class ErrorTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Unknown_path_is_a_problem()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/missing", TestContext.Current.CancellationToken);

        await AssertProblem(response, HttpStatusCode.NotFound, "resource_not_found");
    }

    [Fact]
    public async Task Wrong_method_is_a_problem_even_when_the_client_accepts_only_html()
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/health/live");
        request.Headers.Add("Accept", "text/html");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        await AssertProblem(response, HttpStatusCode.MethodNotAllowed, "bad_request");
    }

    [Fact]
    public async Task Unexpected_exception_hides_its_message()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/test/unexpected", TestContext.Current.CancellationToken);

        var body = await AssertProblem(response, HttpStatusCode.InternalServerError, "internal_error");
        Assert.DoesNotContain("person@example.com", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{}", "name")]
    [InlineData("""{"name":null}""", "name")]
    [InlineData("""{"name":1}""", "name")]
    [InlineData("""{"address":{"street":1}}""", "address.street")]
    [InlineData("{ not json", "")]
    [InlineData("null", "")]
    [InlineData("", "")]
    public async Task Invalid_body_is_a_validation_problem_that_names_the_field(string json, string path)
    {
        using var client = _factory.CreateClient();
        using var content = new StringContent(json, new System.Net.Http.Headers.MediaTypeHeaderValue("application/json"));
        using var response = await client.PostAsync("/test/validation", content, TestContext.Current.CancellationToken);

        var body = await AssertProblem(response, HttpStatusCode.BadRequest, "validation_error");
        Assert.Equal([path], GetIssuePaths(body));
        Assert.DoesNotContain("System.", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Suna.", body, StringComparison.Ordinal);
        Assert.DoesNotContain("\"errors\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Body_over_the_limit_is_a_problem()
    {
        _factory.UseKestrel(port: 0);
        using var client = _factory.CreateClient();
        using var content = new StringContent(
            $$"""{"name":"{{new string('a', 100 * 1024)}}"}""",
            new System.Net.Http.Headers.MediaTypeHeaderValue("application/json"));
        using var response = await client.PostAsync("/test/validation", content, TestContext.Current.CancellationToken);

        await AssertProblem(response, HttpStatusCode.RequestEntityTooLarge, "bad_request");
    }

    [Fact]
    public async Task Request_over_the_limit_is_a_problem_and_health_has_no_limit()
    {
        using var client = _factory.CreateClient();
        var cancellationToken = TestContext.Current.CancellationToken;

        for (var count = 0; count < 120; count++)
        {
            using var allowed = await client.GetAsync("/missing", cancellationToken);
            Assert.Equal(HttpStatusCode.NotFound, allowed.StatusCode);
        }

        using var limited = await client.GetAsync("/missing", cancellationToken);
        await AssertProblem(limited, HttpStatusCode.TooManyRequests, "rate_limited");
        Assert.NotNull(limited.Headers.RetryAfter);

        using var health = await client.GetAsync("/health/live", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    [Theory]
    [InlineData("client-id.1", true)]
    [InlineData("has a space", false)]
    public async Task Request_id_of_the_caller_is_kept_only_when_it_is_safe(string sent, bool kept)
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/missing");
        request.Headers.Add("X-Request-Id", sent);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(kept, response.Headers.GetValues("X-Request-Id").Single() == sent);
    }

    internal static async Task<string> AssertProblem(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("title").GetString()));
        Assert.Equal(code, problem.GetProperty("code").GetString());
        Assert.Equal(response.Headers.GetValues("X-Request-Id").Single(), problem.GetProperty("requestId").GetString());

        Contract.AssertDeclared(response.RequestMessage!, status, code);

        return problem.GetRawText();
    }

    /// <summary>Returns the path of each issue as text, which is empty when the issue is about the whole body.</summary>
    internal static IEnumerable<string> GetIssuePaths(string problem) =>
        from issue in JsonDocument.Parse(problem).RootElement.GetProperty("issues").EnumerateArray()
        select string.Join('.', issue.GetProperty("path").EnumerateArray().Select(part => part.GetString()));
}
