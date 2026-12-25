using System.Diagnostics.CodeAnalysis;
using Suna.Application.Errors;

namespace Suna.Application.Results;

/// <summary>The outcome of a use case: a value, or an expected error.</summary>
public sealed class Result<T>
    where T : notnull
{
    private Result(T? value, ApplicationError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public ApplicationError? Error { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(ApplicationError error) => new(default, error);
}
