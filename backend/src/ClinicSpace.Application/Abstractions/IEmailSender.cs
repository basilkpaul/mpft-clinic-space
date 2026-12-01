namespace ClinicSpace.Application.Abstractions;

public sealed record EmailMessage(
    string ToAddress,
    string ToName,
    string Subject,
    string TextBody,
    string HtmlBody);

/// <summary>
/// Sends email. Implementations: SMTP (e.g. smtp4dev / Trust relay) or a development
/// "file drop" that writes .eml files and logs them. Selected by configuration.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
