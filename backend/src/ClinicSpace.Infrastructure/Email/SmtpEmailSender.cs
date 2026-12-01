using ClinicSpace.Application.Abstractions;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ClinicSpace.Infrastructure.Email;

/// <summary>
/// Sends email over SMTP using MailKit (Microsoft recommends MailKit over System.Net.Mail.SmtpClient).
/// Locally this points at smtp4dev (a .NET global tool); in a live environment it would point at
/// the Trust relay (or be replaced by a Microsoft Graph sender).
/// </summary>
public sealed partial class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        var settings = options.Value;

        using var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
        mime.To.Add(new MailboxAddress(message.ToName, message.ToAddress));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder { TextBody = message.TextBody, HtmlBody = message.HtmlBody }.ToMessageBody();

        var security = Enum.TryParse<SecureSocketOptions>(settings.Smtp.Security, ignoreCase: true, out var parsed)
            ? parsed
            : SecureSocketOptions.Auto;

        using var client = new SmtpClient();
        await client.ConnectAsync(settings.Smtp.Host, settings.Smtp.Port, security, cancellationToken);

        if (!string.IsNullOrEmpty(settings.Smtp.Username))
        {
            await client.AuthenticateAsync(settings.Smtp.Username, settings.Smtp.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(mime, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);

        LogSent(logger, message.ToAddress, message.Subject, settings.Smtp.Host, settings.Smtp.Port);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "EMAIL (smtp) sent to {To} | Subject: {Subject} | via {Host}:{Port}")]
    private static partial void LogSent(ILogger logger, string to, string subject, string host, int port);
}
