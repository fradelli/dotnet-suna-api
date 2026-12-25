using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Suna.IntegrationTests;

/// <summary>Signs ID tokens and serves their public keys, as Google does.</summary>
public sealed class TestGoogle(TimeProvider clock) : HttpMessageHandler
{
    public const string ClientId = "suna-tests.apps.googleusercontent.com";

    private RsaSecurityKey _key = CreateKey();

    public bool IsDown { get; set; }

    /// <summary>Accepts the request and never answers it.</summary>
    public bool IsStuck { get; set; }

    public int Downloads { get; private set; }

    public void ReplaceKey() => _key = CreateKey();

    /// <summary>Creates a valid token. A test changes one claim to make it wrong; null removes the claim.</summary>
    public string Issue(string email, string subject = "google-1", params (string Name, object? Value)[] changes)
    {
        var claims = CreateClaims(email, subject, changes);

        return new JsonWebTokenHandler().CreateToken(
            JsonSerializer.Serialize(claims),
            new SigningCredentials(_key, SecurityAlgorithms.RsaSha256));
    }

    /// <summary>Signs with the public key as if it were a secret, which a careless check accepts.</summary>
    public string IssueWithPublicKeyAsSecret(string email)
    {
        var secret = new SymmetricSecurityKey(_key.Rsa.ExportSubjectPublicKeyInfo()) { KeyId = _key.KeyId };

        return new JsonWebTokenHandler().CreateToken(
            JsonSerializer.Serialize(CreateClaims(email, "google-1", [])),
            new SigningCredentials(secret, SecurityAlgorithms.HmacSha256));
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Assert.Equal("https://www.googleapis.com/oauth2/v3/certs", request.RequestUri!.ToString());
        Downloads++;

        if (IsStuck)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        var key = JsonWebKeyConverter.ConvertFromRSASecurityKey(new RsaSecurityKey(_key.Rsa.ExportParameters(false))
        {
            KeyId = _key.KeyId,
        });
        var json = JsonSerializer.Serialize(new
        {
            keys = new[] { new { kty = key.Kty, use = "sig", alg = "RS256", kid = key.Kid, n = key.N, e = key.E } },
        });

        return IsDown
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) };
    }

    private static RsaSecurityKey CreateKey() => new(RSA.Create(2048)) { KeyId = Guid.NewGuid().ToString("N") };

    private Dictionary<string, object> CreateClaims(
        string email,
        string subject,
        (string Name, object? Value)[] changes)
    {
        var now = clock.GetUtcNow();
        var claims = new Dictionary<string, object>
        {
            ["iss"] = "https://accounts.google.com",
            ["aud"] = ClientId,
            ["sub"] = subject,
            ["email"] = email,
            ["email_verified"] = true,
            ["name"] = "Ana Souza",
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = now.AddHours(1).ToUnixTimeSeconds(),
        };

        foreach (var (name, value) in changes)
        {
            claims.Remove(name);

            if (value is not null)
            {
                claims[name] = value;
            }
        }

        return claims;
    }
}
