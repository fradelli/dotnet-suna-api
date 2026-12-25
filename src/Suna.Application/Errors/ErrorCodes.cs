namespace Suna.Application.Errors;

/// <summary>Public error codes. Clients branch on them, so a published code never changes.</summary>
public static class ErrorCodes
{
    public const string BadRequest = "bad_request";
    public const string ValidationError = "validation_error";
    public const string Unauthorized = "unauthorized";
    public const string Forbidden = "forbidden";
    public const string ResourceNotFound = "resource_not_found";
    public const string Conflict = "conflict";
    public const string BusinessRuleViolation = "business_rule_violation";
    public const string RateLimited = "rate_limited";
    public const string InternalError = "internal_error";
    public const string ServiceUnavailable = "service_unavailable";
}
