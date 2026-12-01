using ClinicSpace.Domain.Users;

namespace ClinicSpace.Api.Security;

public static class AuthPolicies
{
    public const string AdministratorOnly = nameof(AdministratorOnly);
    public const string RequesterOnly = nameof(RequesterOnly);
    public const string LoginRateLimit = "login";

    public static readonly string AdministratorRole = UserRole.Administrator.ToString();
    public static readonly string RequesterRole = UserRole.Requester.ToString();
}
