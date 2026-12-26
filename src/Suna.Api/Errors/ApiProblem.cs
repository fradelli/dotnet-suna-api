using System.ComponentModel.DataAnnotations;

namespace Suna.Api.Errors;

// Only the OpenAPI file uses this type. ProblemMetadata fills the real body.
/// <summary>Problem Details (RFC 9457) with the fields that every error of this API has.</summary>
internal sealed record ApiProblem
{
    public string? Type { get; init; }

    [Required]
    public required string Title { get; init; }

    [Required]
    public required int Status { get; init; }

    public string? Detail { get; init; }

    public string? Instance { get; init; }

    /// <summary>Stable code. Clients branch on it and never on the texts.</summary>
    [Required]
    public required string Code { get; init; }

    /// <summary>Same value as the <c>X-Request-Id</c> header.</summary>
    [Required]
    public required string RequestId { get; init; }

    /// <summary>What is wrong with the request, only when the code is <c>validation_error</c>.</summary>
    public IReadOnlyList<ApiValidationIssue>? Issues { get; init; }
}
