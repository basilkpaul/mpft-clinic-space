using ClinicSpace.Application.Abstractions;
using ClinicSpace.Application.Common;
using ClinicSpace.Application.Requests;
using ClinicSpace.Domain.Requests;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Persistence.Repositories;

internal sealed class ClinicalSpaceRequestRepository(ClinicSpaceDbContext db) : IClinicalSpaceRequestRepository
{
    public Task<ClinicalSpaceRequest?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.ClinicalSpaceRequests
            .Include(r => r.Requester)
            .Include(r => r.DecidedBy)
            .Include(r => r.Building).ThenInclude(b => b.Site).ThenInclude(s => s.Region)
            .Include(r => r.StatusHistory).ThenInclude(h => h.ChangedBy)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ClinicalSpaceRequest>> ListForRequesterAsync(int requesterId, CancellationToken cancellationToken) =>
        await WithSummaryIncludes(db.ClinicalSpaceRequests.AsNoTracking())
            .Where(r => r.RequesterId == requesterId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<ClinicalSpaceRequest>> SearchAsync(RequestSearchCriteria criteria, CancellationToken cancellationToken)
    {
        var query = WithSummaryIncludes(db.ClinicalSpaceRequests.AsNoTracking());

        if (criteria.Status is { } status)
        {
            query = query.Where(r => r.Status == status);
        }

        if (criteria.Search is { } search)
        {
            var pattern = $"%{EscapeLike(search)}%";
            var referenceId = criteria.ReferenceId();

            // LIKE is case-insensitive with SQL Server's default (CI) collation.
            query = query.Where(r =>
                (referenceId != null && r.Id == referenceId) ||
                EF.Functions.Like(r.Requester.FullName, pattern, "\\") ||
                EF.Functions.Like(r.Requester.Email, pattern, "\\") ||
                EF.Functions.Like(r.CostCode, pattern, "\\") ||
                EF.Functions.Like(r.Building.Name, pattern, "\\") ||
                EF.Functions.Like(r.Building.Site.Name, pattern, "\\") ||
                EF.Functions.Like(r.Building.Site.Region.Name, pattern, "\\"));
        }

        var total = await query.CountAsync(cancellationToken);

        query = (criteria.SortBy, criteria.Descending) switch
        {
            (RequestSortField.Start, false) => query.OrderBy(r => r.StartUtc).ThenBy(r => r.Id),
            (RequestSortField.Start, true) => query.OrderByDescending(r => r.StartUtc).ThenByDescending(r => r.Id),
            (RequestSortField.Requester, false) => query.OrderBy(r => r.Requester.FullName).ThenBy(r => r.Id),
            (RequestSortField.Requester, true) => query.OrderByDescending(r => r.Requester.FullName).ThenByDescending(r => r.Id),
            (RequestSortField.Status, false) => query.OrderBy(r => r.Status).ThenByDescending(r => r.CreatedAtUtc),
            (RequestSortField.Status, true) => query.OrderByDescending(r => r.Status).ThenByDescending(r => r.CreatedAtUtc),
            (_, false) => query.OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id),
            _ => query.OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id),
        };

        var items = await query
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ClinicalSpaceRequest>(items, criteria.Page, criteria.PageSize, total);
    }

    public Task<bool> AnyAsync(CancellationToken cancellationToken) => db.ClinicalSpaceRequests.AnyAsync(cancellationToken);

    public void Add(ClinicalSpaceRequest request) => db.ClinicalSpaceRequests.Add(request);

    private static IQueryable<ClinicalSpaceRequest> WithSummaryIncludes(IQueryable<ClinicalSpaceRequest> query) =>
        query
            .Include(r => r.Requester)
            .Include(r => r.Building).ThenInclude(b => b.Site).ThenInclude(s => s.Region);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
             .Replace("%", "\\%", StringComparison.Ordinal)
             .Replace("_", "\\_", StringComparison.Ordinal)
             .Replace("[", "\\[", StringComparison.Ordinal);
}
