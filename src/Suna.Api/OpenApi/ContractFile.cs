using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Suna.Api.OpenApi;

/// <summary>Writes the contract from the code, without starting the server or needing its configuration.</summary>
internal static class ContractFile
{
    public const string Command = "generate-openapi";

    public static async Task WriteAsync(IServiceProvider services, string path)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider
            .GetRequiredKeyedService<IOpenApiDocumentProvider>(OpenApiSetup.DocumentName);
        var document = await provider.GetOpenApiDocumentAsync();
        var json = await document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1);

        await File.WriteAllTextAsync(path, json.ReplaceLineEndings("\n").TrimEnd() + "\n");
    }
}
