using ClinicSpace.Domain.Users;

namespace ClinicSpace.Domain.Requests;

/// <summary>
/// Append-only audit trail of status transitions for a request (who, what and when).
/// </summary>
public class RequestStatusChange
{
    public const int CommentMaxLength = ClinicalSpaceRequest.DecisionCommentMaxLength;

    private RequestStatusChange() { } // EF Core

    internal RequestStatusChange(
        ClinicalSpaceRequest request,
        RequestStatus? fromStatus,
        RequestStatus toStatus,
        User changedBy,
        DateTime changedAtUtc,
        string? comment)
    {
        Request = request;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedBy = changedBy;
        ChangedById = changedBy.Id;
        ChangedAtUtc = changedAtUtc;
        Comment = comment;
    }

    public int Id { get; private set; }
    public int RequestId { get; private set; }
    public ClinicalSpaceRequest Request { get; private set; } = null!;
    public RequestStatus? FromStatus { get; private set; }
    public RequestStatus ToStatus { get; private set; }
    public int ChangedById { get; private set; }
    public User ChangedBy { get; private set; } = null!;
    public DateTime ChangedAtUtc { get; private set; }
    public string? Comment { get; private set; }
}
