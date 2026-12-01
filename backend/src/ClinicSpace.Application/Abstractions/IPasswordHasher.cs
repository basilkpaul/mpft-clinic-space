using ClinicSpace.Domain.Users;

namespace ClinicSpace.Application.Abstractions;

public enum PasswordCheckResult
{
    Failed,
    Success,
    SuccessRehashNeeded,
}

public interface IPasswordHasher
{
    string Hash(User user, string password);
    PasswordCheckResult Verify(User user, string hashedPassword, string providedPassword);
}
