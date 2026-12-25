using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Suna.Application.Auth;

/// <summary>A random token that only its owner has. The database keeps the hash.</summary>
public static class OpaqueToken
{
    private const int ByteLength = 32;

    public static string Create() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(ByteLength));

    // A fast hash is enough, because the token has 256 random bits.
    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
