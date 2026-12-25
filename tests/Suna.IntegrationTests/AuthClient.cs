using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Suna.Application.Auth;

namespace Suna.IntegrationTests;

internal sealed record SignedIn(string AccessToken, string RefreshToken, string SetCookie, JsonElement Body);

/// <summary>A browser that keeps no cookie, so each test chooses the token that it sends.</summary>
internal sealed class AuthClient(ApiFactory factory) : IDisposable
{
    private readonly HttpClient _http =
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => _http.Dispose();

    public async Task ManageTestersAsync(Func<BetaTesters, Task> work)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await work(scope.ServiceProvider.GetRequiredService<BetaTesters>());
    }

    public Task InviteAsync(string email) => ManageTestersAsync(testers => testers.InviteAsync(email, Cancellation));

    public Task<HttpResponseMessage> RequestLinkAsync(string email) =>
        _http.PostAsJsonAsync("/auth/magic-link/request", new { email }, Cancellation);

    public async Task<SentLink> GetLinkAsync(string email)
    {
        using var response = await RequestLinkAsync(email);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        return await factory.Inbox.ReadAsync();
    }

    public Task<HttpResponseMessage> ConsumeAsync(string token) =>
        _http.PostAsJsonAsync("/auth/magic-link/consume", new { token }, Cancellation);

    public Task<HttpResponseMessage> SignInWithGoogleAsync(string credential) =>
        _http.PostAsJsonAsync("/auth/google/sign-in", new { credential }, Cancellation);

    /// <summary>Signs an invited email in with a new link.</summary>
    public async Task<SignedIn> SignInAsync(string email)
    {
        using var response = await ConsumeAsync((await GetLinkAsync(email)).Token);

        return await ReadAsync(response);
    }

    public Task<HttpResponseMessage> RefreshAsync(string? refreshToken, string? accessToken = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/auth/refresh");

        if (refreshToken is not null)
        {
            request.Headers.Add("Cookie", $"suna_refresh_token={refreshToken}");
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return _http.SendAsync(request, Cancellation);
    }

    public Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? accessToken, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return _http.SendAsync(request, Cancellation);
    }

    public async Task<HttpStatusCode> GetSessionStatusAsync(string accessToken)
    {
        using var response = await SendAsync(HttpMethod.Get, "/auth/me", accessToken);

        return response.StatusCode;
    }

    public static async Task<SignedIn> ReadAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        var cookie = response.Headers.GetValues("Set-Cookie").Single();

        return new SignedIn(
            body.GetProperty("accessToken").GetString()!,
            cookie.Split(';')[0].Split('=', 2)[1],
            cookie,
            body);
    }
}
