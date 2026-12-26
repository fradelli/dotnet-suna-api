using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace Suna.IntegrationTests;

/// <summary>Endpoints that exist only in tests, to reach the error paths of the foundation.</summary>
[ApiController]
[Route("test")]
public sealed class FailureController : ControllerBase
{
    [HttpGet("unexpected")]
    public IActionResult Unexpected() => throw new InvalidOperationException("person@example.com");

    [HttpPost("validation")]
    public IActionResult Validation(ValidationBody body) => Ok(body);
}

public sealed record ValidationBody
{
    [Required]
    public string? Name { get; init; }

    public ValidationAddress? Address { get; init; }
}

public sealed record ValidationAddress(string? Street);
