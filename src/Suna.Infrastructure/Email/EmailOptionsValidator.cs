using Microsoft.Extensions.Options;
using MimeKit;

namespace Suna.Infrastructure.Email;

/// <summary>Names the variable that is wrong and never its value.</summary>
public sealed class EmailOptionsValidator : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Host))
        {
            failures.Add("Email__Host is required.");
        }

        if (options.Port is < 1 or > 65535)
        {
            failures.Add("Email__Port must be a port number.");
        }

        if (options.User.Length == 0 != (options.Password.Length == 0))
        {
            failures.Add("Email__User and Email__Password must both have a value or both be empty.");
        }

        if (!MailboxAddress.TryParse(options.FromAddress, out _))
        {
            failures.Add("Email__FromAddress must be an email address.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
