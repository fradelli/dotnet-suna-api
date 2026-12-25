namespace Suna.Domain.Auth;

/// <summary>How the person signed in to open a session.</summary>
public enum SessionSource
{
    MagicLink,
    Google,
}
