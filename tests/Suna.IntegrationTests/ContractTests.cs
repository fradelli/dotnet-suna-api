using System.Reflection;
using Suna.Application.Auth;
using Suna.Application.Errors;
using Suna.Application.Players;

namespace Suna.IntegrationTests;

public sealed class ContractTests
{
    [Fact]
    public void Every_error_of_a_use_case_is_in_the_contract()
    {
        var codes =
            from type in new[] { typeof(AuthErrors), typeof(PlayerErrors) }
            from property in type.GetProperties(BindingFlags.Public | BindingFlags.Static)
            select ((ApplicationError)property.GetValue(null)!).Code;

        Assert.Empty(codes.Except(Contract.GetAllCodes()));
    }

    [Fact]
    public void Required_field_of_a_request_does_not_accept_null()
    {
        var properties = Contract.Document.GetProperty("components").GetProperty("schemas")
            .GetProperty("CreatePlayerProfileRequest").GetProperty("properties");

        Assert.All(
            properties.EnumerateObject(),
            property => Assert.DoesNotContain("null", property.Value.GetRawText(), StringComparison.Ordinal));
    }
}
