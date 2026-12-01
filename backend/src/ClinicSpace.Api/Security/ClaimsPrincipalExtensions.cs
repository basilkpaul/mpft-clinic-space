using System.Globalization;
using System.Security.Claims;
using ClinicSpace.Application.Auth;
using ClinicSpace.Application.Common;
using ClinicSpace.Domain.Users;

namespace ClinicSpace.Api.Security;

public static class ClaimsPrincipalExtensions
{
    public static ClaimsPrincipal ToPrincipal(this UserProfileDto user, string authenticationScheme)
    {
        ArgumentNullException.ThrowIfNull(user);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
        };

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationScheme));
    }

    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = principal.FindFirstValue(ClaimTypes.Role);

        if (!int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var userId) ||
            !Enum.TryParse<UserRole>(role, out var userRole))
        {
            throw new ForbiddenException("Your session is not valid. Please sign in again.");
        }

        return new CurrentUser(
            userId,
            principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            userRole);
    }

    public static UserProfileDto ToProfile(this CurrentUser user) => new(user.Id, user.FullName, user.Email, user.Role);
}
