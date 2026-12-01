namespace ClinicSpace.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>"File" writes .eml files to <see cref="PickupDirectory"/> and logs them; "Smtp" sends via SMTP.</summary>
    public string Mode { get; set; } = EmailModes.File;

    public string FromAddress { get; set; } = "no-reply@clinicspace.example.nhs.uk";
    public string FromName { get; set; } = "MPFT Clinic Space";

    /// <summary>Folder for File mode. Relative paths resolve from the API's content root.</summary>
    public string PickupDirectory { get; set; } = "App_Data/emails";

    public SmtpSettings Smtp { get; set; } = new();
}

public sealed class SmtpSettings
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 2525;

    /// <summary>"None", "StartTls", "SslOnConnect" or "Auto". smtp4dev locally uses None on port 2525 (see README).</summary>
    public string Security { get; set; } = "None";

    public string? Username { get; set; }
    public string? Password { get; set; }
}

public static class EmailModes
{
    public const string File = "File";
    public const string Smtp = "Smtp";
}
