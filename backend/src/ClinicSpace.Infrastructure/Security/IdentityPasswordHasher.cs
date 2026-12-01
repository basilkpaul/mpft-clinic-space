using ClinicSpace.Application.Abstractions;
using ClinicSpace.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace ClinicSpace.Infrastructure.Security;

/// <summary>
/// Adapts ASP.NET Core Identity's password hasher (PBKDF2 with HMAC-SHA512, per-password
/// random salt, 100,000 iterations, versioned format) so we get a well-reviewed algorithm
/// without taking on the full Identity user store for this lightweight exercise.
/// </summary>
public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _inner = new();

    public string Hash(User user, string password) => _inner.HashPassword(user, password);

    public PasswordCheckResult Verify(User user, string hashedPassword, string providedPassword) =>
        _inner.VerifyHashedPassword(user, hashedPassword, providedPassword) switch
        {
            PasswordVerificationResult.Success => PasswordCheckResult.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheckResult.SuccessRehashNeeded,
            _ => PasswordCheckResult.Failed,
        };
}
