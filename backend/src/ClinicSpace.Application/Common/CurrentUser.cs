using ClinicSpace.Domain.Users;

namespace ClinicSpace.Application.Common;

/// <summary>The signed-in user, built by the API from the authentication cookie's claims.</summary>
public sealed record CurrentUser(int Id, string FullName, string Email, UserRole Role)
{
    public bool IsAdministrator => Role == UserRole.Administrator;
}
