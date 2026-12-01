using ClinicSpace.Domain.Requests;

namespace ClinicSpace.Application.Requests;

public sealed record CreateRequestCommand(
    string? CostCode,
    string? BudgetHolderName,
    string? BudgetHolderEmail,
    int? BuildingId,
    DateTimeOffset? Start,
    DateTimeOffset? End,
    bool? SinkRequired,
    bool? ClinicalCouchRequired,
    string? AdditionalRequirements,
    bool TermsAccepted);

public enum RequestDecision
{
    Accept,
    Reject,
}

public sealed record DecideRequestCommand(string? Comment);

public sealed record LocationSummaryDto(
    int RegionId, string RegionName,
    int SiteId, string SiteName,
    int BuildingId, string BuildingName);

public sealed record RequestSummaryDto(
    int Id,
    string Reference,
    string RequesterName,
    string RequesterEmail,
    string CostCode,
    LocationSummaryDto Location,
    DateTime StartUtc,
    DateTime EndUtc,
    RequestStatus Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record StatusChangeDto(
    RequestStatus? FromStatus,
    RequestStatus ToStatus,
    string ChangedByName,
    DateTime ChangedAtUtc,
    string? Comment);

public sealed record RequestDetailDto(
    int Id,
    string Reference,
    int RequesterId,
    string RequesterName,
    string RequesterEmail,
    string CostCode,
    string BudgetHolderName,
    string BudgetHolderEmail,
    LocationSummaryDto Location,
    DateTime StartUtc,
    DateTime EndUtc,
    bool SinkRequired,
    bool ClinicalCouchRequired,
    string? AdditionalRequirements,
    DateTime TermsAcceptedAtUtc,
    RequestStatus Status,
    string? DecidedByName,
    DateTime? DecidedAtUtc,
    string? DecisionComment,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<StatusChangeDto> History);
