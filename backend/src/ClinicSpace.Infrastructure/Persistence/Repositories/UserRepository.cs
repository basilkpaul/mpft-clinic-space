using ClinicSpace.Application.Abstractions;
using ClinicSpace.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(ClinicSpaceDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByNormalisedEmailAsync(string normalisedEmail, CancellationToken cancellationToken) =>
        db.Users.FirstOrDefaultAsync(u => u.NormalisedEmail == normalisedEmail, cancellationToken);

    public Task<bool> AnyAsync(CancellationToken cancellationToken) => db.Users.AnyAsync(cancellationToken);

    public void Add(User user) => db.Users.Add(user);
}
