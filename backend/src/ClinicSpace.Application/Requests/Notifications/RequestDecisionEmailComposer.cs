using System.Globalization;
using System.Net;
using System.Text;
using ClinicSpace.Application.Abstractions;
using ClinicSpace.Application.Common;
using ClinicSpace.Domain.Requests;

namespace ClinicSpace.Application.Requests.Notifications;

/// <summary>Builds the email sent to a requester when their request is accepted or rejected.</summary>
public static class RequestDecisionEmailComposer
{
    public static EmailMessage Compose(ClinicalSpaceRequest request, string appBaseUrl)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Status == RequestStatus.Submitted)
        {
            throw new InvalidOperationException("A decision email can only be composed for a decided request.");
        }

        var outcome = request.Status == RequestStatus.Accepted ? "accepted" : "rejected";
        var link = $"{appBaseUrl.TrimEnd('/')}/requests/{request.Id}";
        var location = $"{request.Building.Name}, {request.Building.Site.Name} ({request.Building.Site.Region.Name})";
        var when = $"{UkTime.Format(request.StartUtc)} to {UkTime.Format(request.EndUtc)}";
        var subject = $"Your clinical space request {request.Reference} has been {outcome}";

        var text = new StringBuilder()
            .AppendLine(CultureInfo.InvariantCulture, $"Dear {request.Requester.FullName},")
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"Your clinical space request {request.Reference} has been {outcome}.")
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"Location: {location}")
            .AppendLine(CultureInfo.InvariantCulture, $"When:     {when}")
            .AppendLine(CultureInfo.InvariantCulture, $"Cost code: {request.CostCode}");

        if (!string.IsNullOrWhiteSpace(request.DecisionComment))
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"Comment from {request.DecidedBy?.FullName ?? "the administrator"}: {request.DecisionComment}");
        }

        text.AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"View the request: {link}")
            .AppendLine()
            .AppendLine("MPFT Clinic Space")
            .AppendLine("This is an automated message. Please do not reply.");

        static string E(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

        var html = new StringBuilder()
            .Append("<!DOCTYPE html><html lang=\"en\"><body style=\"font-family:Arial,sans-serif;color:#212b32;\">")
            .Append("<div style=\"background:#005eb8;color:#fff;padding:12px 16px;font-weight:bold;\">MPFT Clinic Space</div>")
            .Append("<div style=\"padding:16px;\">")
            .Append(CultureInfo.InvariantCulture, $"<p>Dear {E(request.Requester.FullName)},</p>")
            .Append(CultureInfo.InvariantCulture, $"<p>Your clinical space request <strong>{E(request.Reference)}</strong> has been <strong>{outcome}</strong>.</p>")
            .Append("<table style=\"border-collapse:collapse;\">")
            .Append(CultureInfo.InvariantCulture, $"<tr><th style=\"text-align:left;padding:4px 12px 4px 0;\">Location</th><td>{E(location)}</td></tr>")
            .Append(CultureInfo.InvariantCulture, $"<tr><th style=\"text-align:left;padding:4px 12px 4px 0;\">When</th><td>{E(when)}</td></tr>")
            .Append(CultureInfo.InvariantCulture, $"<tr><th style=\"text-align:left;padding:4px 12px 4px 0;\">Cost code</th><td>{E(request.CostCode)}</td></tr>");

        if (!string.IsNullOrWhiteSpace(request.DecisionComment))
        {
            html.Append(CultureInfo.InvariantCulture, $"<tr><th style=\"text-align:left;padding:4px 12px 4px 0;\">Comment</th><td>{E(request.DecisionComment)}</td></tr>");
        }

        html.Append("</table>")
            .Append(CultureInfo.InvariantCulture, $"<p><a href=\"{E(link)}\">View your request</a></p>")
            .Append("<p style=\"color:#4c6272;font-size:13px;\">This is an automated message. Please do not reply.</p>")
            .Append("</div></body></html>");

        return new EmailMessage(request.Requester.Email, request.Requester.FullName, subject, text.ToString(), html.ToString());
    }
}
