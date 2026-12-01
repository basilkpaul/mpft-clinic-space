using ClinicSpace.Application.Abstractions;
using ClinicSpace.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Persistence;

internal sealed class UnitOfWork(ClinicSpaceDbContext db) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(
                "This request was updated by someone else. Refresh the page to see the latest status.", ex);
        }
    }
}
