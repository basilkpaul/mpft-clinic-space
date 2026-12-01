using ClinicSpace.Domain.Requests;

namespace ClinicSpace.Application.Requests;

internal static class RequestMappings
{
    public static LocationSummaryDto ToLocation(this ClinicalSpaceRequest r) => new(
        r.Building.Site.Region.Id, r.Building.Site.Region.Name,
        r.Building.Site.Id, r.Building.Site.Name,
        r.Building.Id, r.Building.Name);

    public static RequestSummaryDto ToSummary(this ClinicalSpaceRequest r) => new(
        r.Id,
        r.Reference,
        r.Requester.FullName,
        r.Requester.Email,
        r.CostCode,
        r.ToLocation(),
        r.StartUtc,
        r.EndUtc,
        r.Status,
        r.CreatedAtUtc,
        r.UpdatedAtUtc);

    public static RequestDetailDto ToDetail(this ClinicalSpaceRequest r) => new(
        r.Id,
        r.Reference,
        r.RequesterId,
        r.Requester.FullName,
        r.Requester.Email,
        r.CostCode,
        r.BudgetHolderName,
        r.BudgetHolderEmail,
        r.ToLocation(),
        r.StartUtc,
        r.EndUtc,
        r.SinkRequired,
        r.ClinicalCouchRequired,
        r.AdditionalRequirements,
        r.TermsAcceptedAtUtc,
        r.Status,
        r.DecidedBy?.FullName,
        r.DecidedAtUtc,
        r.DecisionComment,
        r.CreatedAtUtc,
        r.UpdatedAtUtc,
        r.StatusHistory
            .OrderBy(h => h.ChangedAtUtc)
            .ThenBy(h => h.Id)
            .Select(h => new StatusChangeDto(h.FromStatus, h.ToStatus, h.ChangedBy.FullName, h.ChangedAtUtc, h.Comment))
            .ToList());
}
