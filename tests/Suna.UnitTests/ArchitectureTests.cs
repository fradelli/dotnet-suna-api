using System.Reflection;

namespace Suna.UnitTests;

public sealed class ArchitectureTests
{
    [Theory]
    [InlineData("Suna.Domain")]
    [InlineData("Suna.Application", "Suna.Domain")]
    [InlineData("Suna.Infrastructure", "Suna.Application", "Suna.Domain")]
    public void Layer_references_only_the_layers_below(string layer, params string[] allowed)
    {
        var references = References(layer).Where(name => name.StartsWith("Suna.", StringComparison.Ordinal));

        Assert.Empty(references.Except(allowed));
    }

    [Theory]
    [InlineData("Suna.Domain")]
    [InlineData("Suna.Application")]
    public void Inner_layer_references_no_web_contract_or_database_package(string layer)
    {
        string[] forbidden = ["Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.OpenApi", "Npgsql"];

        Assert.DoesNotContain(
            References(layer),
            name => forbidden.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }

    private static IEnumerable<string> References(string assembly) =>
        Assembly.Load(assembly).GetReferencedAssemblies().Select(reference => reference.Name!);
}
