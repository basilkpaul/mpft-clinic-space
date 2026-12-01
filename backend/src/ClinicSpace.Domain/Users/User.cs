namespace ClinicSpace.Domain.Users;

/// <summary>
/// A person who can sign in. In a live environment identity would come from Microsoft Entra ID
/// and this record would be keyed on the Entra object id rather than holding a password hash.
/// </summary>
public class User
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 254;

    private User() { } // EF Core

    public User(string fullName, string email, UserRole role, DateTime createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        FullName = fullName.Trim();
        Email = email.Trim();
        NormalisedEmail = NormaliseEmail(email);
        Role = role;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public int Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;

    /// <summary>Upper-cased email used for case-insensitive, index-friendly lookups.</summary>
    public string NormalisedEmail { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public bool IsAdministrator => Role == UserRole.Administrator;

    public void SetPasswordHash(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        PasswordHash = passwordHash;
    }

    public void Deactivate() => IsActive = false;

    public static string NormaliseEmail(string email) => email.Trim().ToUpperInvariant();
}
