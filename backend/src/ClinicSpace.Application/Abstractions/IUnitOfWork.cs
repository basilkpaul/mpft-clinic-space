namespace ClinicSpace.Application.Abstractions;

public interface IUnitOfWork
{
    /// <summary>
    /// Persists pending changes. Throws <see cref="Common.ConcurrencyConflictException"/>
    /// when another user changed the same data first.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
