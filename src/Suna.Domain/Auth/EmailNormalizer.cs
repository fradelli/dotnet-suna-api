namespace Suna.Domain.Auth;

public static class EmailNormalizer
{
    /// <summary>Gives the only form in which an email is stored and compared.</summary>
    public static string Normalize(string email)
    {
        ArgumentNullException.ThrowIfNull(email);

#pragma warning disable CA1308 // An address is shown to people in lowercase.
        return email.Trim().ToLowerInvariant();
#pragma warning restore CA1308
    }
}
