namespace Suna.Api.Errors;

/// <summary>
/// Writes Problem Details whatever the <c>Accept</c> header says. The default writer falls back to
/// plain text when the client does not accept JSON.
/// </summary>
internal sealed class JsonProblemDetailsWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) => true;

    public async ValueTask WriteAsync(ProblemDetailsContext context)
    {
        ProblemMetadata.Apply(context);

        await context.HttpContext.Response.WriteAsJsonAsync(
            context.ProblemDetails,
            context.ProblemDetails.GetType(),
            options: null,
            contentType: "application/problem+json",
            context.HttpContext.RequestAborted);
    }
}
