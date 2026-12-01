namespace ClinicSpace.Application.Requests.Notifications;

public sealed class NotificationOptions
{
    public const string SectionName = "Notifications";

    /// <summary>Public URL of the web front end, used to build links in emails.</summary>
    public string AppBaseUrl { get; set; } = "http://localhost:5173";
}
