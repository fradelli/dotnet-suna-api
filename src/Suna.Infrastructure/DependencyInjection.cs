using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Suna.Application.Auth;
using Suna.Application.Health;
using Suna.Application.Players;
using Suna.Application.Sports;
using Suna.Infrastructure.Auth;
using Suna.Infrastructure.Email;
using Suna.Infrastructure.Persistence;
using Suna.Infrastructure.Players;
using Suna.Infrastructure.Sports;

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
        services.AddDbContext<SunaDbContext>((provider, options) => options
            .UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>())
            .UseSnakeCaseNamingConvention()
            // These events log the exception message, which can carry personal data. The API logs its type.
            .ConfigureWarnings(warnings => warnings.Ignore(
                CoreEventId.QueryIterationFailed,
                CoreEventId.SaveChangesFailed,
                RelationalEventId.CommandError,
                RelationalEventId.ConnectionError)));
        services.AddScoped<ISportsCatalog, SportsCatalog>();
        services.AddScoped<IPlayerProfileStore, PlayerProfileStore>();
        services.AddScoped<CreatePlayerProfile>();
        services.AddScoped<UpdatePlayerProfile>();

        return services.AddAuth();
    }

    private static IServiceCollection AddAuth(this IServiceCollection services)
    {
        services.AddOptions<AuthOptions>().BindConfiguration(AuthOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<AuthOptions>, AuthOptionsValidator>();
        services.AddOptions<EmailOptions>().BindConfiguration(EmailOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IGoogleIdTokenVerifier, GoogleIdTokenVerifier>();
        services.AddSingleton(provider => new GoogleSigningKeys(
            new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) },
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<GoogleSigningKeys>>()));
        services.AddSingleton<IMagicLinkSender, SmtpMagicLinkSender>();
        services.AddSingleton<MagicLinkWorker>();
        services.AddSingleton<IMagicLinkRequests>(provider => provider.GetRequiredService<MagicLinkWorker>());
        services.AddHostedService(provider => provider.GetRequiredService<MagicLinkWorker>());
        services.AddScoped<IAuthTransaction, AuthTransaction>();
        services.AddScoped<IBetaTesterStore, BetaTesterStore>();
        services.AddScoped<IExternalIdentityStore, ExternalIdentityStore>();
        services.AddScoped<IMagicLinkStore, MagicLinkStore>();
        services.AddScoped<ISessionStore, SessionStore>();

        services.AddScoped<AuthenticateSession>();
        services.AddScoped<BetaTesters>();
        services.AddScoped<ConsumeMagicLink>();
        services.AddScoped<RefreshSession>();
        services.AddScoped<SendMagicLink>();
        services.AddScoped<SessionOpener>();
        services.AddScoped<SignInWithGoogle>();
        services.AddScoped<SignOut>();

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
