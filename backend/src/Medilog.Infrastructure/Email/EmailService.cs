using System.IO;
using System.Net.Sockets;
using System.Text;
using Medilog.Application.Common.Abstractions;
using Medilog.Application.Common.Exceptions;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;
using MailKitAuthenticationException = MailKit.Security.AuthenticationException;
using SystemAuthenticationException = System.Security.Authentication.AuthenticationException;

namespace Medilog.Infrastructure.Email;

/// <summary>
/// Sends transactional email over SMTP, or writes it to the development sink when SMTP is disabled
/// (F6-C1-T9, decision D-39).
/// </summary>
/// <remarks>
/// <para>
/// With SMTP enabled the message body is never logged, and SMTP failures are rethrown with a
/// generic <c>503 auth.not_configured</c> style failure instead of the SMTP detail. The development
/// sink is only reachable in the Development environment (the host refuses a disabled email service
/// elsewhere), so it intentionally writes the full message - including the one-time verification or
/// reset link - to the console as well as to the <c>.eml</c> file. That makes the flow testable
/// without SMTP credentials; no token ever reaches a log outside Development.
/// </para>
/// </remarks>
public sealed class EmailService : IEmailService
{
    private readonly EmailOptions _options;
    private readonly TimeProvider _clock;
    private readonly ILogger<EmailService> _logger;

    public EmailService(EmailOptions options, TimeProvider clock, ILogger<EmailService> logger)
    {
        _options = options;
        _clock = clock;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _options.EnsureCanSend();

        if (_options.Enabled)
        {
            await SendOverSmtpAsync(message, cancellationToken);
            return;
        }

        await WriteToDevelopmentSinkAsync(message, cancellationToken);
    }

    private async Task SendOverSmtpAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var mail = CreateMimeMessage(message);
        using var client = new SmtpClient();

        try
        {
            var socketOptions = _options.UseStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None;

            await client.ConnectAsync(_options.Host, _options.Port, socketOptions, cancellationToken);

            if (!string.IsNullOrWhiteSpace(_options.UserName))
            {
                await client.AuthenticateAsync(_options.UserName, _options.Password, cancellationToken);
            }

            await client.SendAsync(mail, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception exception) when (
            exception is ProtocolException or CommandException or ServiceNotConnectedException or
                ServiceNotAuthenticatedException or MailKitAuthenticationException or IOException or
                SocketException or SystemAuthenticationException or InvalidOperationException)
        {
            // The SMTP detail can name internal hosts and accounts, so it is not returned to the
            // client and not logged with the message body (AGENTS.md §5).
            _logger.LogError(exception, "Sending a transactional email failed.");

            throw new NotConfiguredException(
                "Email could not be sent. Try again later.",
                ErrorCodes.AuthNotConfigured);
        }
    }

    private async Task WriteToDevelopmentSinkAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_options.DevMailDirectory);

        var fileName = string.Concat(
            _clock.GetUtcNow().ToString("yyyyMMdd-HHmmssfff"),
            "-",
            Guid.NewGuid().ToString("N"),
            ".eml");

        var path = Path.Combine(_options.DevMailDirectory, fileName);
        var content = CreateMimeMessage(message).ToString();

        await File.WriteAllTextAsync(path, content, Encoding.UTF8, cancellationToken);

        // Development only: show the real link so the registration -> verification flow can be
        // exercised without an SMTP server. Program.cs refuses this sink outside Development.
        _logger.LogInformation(
            "SMTP is disabled, so a development email was written to {File}.\n" +
            "To: {Recipient}\nSubject: {Subject}\n{Body}",
            fileName,
            message.To,
            message.Subject,
            message.Body);
    }

    private MimeMessage CreateMimeMessage(EmailMessage message)
    {
        var body = new BodyBuilder
        {
            TextBody = message.Body,
            HtmlBody = message.HtmlBody,
        };
        var mail = new MimeMessage
        {
            Date = _clock.GetUtcNow(),
            Subject = message.Subject,
            Body = body.ToMessageBody(),
        };

        mail.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        mail.To.Add(MailboxAddress.Parse(message.To));

        return mail;
    }
}
