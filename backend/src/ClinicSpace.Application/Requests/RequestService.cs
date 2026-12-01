using ClinicSpace.Application.Abstractions;
using ClinicSpace.Application.Common;
using ClinicSpace.Application.Requests.Notifications;
using ClinicSpace.Domain.Common;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Domain.Users;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicSpace.Application.Requests;

public sealed partial class RequestService(
    IClinicalSpaceRequestRepository requests,
    IUserRepository users,
    ILocationRepository locations,
    IUnitOfWork unitOfWork,
    IEmailSender emailSender,
    TimeProvider timeProvider,
    IOptions<NotificationOptions> notificationOptions,
    ILogger<RequestService> logger)
{
    public async Task<RequestDetailDto> CreateAsync(CurrentUser currentUser, CreateRequestCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.Role != UserRole.Requester)
        {
            throw new ForbiddenException("Only requesters can create clinical space requests.");
        }

        var now = timeProvider.GetUtcNow();
        CreateRequestValidator.Validate(command, now);

        var building = await locations.GetBuildingAsync(command.BuildingId!.Value, cancellationToken);
        if (building is null)
        {
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["buildingId"] = ["The selected building does not exist."],
            });
        }

        var requester = await LoadActiveUserAsync(currentUser.Id, cancellationToken);

        var request = ClinicalSpaceRequest.Submit(
            requester,
            building,
            command.CostCode!,
            command.BudgetHolderName!,
            command.BudgetHolderEmail!,
            command.Start!.Value.UtcDateTime,
            command.End!.Value.UtcDateTime,
            command.SinkRequired!.Value,
            command.ClinicalCouchRequired!.Value,
            command.AdditionalRequirements,
            now.UtcDateTime);

        requests.Add(request);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        LogRequestSubmitted(logger, request.Id, currentUser.Id);
        return request.ToDetail();
    }

    public async Task<IReadOnlyList<RequestSummaryDto>> GetMineAsync(CurrentUser currentUser, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(currentUser);
        var mine = await requests.ListForRequesterAsync(currentUser.Id, cancellationToken);
        return mine.Select(r => r.ToSummary()).ToList();
    }

    /// <summary>
    /// Returns a request if the caller owns it or is an administrator. Requests belonging to
    /// other users are reported as not found so their existence is not disclosed.
    /// </summary>
    public async Task<RequestDetailDto> GetByIdAsync(CurrentUser currentUser, int id, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(currentUser);
        var request = await requests.GetByIdAsync(id, cancellationToken);

        if (request is null || (!currentUser.IsAdministrator && !request.IsOwnedBy(currentUser.Id)))
        {
            throw new NotFoundException($"Request {ClinicalSpaceRequest.FormatReference(id)} was not found.");
        }

        return request.ToDetail();
    }

    public async Task<PagedResult<RequestSummaryDto>> SearchAsync(CurrentUser currentUser, RequestSearchCriteria criteria, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(criteria);
        EnsureAdministrator(currentUser);

        var normalised = criteria.Normalise();
        var page = await requests.SearchAsync(normalised, cancellationToken);
        return new PagedResult<RequestSummaryDto>(
            page.Items.Select(r => r.ToSummary()).ToList(), page.Page, page.PageSize, page.TotalCount);
    }

    public async Task<RequestDetailDto> DecideAsync(
        CurrentUser currentUser,
        int id,
        RequestDecision decision,
        DecideRequestCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(command);
        EnsureAdministrator(currentUser);
        CreateRequestValidator.ValidateDecision(decision, command);

        var request = await requests.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Request {ClinicalSpaceRequest.FormatReference(id)} was not found.");

        var administrator = await LoadActiveUserAsync(currentUser.Id, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        try
        {
            if (decision == RequestDecision.Accept)
            {
                request.Accept(administrator, command.Comment, now);
            }
            else
            {
                request.Reject(administrator, command.Comment, now);
            }
        }
        catch (DomainException ex)
        {
            throw new ConcurrencyConflictException(ex.Message, ex);
        }

        // Throws ConcurrencyConflictException if another administrator decided it first.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        LogRequestDecided(logger, request.Id, request.Status, currentUser.Id);

        await NotifyRequesterAsync(request, cancellationToken);

        return request.ToDetail();
    }

    /// <summary>
    /// Sends the decision email after the status change is committed. A mail failure is
    /// logged but does not undo the decision: the status is the source of truth and is
    /// visible in My Requests. A production system would use an outbox table with retries.
    /// </summary>
    private async Task NotifyRequesterAsync(ClinicalSpaceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var message = RequestDecisionEmailComposer.Compose(request, notificationOptions.Value.AppBaseUrl);
            await emailSender.SendAsync(message, cancellationToken);
            LogEmailSent(logger, request.Id, request.Status);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogEmailFailed(logger, ex, request.Id);
        }
    }

    private async Task<User> LoadActiveUserAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new ForbiddenException("Your account is not active.");
        }

        return user;
    }

    private static void EnsureAdministrator(CurrentUser currentUser)
    {
        if (!currentUser.IsAdministrator)
        {
            throw new ForbiddenException("Only administrators can perform this action.");
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Request {RequestId} submitted by user {UserId}")]
    private static partial void LogRequestSubmitted(ILogger logger, int requestId, int userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Request {RequestId} {Status} by administrator {UserId}")]
    private static partial void LogRequestDecided(ILogger logger, int requestId, RequestStatus status, int userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Decision email sent for request {RequestId} ({Status})")]
    private static partial void LogEmailSent(ILogger logger, int requestId, RequestStatus status);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to send decision email for request {RequestId}")]
    private static partial void LogEmailFailed(ILogger logger, Exception exception, int requestId);
}
