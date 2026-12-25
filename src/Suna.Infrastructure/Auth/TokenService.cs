using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Suna.Application.Auth;

namespace Suna.Infrastructure.Auth;

internal sealed class TokenService : ITokenService
{
    private const string Issuer = "suna-api";
    private const string Audience = "suna-web";

    private static readonly TimeSpan _accessTokenLifetime = TimeSpan.FromMinutes(15);

    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false };
    private readonly byte[] _refreshTokenKey;
    private readonly SigningCredentials _signing;
    private readonly TokenValidationParameters _validation;

    public TokenService(IOptions<AuthOptions> options, TimeProvider clock)
    {
        var secret = Encoding.UTF8.GetBytes(options.Value.Secret);

        // Each use has its own key, so a token of one kind says nothing about the other.
        _refreshTokenKey = DeriveKey(secret, "refresh-token");
        _signing = new SigningCredentials(
            new SymmetricSecurityKey(DeriveKey(secret, "access-token")),
            SecurityAlgorithms.HmacSha256);
        _validation = new TokenValidationParameters
        {
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            IssuerSigningKey = _signing.Key,
            LifetimeValidator = (_, expires, _, _) => expires > clock.GetUtcNow().UtcDateTime,
        };
    }

    public AccessToken IssueAccessToken(Guid accountId, Guid sessionId, DateTimeOffset now)
    {
        // A token holds whole seconds, so the response shows the same instant.
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds((now + _accessTokenLifetime).ToUnixTimeSeconds());
        var value = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _signing,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, accountId.ToString()),
                new Claim(JwtRegisteredClaimNames.Sid, sessionId.ToString()),
            ]),
        });

        return new AccessToken(value, expiresAt);
    }

    public async Task<AccessTokenClaims?> ReadAccessTokenAsync(string token)
    {
        var result = await _handler.ValidateTokenAsync(token, _validation);

        return result is { IsValid: true, SecurityToken: JsonWebToken jwt }
            && Guid.TryParse(jwt.Subject, out var accountId)
            && jwt.TryGetPayloadValue<string>(JwtRegisteredClaimNames.Sid, out var sid)
            && Guid.TryParse(sid, out var sessionId)
                ? new AccessTokenClaims(accountId, sessionId)
                : null;
    }

    public string DeriveRefreshToken(string previousToken, Guid nextId) =>
        Base64Url.EncodeToString(
            HMACSHA256.HashData(_refreshTokenKey, Encoding.UTF8.GetBytes($"{nextId}:{previousToken}")));

    private static byte[] DeriveKey(byte[] secret, string use) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, outputLength: 32, info: Encoding.UTF8.GetBytes(use));
}
