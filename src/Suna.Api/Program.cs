using Microsoft.AspNetCore.HttpOverrides;
using Suna.Api.Auth;
using Suna.Api.Commands;
using Suna.Api.Cors;
using Suna.Api.Errors;
using Suna.Api.Http;
using Suna.Api.Json;
using Suna.Api.OpenApi;
using Suna.Infrastructure;
using Suna.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;

    // The largest valid body is a Google token of 4 KB. The server default is about 30 MB.
    options.Limits.MaxRequestBodySize = 100 * 1024;
});
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
});

// Registered before AddProblemDetails, so it is the first writer that the framework asks.
builder.Services.AddSingleton<IProblemDetailsWriter, JsonProblemDetailsWriter>();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemMetadata.Apply);
builder.Services.AddExceptionHandler<UnexpectedExceptionHandler>();
builder.Services.AddJson();
builder.Services.AddFrontendCors();
builder.Services.AddRateLimits();
builder.Services.AddSessionAuthentication();
builder.Services.AddContract();
builder.Services.AddInfrastructure();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

if (args is [ContractFile.Command, var path])
{
    await ContractFile.WriteAsync(app.Services, path);

    return 0;
}

if (args is [DatabaseMigrator.Command])
{
    await DatabaseMigrator.MigrateAsync(app.Services);

    return 0;
}

if (args is [BetaTesterCommand.Command, ..])
{
    return await BetaTesterCommand.RunAsync(app.Services, args.ElementAtOrDefault(1), Console.In, Console.Out);
}

var proxy = app.Configuration.GetSection(ProxyOptions.SectionName).Get<ProxyOptions>();

if (proxy is { TrustForwardedHeaders: true })
{
    app.UseForwardedHeaders();
}

app.UseMiddleware<RequestIdMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.RunAsync();

return 0;
