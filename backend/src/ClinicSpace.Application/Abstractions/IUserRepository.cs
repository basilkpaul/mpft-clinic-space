using ClinicSpace.Domain.Users;

namespace ClinicSpace.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<User?> GetByNormalisedEmailAsync(string normalisedEmail, CancellationToken cancellationToken);
    Task<bool> AnyAsync(CancellationToken cancellationToken);
    void Add(User user);
}
