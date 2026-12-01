using ClinicSpace.Application.Common;
using ClinicSpace.Application.Requests;
using ClinicSpace.Application.Requests.Notifications;
using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Domain.Users;
using ClinicSpace.UnitTests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ClinicSpace.UnitTests.Application;

public class RequestServiceTests
{
    private readonly InMemoryData _data = new();
    private readonly CapturingEmailSender _email = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(TestData.Now));
    private readonly User _requester = TestData.Requester(1);
    private readonly User _otherRequester = TestData.Requester(2, "Alex Evans", "alex.evans@example.nhs.uk");
    private readonly User _admin = TestData.Administrator(100);
    private readonly Building _building;

    public RequestServiceTests()
    {
        _building = TestData.Building();
        _data.Regions.Add(_building.Site.Region);
        _data.Users.AddRange([_requester, _otherRequester, _admin]);
    }

    private RequestService CreateService() => new(
        _data, _data, _data, _data, _email, _time,
        Options.Create(new NotificationOptions { AppBaseUrl = "https://clinicspace.test/" }),
        NullLogger<RequestService>.Instance);

    private static CurrentUser AsCurrent(User user) => new(user.Id, user.FullName, user.Email, user.Role);

    private CreateRequestCommand ValidCommand() => CreateRequestValidatorTests.Valid() with { BuildingId = _building.Id };

    [Fact]
    public async Task Create_saves_a_submitted_request_owned_by_the_caller()
    {
        var result = await CreateService().CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);

        Assert.Equal(RequestStatus.Submitted, result.Status);
        Assert.Equal(_requester.Id, result.RequesterId);
        Assert.Equal("Riley Green", result.RequesterName);
        Assert.Equal("Alder House", result.Location.BuildingName);
        Assert.Equal("Staffordshire", result.Location.RegionName);
        Assert.Single(_data.Requests);
        Assert.Equal(1, _data.SaveCount);
    }

    [Fact]
    public async Task Create_rejects_unknown_building()
    {
        var ex = await Assert.ThrowsAsync<RequestValidationException>(() =>
            CreateService().CreateAsync(AsCurrent(_requester), ValidCommand() with { BuildingId = 9999 }, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("buildingId"));
        Assert.Empty(_data.Requests);
    }

    [Fact]
    public async Task Administrators_cannot_create_requests()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateService().CreateAsync(AsCurrent(_admin), ValidCommand(), CancellationToken.None));
    }

    [Fact]
    public async Task GetMine_only_returns_the_callers_requests()
    {
        var service = CreateService();
        await service.CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);
        await service.CreateAsync(AsCurrent(_otherRequester), ValidCommand(), CancellationToken.None);

        var mine = await service.GetMineAsync(AsCurrent(_requester), CancellationToken.None);

        var only = Assert.Single(mine);
        Assert.Equal("riley.green@example.nhs.uk", only.RequesterEmail);
    }

    [Fact]
    public async Task Another_requesters_request_is_reported_as_not_found()
    {
        var service = CreateService();
        var created = await service.CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.GetByIdAsync(AsCurrent(_otherRequester), created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Administrators_can_view_any_request()
    {
        var service = CreateService();
        var created = await service.CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);

        var detail = await service.GetByIdAsync(AsCurrent(_admin), created.Id, CancellationToken.None);

        Assert.Equal(created.Reference, detail.Reference);
    }

    [Fact]
    public async Task Search_is_restricted_to_administrators()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateService().SearchAsync(AsCurrent(_requester), new RequestSearchCriteria(), CancellationToken.None));
    }

    [Fact]
    public async Task Accepting_updates_status_and_emails_the_requester()
    {
        var service = CreateService();
        var created = await service.CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);

        var result = await service.DecideAsync(AsCurrent(_admin), created.Id, RequestDecision.Accept, new DecideRequestCommand("Room 3"), CancellationToken.None);

        Assert.Equal(RequestStatus.Accepted, result.Status);
        Assert.Equal("Pat Jones", result.DecidedByName);
        Assert.Equal(2, result.History.Count);

        var email = Assert.Single(_email.Sent);
        Assert.Equal("riley.green@example.nhs.uk", email.ToAddress);
        Assert.Contains("has been accepted", email.Subject, StringComparison.Ordinal);
        Assert.Contains($"https://clinicspace.test/requests/{created.Id}", email.TextBody, StringComparison.Ordinal);
        Assert.Contains("Room 3", email.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Rejecting_without_a_reason_fails_validation_and_sends_nothing()
    {
        var service = CreateService();
        var created = await service.CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            service.DecideAsync(AsCurrent(_admin), created.Id, RequestDecision.Reject, new DecideRequestCommand(null), CancellationToken.None));

        Assert.Empty(_email.Sent);
        Assert.Equal(RequestStatus.Submitted, _data.Requests[0].Status);
    }

    [Fact]
    public async Task Deciding_an_already_decided_request_is_a_conflict()
    {
        var service = CreateService();
        var created = await service.CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);
        await service.DecideAsync(AsCurrent(_admin), created.Id, RequestDecision.Reject, new DecideRequestCommand("No rooms"), CancellationToken.None);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
            service.DecideAsync(AsCurrent(_admin), created.Id, RequestDecision.Accept, new DecideRequestCommand(null), CancellationToken.None));

        Assert.Single(_email.Sent);
    }

    [Fact]
    public async Task Concurrent_update_detected_on_save_is_a_conflict_and_sends_no_email()
    {
        var service = CreateService();
        var created = await service.CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);
        _data.ThrowConcurrencyOnSave = true;

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
            service.DecideAsync(AsCurrent(_admin), created.Id, RequestDecision.Accept, new DecideRequestCommand(null), CancellationToken.None));

        Assert.Empty(_email.Sent);
    }

    [Fact]
    public async Task Email_failure_does_not_undo_the_decision()
    {
        var service = CreateService();
        var created = await service.CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);
        _email.Fail = true;

        var result = await service.DecideAsync(AsCurrent(_admin), created.Id, RequestDecision.Accept, new DecideRequestCommand(null), CancellationToken.None);

        Assert.Equal(RequestStatus.Accepted, result.Status);
    }

    [Fact]
    public async Task Requesters_cannot_decide_requests()
    {
        var service = CreateService();
        var created = await service.CreateAsync(AsCurrent(_requester), ValidCommand(), CancellationToken.None);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.DecideAsync(AsCurrent(_requester), created.Id, RequestDecision.Accept, new DecideRequestCommand(null), CancellationToken.None));
    }

    [Fact]
    public async Task Deciding_a_missing_request_is_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateService().DecideAsync(AsCurrent(_admin), 12345, RequestDecision.Accept, new DecideRequestCommand(null), CancellationToken.None));
    }
}
