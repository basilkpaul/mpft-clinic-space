using ClinicSpace.Application.Common;
using ClinicSpace.Application.Requests;
using ClinicSpace.UnitTests.TestDoubles;

namespace ClinicSpace.UnitTests.Application;

public class CreateRequestValidatorTests
{
    private static readonly DateTimeOffset Now = new(TestData.Now);

    internal static CreateRequestCommand Valid() => new(
        CostCode: "CC-1001",
        BudgetHolderName: "Dr Priya Shah",
        BudgetHolderEmail: "priya.shah@example.nhs.uk",
        BuildingId: 100,
        Start: Now.AddDays(1),
        End: Now.AddDays(1).AddHours(2),
        SinkRequired: true,
        ClinicalCouchRequired: false,
        AdditionalRequirements: null,
        TermsAccepted: true);

    private static IReadOnlyDictionary<string, string[]> ErrorsFor(CreateRequestCommand command) =>
        Assert.Throws<RequestValidationException>(() => CreateRequestValidator.Validate(command, Now)).Errors;

    [Fact]
    public void Valid_command_passes()
    {
        CreateRequestValidator.Validate(Valid(), Now);
    }

    [Fact]
    public void Empty_command_reports_every_required_field()
    {
        var errors = ErrorsFor(new CreateRequestCommand(null, null, null, null, null, null, null, null, null, false));

        foreach (var field in new[] { "costCode", "budgetHolderName", "budgetHolderEmail", "buildingId", "start", "end", "sinkRequired", "clinicalCouchRequired", "termsAccepted" })
        {
            Assert.True(errors.ContainsKey(field), $"Expected an error for {field}");
        }
    }

    [Theory]
    [InlineData("A")]
    [InlineData("CC 1001")]
    [InlineData("-CC1")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTU")]
    public void Invalid_cost_codes_are_rejected(string costCode)
    {
        Assert.True(ErrorsFor(Valid() with { CostCode = costCode }).ContainsKey("costCode"));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("name@localhost")]
    [InlineData("name@@example.nhs.uk")]
    [InlineData("Name <name@example.nhs.uk>")]
    public void Invalid_budget_holder_emails_are_rejected(string email)
    {
        Assert.True(ErrorsFor(Valid() with { BudgetHolderEmail = email }).ContainsKey("budgetHolderEmail"));
    }

    [Fact]
    public void Start_in_the_past_is_rejected()
    {
        var errors = ErrorsFor(Valid() with { Start = Now.AddMinutes(-1), End = Now.AddHours(1) });

        Assert.Contains("future", errors["start"][0], StringComparison.Ordinal);
    }

    [Fact]
    public void Start_more_than_a_year_ahead_is_rejected()
    {
        var errors = ErrorsFor(Valid() with { Start = Now.AddDays(400), End = Now.AddDays(400).AddHours(1) });

        Assert.True(errors.ContainsKey("start"));
    }

    [Fact]
    public void End_must_be_after_start()
    {
        var command = Valid();
        var errors = ErrorsFor(command with { End = command.Start });

        Assert.True(errors.ContainsKey("end"));
    }

    [Fact]
    public void Additional_requirements_are_length_limited()
    {
        var errors = ErrorsFor(Valid() with { AdditionalRequirements = new string('x', 1001) });

        Assert.True(errors.ContainsKey("additionalRequirements"));
    }

    [Fact]
    public void Terms_must_be_accepted()
    {
        var errors = ErrorsFor(Valid() with { TermsAccepted = false });

        Assert.Equal(new[] { "termsAccepted" }, errors.Keys.ToArray());
    }

    [Fact]
    public void Rejecting_requires_a_comment_but_accepting_does_not()
    {
        CreateRequestValidator.ValidateDecision(RequestDecision.Accept, new DecideRequestCommand(null));

        var ex = Assert.Throws<RequestValidationException>(() =>
            CreateRequestValidator.ValidateDecision(RequestDecision.Reject, new DecideRequestCommand(" ")));

        Assert.True(ex.Errors.ContainsKey("comment"));
    }
}
