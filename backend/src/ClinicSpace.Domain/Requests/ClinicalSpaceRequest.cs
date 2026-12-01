using ClinicSpace.Domain.Common;
using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Users;

namespace ClinicSpace.Domain.Requests;

/// <summary>
/// A request from a member of staff to use a clinical space in a building for a period of time.
/// The aggregate owns its status transitions so the rules live in one place.
/// </summary>
public class ClinicalSpaceRequest
{
    public const int CostCodeMaxLength = 20;
    public const int BudgetHolderNameMaxLength = 100;
    public const int BudgetHolderEmailMaxLength = 254;
    public const int AdditionalRequirementsMaxLength = 1000;
    public const int DecisionCommentMaxLength = 500;

    private readonly List<RequestStatusChange> _statusHistory = [];

    private ClinicalSpaceRequest() { } // EF Core

    public static ClinicalSpaceRequest Submit(
        User requester,
        Building building,
        string costCode,
        string budgetHolderName,
        string budgetHolderEmail,
        DateTime startUtc,
        DateTime endUtc,
        bool sinkRequired,
        bool clinicalCouchRequired,
        string? additionalRequirements,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(requester);
        ArgumentNullException.ThrowIfNull(building);

        if (requester.Role != UserRole.Requester)
        {
            throw new DomainException("Only requesters can submit clinical space requests.");
        }

        if (endUtc <= startUtc)
        {
            throw new DomainException("The end date and time must be after the start date and time.");
        }

        var request = new ClinicalSpaceRequest
        {
            Requester = requester,
            RequesterId = requester.Id,
            Building = building,
            BuildingId = building.Id,
            CostCode = costCode.Trim().ToUpperInvariant(),
            BudgetHolderName = budgetHolderName.Trim(),
            BudgetHolderEmail = budgetHolderEmail.Trim(),
            StartUtc = startUtc,
            EndUtc = endUtc,
            SinkRequired = sinkRequired,
            ClinicalCouchRequired = clinicalCouchRequired,
            AdditionalRequirements = string.IsNullOrWhiteSpace(additionalRequirements) ? null : additionalRequirements.Trim(),
            TermsAcceptedAtUtc = nowUtc,
            Status = RequestStatus.Submitted,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            Version = Guid.NewGuid(),
        };

        request._statusHistory.Add(new RequestStatusChange(request, null, RequestStatus.Submitted, requester, nowUtc, null));
        return request;
    }

    public int Id { get; private set; }

    /// <summary>Human friendly reference shown to users, e.g. CSR-000042.</summary>
    public string Reference => FormatReference(Id);

    public int RequesterId { get; private set; }
    public User Requester { get; private set; } = null!;

    public string CostCode { get; private set; } = string.Empty;
    public string BudgetHolderName { get; private set; } = string.Empty;
    public string BudgetHolderEmail { get; private set; } = string.Empty;

    public int BuildingId { get; private set; }
    public Building Building { get; private set; } = null!;

    public DateTime StartUtc { get; private set; }
    public DateTime EndUtc { get; private set; }

    public bool SinkRequired { get; private set; }
    public bool ClinicalCouchRequired { get; private set; }
    public string? AdditionalRequirements { get; private set; }

    /// <summary>When the requester confirmed the terms and conditions (captured at submission).</summary>
    public DateTime TermsAcceptedAtUtc { get; private set; }

    public RequestStatus Status { get; private set; }
    public int? DecidedById { get; private set; }
    public User? DecidedBy { get; private set; }
    public DateTime? DecidedAtUtc { get; private set; }
    public string? DecisionComment { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Optimistic concurrency token. Regenerated on every change so that two administrators
    /// deciding the same request at the same time cannot both succeed. The token is managed by
    /// the domain (rather than a SQL Server rowversion) so the change is explicit and testable.
    /// </summary>
    public Guid Version { get; private set; }

    public IReadOnlyCollection<RequestStatusChange> StatusHistory => _statusHistory;

    public bool IsOwnedBy(int userId) => RequesterId == userId;

    public void Accept(User administrator, string? comment, DateTime nowUtc) =>
        Decide(administrator, RequestStatus.Accepted, comment, nowUtc);

    public void Reject(User administrator, string? comment, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("A reason must be given when rejecting a request.");
        }

        Decide(administrator, RequestStatus.Rejected, comment, nowUtc);
    }

    private void Decide(User administrator, RequestStatus outcome, string? comment, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(administrator);

        if (!administrator.IsAdministrator)
        {
            throw new DomainException("Only administrators can accept or reject requests.");
        }

        if (Status != RequestStatus.Submitted)
        {
            throw new DomainException($"This request has already been {Status.ToString().ToLowerInvariant()}.");
        }

        var trimmedComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        var previous = Status;

        Status = outcome;
        DecidedBy = administrator;
        DecidedById = administrator.Id;
        DecidedAtUtc = nowUtc;
        DecisionComment = trimmedComment;
        UpdatedAtUtc = nowUtc;
        Version = Guid.NewGuid();

        _statusHistory.Add(new RequestStatusChange(this, previous, outcome, administrator, nowUtc, trimmedComment));
    }

    public static string FormatReference(int id) => $"CSR-{id:D6}";
}
