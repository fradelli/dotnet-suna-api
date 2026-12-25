using Microsoft.Extensions.Options;
using Npgsql;

namespace Suna.Infrastructure.Persistence;

/// <summary>Names the variable that is wrong and never its value, which holds a password.</summary>
public sealed class DatabaseOptionsValidator : IValidateOptions<DatabaseOptions>
{
    private const string Variable = "Database__ConnectionString";

    public ValidateOptionsResult Validate(string? name, DatabaseOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return ValidateOptionsResult.Fail($"{Variable} is required.");
        }

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(options.ConnectionString);

            return string.IsNullOrWhiteSpace(builder.Host) || string.IsNullOrWhiteSpace(builder.Database)
                ? ValidateOptionsResult.Fail($"{Variable} must name a host and a database.")
                : ValidateOptionsResult.Success;
        }
        catch (ArgumentException)
        {
            return ValidateOptionsResult.Fail($"{Variable} is not a valid PostgreSQL connection string.");
        }
    }
}
