using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Suna.Application.Health;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>().BindConfiguration(DatabaseOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<DatabaseOptions>, DatabaseOptionsValidator>();
        services.AddSingleton(provider => CreateDataSource(
            provider.GetRequiredService<IOptions<DatabaseOptions>>().Value));
        services.AddSingleton<IReadinessProbe, DatabaseReadinessProbe>();

        return services;
    }

    private static NpgsqlDataSource CreateDataSource(DatabaseOptions options)
    {
        var connection = new NpgsqlConnectionStringBuilder(options.ConnectionString)
        {
            // The container has no Kerberos library, and looking for it writes plain text among the JSON logs.
            GssEncryptionMode = GssEncryptionMode.Disable,
        };

        return NpgsqlDataSource.Create(connection);
    }
}
