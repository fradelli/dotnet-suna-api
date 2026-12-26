namespace Suna.Api.Auth;

/// <summary>Lets a blocked or disabled account call an action that has <c>[Authorize]</c>, such as sign-out.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class AllowForbiddenAccountAttribute : Attribute;
