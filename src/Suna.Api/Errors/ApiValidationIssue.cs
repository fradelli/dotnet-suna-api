using System.ComponentModel.DataAnnotations;

namespace Suna.Api.Errors;

/// <param name="Path">The JSON names that lead to the field. It is empty when the issue is about the whole body.</param>
/// <param name="Message">Text for developers.</param>
internal sealed record ApiValidationIssue(
    [property: Required] IReadOnlyList<string> Path,
    [property: Required] string Message);
