using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MimeKit;
using Suna.Application.Auth;
using Suna.Domain.Auth;
using Suna.Infrastructure.Auth;

namespace Suna.Infrastructure.Email;

internal sealed class SmtpMagicLinkSender(
    IHostEnvironment environment,
    IOptions<AuthOptions> auth,
    IOptions<EmailOptions> smtp) : IMagicLinkSender
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(15);

    public async Task SendAsync(string email, string token, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);

        var options = smtp.Value;
        using var message = CreateMessage(email, $"{auth.Value.WebAppUrl}/sign-in/magic-link?token={token}");
        using var client = new SmtpClient();

        await client.ConnectAsync(options.Host, options.Port, GetSecurity(options.Port), timeout.Token);

        if (options.User.Length > 0)
        {
            await client.AuthenticateAsync(options.User, options.Password, timeout.Token);
        }

        await client.SendAsync(new SendRequest(message), timeout.Token);
        await client.DisconnectAsync(quit: true, timeout.Token);
    }

    private MimeMessage CreateMessage(string email, string link)
    {
        var minutes = MagicLink.Lifetime.TotalMinutes;
        var message = new MimeMessage { Subject = "Seu link para entrar na Suna" };
        message.From.Add(new MailboxAddress("Suna", smtp.Value.FromAddress));
        message.To.Add(new MailboxAddress(string.Empty, email));

        // The token has only letters, digits, "-", and "_", so the link needs no escape in HTML.
        message.Body = new BodyBuilder
        {
            TextBody = $"""
                Use este link para entrar na Suna:

                {link}

                Ele vale por {minutes} minutos e funciona uma única vez.

                Se você não pediu este link, ignore este e-mail.
                """,
            HtmlBody = $"""
                <p><a href="{link}">Entrar na Suna</a></p>
                <p>O link vale por {minutes} minutos e funciona uma única vez.</p>
                <p>Se você não pediu este link, ignore este e-mail.</p>
                """,
        }.ToMessageBody();

        return message;
    }

    /// <summary>Only the local inbox accepts a connection without TLS.</summary>
    private SecureSocketOptions GetSecurity(int port)
    {
        const int implicitTlsPort = 465;

        if (environment.IsDevelopment())
        {
            return SecureSocketOptions.StartTlsWhenAvailable;
        }

        return port == implicitTlsPort ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
    }
}
