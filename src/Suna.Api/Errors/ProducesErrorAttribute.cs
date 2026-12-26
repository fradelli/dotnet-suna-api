using System.Reflection;
using Suna.Application.Errors;

namespace Suna.Api.Errors;

/// <summary>Lists in the contract the errors that an action returns, by the names of their properties.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
internal sealed class ProducesErrorAttribute(Type errors, params string[] names) : Attribute
{
    public IEnumerable<ApplicationError> Errors { get; } =
    [
        .. from name in names
           let property = errors.GetProperty(name, BindingFlags.Public | BindingFlags.Static)
           select (ApplicationError)property!.GetValue(null)!,
    ];
}
