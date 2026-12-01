using ClinicSpace.Application.Requests;
using ClinicSpace.Application.Requests.Notifications;
using ClinicSpace.Application.Seeding;
using ClinicSpace.UnitTests.TestDoubles;

namespace ClinicSpace.UnitTests.Application;

public class RequestSearchCriteriaTests
{
    [Theory]
    [InlineData("CSR-000012", 12)]
    [InlineData("csr-7", 7)]
    [InlineData("15", 15)]
    [InlineData("Alder", null)]
    [InlineData("CSR-0", null)]
    public void Reference_style_search_text_is_recognised(string search, int? expected)
    {
        Assert.Equal(expected, new RequestSearchCriteria { Search = search }.Normalise().ReferenceId());
    }

    [Fact]
    public void Paging_values_are_clamped()
    {
        var criteria = new RequestSearchCriteria { Page = -3, PageSize = 5000, Search = "   " }.Normalise();

        Assert.Equal(1, criteria.Page);
        Assert.Equal(RequestSearchCriteria.MaxPageSize, criteria.PageSize);
        Assert.Null(criteria.Search);
    }
}

public class RequestDecisionEmailComposerTests
{
    [Fact]
    public void Rejection_email_includes_reason_and_html_encodes_user_content()
    {
        var requester = TestData.Requester(1, "Riley <Green>");
        var request = TestData.SubmittedRequest(requester);
        request.Reject(TestData.Administrator(), "Closed for <maintenance>", TestData.Now);

        var email = RequestDecisionEmailComposer.Compose(request, "https://app.test");

        Assert.Equal("Your clinical space request CSR-000042 has been rejected", email.Subject);
        Assert.Contains("Closed for <maintenance>", email.TextBody, StringComparison.Ordinal);
        Assert.Contains("Closed for &lt;maintenance&gt;", email.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("<Green>", email.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("Alder House, Stafford Community Health Hub (Staffordshire)", email.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Times_are_shown_in_uk_local_time()
    {
        // 1 July is in British Summer Time (UTC+1).
        var request = ClinicSpace.Domain.Requests.ClinicalSpaceRequest.Submit(
            TestData.Requester(), TestData.Building(), "CC1", "Name", "a@b.nhs.uk",
            new DateTime(2027, 7, 1, 8, 0, 0, DateTimeKind.Utc), new DateTime(2027, 7, 1, 9, 0, 0, DateTimeKind.Utc),
            false, false, null, TestData.Now).WithId(1);
        request.Accept(TestData.Administrator(), null, TestData.Now);

        var email = RequestDecisionEmailComposer.Compose(request, "https://app.test");

        Assert.Contains("Thu 1 Jul 2027, 09:00 to Thu 1 Jul 2027, 10:00", email.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Cannot_compose_for_a_pending_request()
    {
        Assert.Throws<InvalidOperationException>(() => RequestDecisionEmailComposer.Compose(TestData.SubmittedRequest(), "https://app.test"));
    }
}

public class DataSeederTests
{
    [Fact]
    public void Location_rows_are_grouped_into_a_hierarchy_without_duplicates()
    {
        var rows = new[]
        {
            new DataSeeder.LocationRow("Staffordshire", "Stafford Hub", "Alder House"),
            new DataSeeder.LocationRow("Staffordshire", "Stafford Hub", "Birch House"),
            new DataSeeder.LocationRow("staffordshire", "Cannock Campus", "Cedar House"),
            new DataSeeder.LocationRow("Shropshire", "Oswestry Clinic", "Beech House"),
            new DataSeeder.LocationRow("Shropshire", "Oswestry Clinic", "Beech House"),
        };

        var regions = DataSeeder.BuildHierarchy(rows);

        Assert.Equal(2, regions.Count);
        var staffordshire = regions.Single(r => r.Name == "Staffordshire");
        Assert.Equal(2, staffordshire.Sites.Count);
        Assert.Equal(2, staffordshire.Sites.Single(s => s.Name == "Stafford Hub").Buildings.Count);
        Assert.Single(regions.Single(r => r.Name == "Shropshire").Sites.Single().Buildings);
    }
}
