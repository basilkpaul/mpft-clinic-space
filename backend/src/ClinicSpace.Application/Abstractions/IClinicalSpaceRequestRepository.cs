using ClinicSpace.Application.Common;
using ClinicSpace.Application.Requests;
using ClinicSpace.Domain.Requests;

namespace ClinicSpace.Application.Abstractions;

public interface IClinicalSpaceRequestRepository
{
    /// <summary>
    /// Returns a request with requester, location hierarchy, decision maker and status
    /// history loaded, or null when it does not exist.
    /// </summary>
    Task<ClinicalSpaceRequest?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Requests created by the given user, newest first.</summary>
    Task<IReadOnlyList<ClinicalSpaceRequest>> ListForRequesterAsync(int requesterId, CancellationToken cancellationToken);

    /// <summary>Filtered, sorted and paged list of all requests (administrator view).</summary>
    Task<PagedResult<ClinicalSpaceRequest>> SearchAsync(RequestSearchCriteria criteria, CancellationToken cancellationToken);

    Task<bool> AnyAsync(CancellationToken cancellationToken);

    void Add(ClinicalSpaceRequest request);
}
