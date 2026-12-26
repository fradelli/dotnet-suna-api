using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Suna.Application.Errors;

namespace Suna.Api.Errors;

/// <summary>Answers a request that fails validation, with one issue for each message.</summary>
internal static class ValidationProblem
{
    private static readonly char[] _pathSeparators = ['$', '.', '[', ']'];

    public static IActionResult Create(ActionContext context)
    {
        var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateProblemDetails(context.HttpContext, StatusCodes.Status400BadRequest);
        problem.Extensions[ProblemMetadata.CodeKey] = ErrorCodes.ValidationError;
        problem.Extensions[ProblemMetadata.IssuesKey] = GetIssues(context);

        return new BadRequestObjectResult(problem);
    }

    private static ApiValidationIssue[] GetIssues(ActionContext context)
    {
        // A body that cannot be read also fails as a missing parameter, under the C# name of the parameter.
        var bodyName = context.ActionDescriptor.Parameters
            .FirstOrDefault(parameter => parameter.BindingInfo?.BindingSource == BindingSource.Body)?.Name;
        var entries = context.ModelState.Where(entry => entry.Value is { Errors.Count: > 0 }).ToList();
        var fields = entries.Where(entry => entry.Key != bodyName).ToList();

        return
        [
            .. from entry in fields.Count > 0 ? fields : entries
               from error in entry.Value!.Errors
               select new ApiValidationIssue(entry.Key == bodyName ? [] : GetPath(entry.Key), error.ErrorMessage),
        ];
    }

    /// <summary>The key is <c>name</c> after a validation and <c>$.name</c> after a JSON failure.</summary>
    private static string[] GetPath(string key) => key.Split(_pathSeparators, StringSplitOptions.RemoveEmptyEntries);
}
