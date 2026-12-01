using System.Globalization;
using System.Text;
using ClinicSpace.Application.Abstractions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicSpace.Infrastructure.Email;

/// <summary>
/// Development email "sender" that writes each message as a standards-compliant .eml file
/// (open it in Outlook, Thunderbird or any text editor) and logs a summary to the console.
/// </summary>
public sealed partial class FileEmailSender(
    IOptions<EmailOptions> options,
    IHostEnvironment environment,
    TimeProvider timeProvider,
    ILogger<FileEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var settings = options.Value;
        var directory = Path.IsPathRooted(settings.PickupDirectory)
            ? settings.PickupDirectory
            : Path.Combine(environment.ContentRootPath, settings.PickupDirectory);
        Directory.CreateDirectory(directory);

        var now = timeProvider.GetUtcNow();
        var fileName = $"{now:yyyyMMdd-HHmmss-fff}-{Slug(message.Subject)}.eml";
        var path = Path.Combine(directory, fileName);

        await File.WriteAllTextAsync(path, BuildMime(settings, message, now), new UTF8Encoding(false), cancellationToken);

        LogEmailWritten(logger, message.ToAddress, message.Subject, path, message.TextBody);
    }

    internal static string BuildMime(EmailOptions settings, EmailMessage message, DateTimeOffset now)
    {
        var boundary = $"=_clinicspace_{Guid.NewGuid():N}";
        var sb = new StringBuilder();

        sb.Append(CultureInfo.InvariantCulture, $"From: {Address(settings.FromName, settings.FromAddress)}\r\n");
        sb.Append(CultureInfo.InvariantCulture, $"To: {Address(message.ToName, message.ToAddress)}\r\n");
        sb.Append(CultureInfo.InvariantCulture, $"Subject: {EncodeHeader(message.Subject)}\r\n");
        sb.Append(CultureInfo.InvariantCulture, $"Date: {now.ToString("r", CultureInfo.InvariantCulture)}\r\n");
        sb.Append(CultureInfo.InvariantCulture, $"Message-ID: <{Guid.NewGuid():N}@clinicspace.local>\r\n");
        sb.Append("MIME-Version: 1.0\r\n");
        sb.Append(CultureInfo.InvariantCulture, $"Content-Type: multipart/alternative; boundary=\"{boundary}\"\r\n\r\n");

        AppendPart(sb, boundary, "text/plain", message.TextBody);
        AppendPart(sb, boundary, "text/html", message.HtmlBody);
        sb.Append(CultureInfo.InvariantCulture, $"--{boundary}--\r\n");

        return sb.ToString();
    }

    private static void AppendPart(StringBuilder sb, string boundary, string contentType, string body)
    {
        sb.Append(CultureInfo.InvariantCulture, $"--{boundary}\r\n");
        sb.Append(CultureInfo.InvariantCulture, $"Content-Type: {contentType}; charset=utf-8\r\n");
        sb.Append("Content-Transfer-Encoding: base64\r\n\r\n");

        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(body));
        for (var i = 0; i < encoded.Length; i += 76)
        {
            sb.Append(encoded.AsSpan(i, Math.Min(76, encoded.Length - i))).Append("\r\n");
        }

        sb.Append("\r\n");
    }

    private static string Address(string name, string address) => $"{EncodeHeader(name)} <{address}>";

    private static string EncodeHeader(string value) =>
        value.All(c => c is >= ' ' and <= '~')
            ? value
            : $"=?utf-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(value))}?=";

    private static string Slug(string value)
    {
        var chars = value.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray();
        var slug = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        return slug.Length > 60 ? slug[..60] : slug;
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "EMAIL (file mode) to {To} | Subject: {Subject} | Saved to: {Path}\n{TextBody}")]
    private static partial void LogEmailWritten(ILogger logger, string to, string subject, string path, string textBody);
}
