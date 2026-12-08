using System.Net;
using System.Net.Sockets;
using System.Text;
using Medilog.Application.Common.Abstractions;
using Medilog.Application.Common.Exceptions;
using Medilog.Infrastructure.Email;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;

namespace Medilog.Application.Tests.Email;

/// <summary>
/// Transactional-email behaviour (F6-C1-T9, decision D-39): the development file sink and the
/// refusal to pretend mail was delivered when SMTP is switched on but incomplete.
/// </summary>
public sealed class EmailServiceTests : IDisposable
{
    private const string To = "new.doctor@medilog.test";
    private const string Subject = "Verify your Medilog email address";
    private const string Body = "Open https://app.medilog.test/verify-email?token=abc123 to confirm.";

    private readonly string _sinkDirectory = Path.Combine(
        Path.GetTempPath(),
        $"medilog-dev-mail-{Guid.NewGuid():N}");

    [Fact]
    public async Task Disabled_smtp_writes_the_message_to_the_development_sink()
    {
        // Arrange: Email:Enabled is false, so nothing may leave the machine (D-39).
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 14, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(new EmailOptions
        {
            Enabled = false,
            DevMailDirectory = _sinkDirectory,
        }, clock);

        // Act
        await service.SendAsync(new EmailMessage(To, Subject, Body), CancellationToken.None);

        // Assert
        var file = Assert.Single(Directory.GetFiles(_sinkDirectory, "*.eml"));
        var content = await File.ReadAllTextAsync(file);

        Assert.Contains($"To: {To}", content, StringComparison.Ordinal);
        Assert.Contains($"Subject: {Subject}", content, StringComparison.Ordinal);
        Assert.Contains(Body, content, StringComparison.Ordinal);
        Assert.Contains("Date:", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Enabled_smtp_without_a_host_fails_without_writing_a_file()
    {
        // Arrange: Enabled means mail must really be sent, so an incomplete configuration is an
        // error, not a silent fallback to the sink.
        var service = CreateService(new EmailOptions
        {
            Enabled = true,
            Host = string.Empty,
            DevMailDirectory = _sinkDirectory,
        }, new FixedClock(DateTimeOffset.UtcNow));

        // Act
        var failure = await Assert.ThrowsAsync<NotConfiguredException>(
            () => service.SendAsync(new EmailMessage(To, Subject, Body), CancellationToken.None));

        // Assert
        Assert.Equal(ErrorCodes.AuthNotConfigured, failure.Code);
        Assert.False(Directory.Exists(_sinkDirectory));
    }

    [Fact]
    public async Task Enabled_smtp_sends_a_mime_message_with_mailkit()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var receivingTask = ReceiveSmtpMessageAsync(listener, timeout.Token);
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 14, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(new EmailOptions
        {
            Enabled = true,
            Host = IPAddress.Loopback.ToString(),
            Port = port,
            UseStartTls = false,
            FromAddress = "no-reply@medilog.test",
            FromName = "Medilog",
        }, clock);

        await service.SendAsync(
            new EmailMessage(To, Subject, Body, "<html><body><p>Styled email</p></body></html>"),
            timeout.Token);

        var rawMessage = await receivingTask.WaitAsync(timeout.Token);
        using var messageStream = new MemoryStream(Encoding.UTF8.GetBytes(rawMessage));
        var receivedMessage = MimeMessage.Load(messageStream);

        Assert.Equal(Subject, receivedMessage.Subject);
        Assert.Equal(To, Assert.Single(receivedMessage.To.Mailboxes).Address);
        Assert.Equal("no-reply@medilog.test", Assert.Single(receivedMessage.From.Mailboxes).Address);
        var receivedBody = receivedMessage.TextBody;
        Assert.NotNull(receivedBody);
        Assert.Equal(Body, receivedBody.TrimEnd('\r', '\n'));
        var receivedHtmlBody = receivedMessage.HtmlBody;
        Assert.NotNull(receivedHtmlBody);
        Assert.Contains("Styled email", receivedHtmlBody, StringComparison.Ordinal);
        Assert.Equal(clock.GetUtcNow(), receivedMessage.Date);
    }

    [Fact]
    public async Task Every_message_gets_its_own_file_even_with_the_same_timestamp()
    {
        // Arrange
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 14, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(new EmailOptions
        {
            Enabled = false,
            DevMailDirectory = _sinkDirectory,
        }, clock);

        // Act
        await service.SendAsync(new EmailMessage(To, Subject, Body), CancellationToken.None);
        await service.SendAsync(new EmailMessage(To, Subject, Body), CancellationToken.None);

        // Assert
        Assert.Equal(2, Directory.GetFiles(_sinkDirectory, "*.eml").Length);
    }

    public void Dispose()
    {
        if (Directory.Exists(_sinkDirectory))
        {
            Directory.Delete(_sinkDirectory, recursive: true);
        }
    }

    private static EmailService CreateService(EmailOptions options, TimeProvider clock) =>
        new(options, clock, NullLogger<EmailService>.Instance);

    private static async Task<string> ReceiveSmtpMessageAsync(
        TcpListener listener,
        CancellationToken cancellationToken)
    {
        using var client = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true)
        {
            NewLine = "\r\n",
            AutoFlush = true,
        };

        await writer.WriteLineAsync("220 localhost ESMTP");

        string? receivedMessage = null;
        while (await reader.ReadLineAsync(cancellationToken) is { } command)
        {
            if (command.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("250-localhost");
                await writer.WriteLineAsync("250 SIZE 100000");
            }
            else if (command.StartsWith("MAIL FROM:", StringComparison.OrdinalIgnoreCase) ||
                     command.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("250 2.0.0 OK");
            }
            else if (command.Equals("DATA", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");

                var message = new StringBuilder();
                while (await reader.ReadLineAsync(cancellationToken) is { } line && line != ".")
                {
                    message.AppendLine(line.StartsWith("..", StringComparison.Ordinal) ? line[1..] : line);
                }

                receivedMessage = message.ToString();
                await writer.WriteLineAsync("250 2.0.0 queued");
            }
            else if (command.Equals("QUIT", StringComparison.OrdinalIgnoreCase))
            {
                await writer.WriteLineAsync("221 2.0.0 Bye");
                return receivedMessage ?? throw new InvalidOperationException("The SMTP message was not received.");
            }
            else
            {
                await writer.WriteLineAsync("250 2.0.0 OK");
            }
        }

        throw new IOException("The SMTP client disconnected before completing the message.");
    }

    private sealed class FixedClock : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedClock(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
