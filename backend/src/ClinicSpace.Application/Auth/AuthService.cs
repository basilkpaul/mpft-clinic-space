using ClinicSpace.Application.Abstractions;
using ClinicSpace.Application.Common;
using ClinicSpace.Domain.Users;
using Microsoft.Extensions.Logging;

namespace ClinicSpace.Application.Auth;

public sealed partial class AuthService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    ILogger<AuthService> logger)
{
    // Used to spend the same hashing effort when the email is unknown, so response
    // timing does not reveal which accounts exist.
    private static readonly User TimingDummyUser = new("dummy", "dummy@example.invalid", UserRole.Requester, DateTime.UnixEpoch);
    private string? _timingDummyHash;

    /// <summary>
    /// Checks the credentials and returns the user's profile, or null when sign-in fails.
    /// The caller must not reveal which part of the credentials was wrong.
    /// </summary>
    public async Task<UserProfileDto?> SignInAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors();
        if (string.IsNullOrWhiteSpace(command.Email))
        {
            errors.Add("email", "Enter your email address.");
        }

        if (string.IsNullOrEmpty(command.Password))
        {
            errors.Add("password", "Enter your password.");
        }

        errors.ThrowIfAny();

        var user = await users.GetByNormalisedEmailAsync(User.NormaliseEmail(command.Email!), cancellationToken);

        if (user is null || !user.IsActive)
        {
            _timingDummyHash ??= passwordHasher.Hash(TimingDummyUser, "not-a-real-password");
            passwordHasher.Verify(TimingDummyUser, _timingDummyHash, command.Password!);
            LogSignInFailed(logger);
            return null;
        }

        var result = passwordHasher.Verify(user, user.PasswordHash, command.Password!);
        if (result == PasswordCheckResult.Failed)
        {
            LogSignInFailedForUser(logger, user.Id);
            return null;
        }

        if (result == PasswordCheckResult.SuccessRehashNeeded)
        {
            user.SetPasswordHash(passwordHasher.Hash(user, command.Password!));
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        LogSignedIn(logger, user.Id, user.Role);
        return ToProfile(user);
    }

    public static UserProfileDto ToProfile(User user) => new(user.Id, user.FullName, user.Email, user.Role);

    [LoggerMessage(Level = LogLevel.Information, Message = "Sign-in failed for an unknown or inactive account")]
    private static partial void LogSignInFailed(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Sign-in failed for user {UserId}: incorrect password")]
    private static partial void LogSignInFailedForUser(ILogger logger, int userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} signed in with role {Role}")]
    private static partial void LogSignedIn(ILogger logger, int userId, UserRole role);
}
