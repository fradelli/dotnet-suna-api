using System.ComponentModel.DataAnnotations;

namespace Suna.Api.Contracts;

/// <param name="Status">Always <c>ok</c>. A failure answers with Problem Details.</param>
internal sealed record HealthResponse([property: Required] string Status)
{
    public static HealthResponse Ok { get; } = new("ok");
}
