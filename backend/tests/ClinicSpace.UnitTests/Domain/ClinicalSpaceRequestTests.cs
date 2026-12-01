using ClinicSpace.Domain.Common;
using ClinicSpace.Domain.Requests;
using ClinicSpace.UnitTests.TestDoubles;

namespace ClinicSpace.UnitTests.Domain;

public class ClinicalSpaceRequestTests
{
    [Fact]
    public void Submit_creates_request_in_submitted_status_with_audit_entry()
    {
        var request = TestData.SubmittedRequest();

        Assert.Equal(RequestStatus.Submitted, request.Status);
        Assert.Equal("CC-1001", request.CostCode);
        Assert.Equal("Hearing loop", request.AdditionalRequirements);
        Assert.Equal(TestData.Now, request.TermsAcceptedAtUtc);
        Assert.Equal(TestData.Now, request.CreatedAtUtc);
        Assert.Null(request.DecidedAtUtc);

        var entry = Assert.Single(request.StatusHistory);
        Assert.Null(entry.FromStatus);
        Assert.Equal(RequestStatus.Submitted, entry.ToStatus);
    }

    [Fact]
    public void Submit_rejects_end_before_start()
    {
        var ex = Assert.Throws<DomainException>(() => ClinicalSpaceRequest.Submit(
            TestData.Requester(), TestData.Building(), "CC1", "Name", "a@b.nhs.uk",
            TestData.Now.AddDays(2), TestData.Now.AddDays(1), false, false, null, TestData.Now));

        Assert.Contains("after the start", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Submit_is_not_allowed_for_administrators()
    {
        Assert.Throws<DomainException>(() => ClinicalSpaceRequest.Submit(
            TestData.Administrator(), TestData.Building(), "CC1", "Name", "a@b.nhs.uk",
            TestData.Now.AddDays(1), TestData.Now.AddDays(2), false, false, null, TestData.Now));
    }

    [Fact]
    public void Reference_is_zero_padded()
    {
        Assert.Equal("CSR-000042", TestData.SubmittedRequest(id: 42).Reference);
    }

    [Fact]
    public void Accept_records_decision_and_changes_concurrency_token()
    {
        var request = TestData.SubmittedRequest();
        var admin = TestData.Administrator();
        var originalVersion = request.Version;
        var decidedAt = TestData.Now.AddHours(1);

        request.Accept(admin, "  Room 3 reserved ", decidedAt);

        Assert.Equal(RequestStatus.Accepted, request.Status);
        Assert.Equal(admin.Id, request.DecidedById);
        Assert.Equal(decidedAt, request.DecidedAtUtc);
        Assert.Equal(decidedAt, request.UpdatedAtUtc);
        Assert.Equal("Room 3 reserved", request.DecisionComment);
        Assert.NotEqual(originalVersion, request.Version);
        Assert.Equal(2, request.StatusHistory.Count);
        Assert.Equal(RequestStatus.Submitted, request.StatusHistory.Last().FromStatus);
    }

    [Fact]
    public void Reject_requires_a_reason()
    {
        var request = TestData.SubmittedRequest();

        Assert.Throws<DomainException>(() => request.Reject(TestData.Administrator(), "   ", TestData.Now));
        Assert.Equal(RequestStatus.Submitted, request.Status);
    }

    [Fact]
    public void Requester_cannot_decide_a_request()
    {
        var request = TestData.SubmittedRequest();

        Assert.Throws<DomainException>(() => request.Accept(TestData.Requester(2), null, TestData.Now));
    }

    [Fact]
    public void A_decided_request_cannot_be_decided_again()
    {
        var request = TestData.SubmittedRequest();
        request.Reject(TestData.Administrator(), "No couch available", TestData.Now);

        var ex = Assert.Throws<DomainException>(() => request.Accept(TestData.Administrator(101), null, TestData.Now));

        Assert.Contains("already been rejected", ex.Message, StringComparison.Ordinal);
        Assert.Equal(RequestStatus.Rejected, request.Status);
    }
}
