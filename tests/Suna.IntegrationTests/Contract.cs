using System.Net;
using System.Text.Json;

namespace Suna.IntegrationTests;

/// <summary>Reads the committed contract, to compare it with what the API really answers.</summary>
internal static class Contract
{
    private static readonly string[] _methods = ["get", "post", "patch"];

    public static JsonElement Document { get; } = JsonDocument
        .Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "suna-api.json"))).RootElement;

    /// <summary>
    /// Fails when an operation answers an error that the contract does not list. An unknown path has no
    /// operation, and the errors of the HTTP layer itself are only in the default response.
    /// </summary>
    public static void AssertDeclared(HttpRequestMessage request, HttpStatusCode status, string code)
    {
        if (Document.GetProperty("paths").TryGetProperty(request.RequestUri!.AbsolutePath, out var path)
            && path.TryGetProperty(request.Method.Method.ToLowerInvariant(), out var operation)
            && status is not (HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.UnsupportedMediaType))
        {
            Assert.Contains(code, GetCodes(operation.GetProperty("responses").GetProperty(((int)status).ToString())));
        }
    }

    public static IEnumerable<string> GetAllCodes() =>
        from path in Document.GetProperty("paths").EnumerateObject()
        from operation in path.Value.EnumerateObject()
        where _methods.Contains(operation.Name)
        from response in operation.Value.GetProperty("responses").EnumerateObject()
        where response.Name[0] is '4' or '5'
        from code in GetCodes(response.Value)
        select code;

    private static IEnumerable<string> GetCodes(JsonElement response) =>
        from part in response.GetProperty("content").GetProperty("application/problem+json")
            .GetProperty("schema").GetProperty("allOf").EnumerateArray()
        where part.TryGetProperty("properties", out _)
        from code in part.GetProperty("properties").GetProperty("code").GetProperty("enum").EnumerateArray()
        select code.GetString()!;
}
