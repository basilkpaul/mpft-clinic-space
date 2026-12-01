using System.Text.RegularExpressions;
using ClinicSpace.Application.Common;
using ClinicSpace.Domain.Requests;

namespace ClinicSpace.Application.Requests;

/// <summary>
/// Server-side validation for new requests. The React client applies the same rules for a
/// better experience, but the API is the source of truth and never trusts the client.
/// </summary>
internal static partial class CreateRequestValidator
{
    /// <summary>How far ahead a booking may be requested.</summary>
    public static readonly TimeSpan MaxBookingHorizon = TimeSpan.FromDays(366);

    // Assumption: Trust cost codes are short alphanumeric codes, optionally hyphenated.
    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9-]{1,18}[A-Za-z0-9]$")]
    private static partial Regex CostCodePattern();

    public static void Validate(CreateRequestCommand command, DateTimeOffset now)
    {
        var errors = new ValidationErrors();

        if (string.IsNullOrWhiteSpace(command.CostCode))
        {
            errors.Add("costCode", "Enter a cost code.");
        }
        else if (!CostCodePattern().IsMatch(command.CostCode.Trim()))
        {
            errors.Add("costCode", "Cost code must be 3 to 20 letters, numbers or hyphens.");
        }

        if (string.IsNullOrWhiteSpace(command.BudgetHolderName))
        {
            errors.Add("budgetHolderName", "Enter the budget holder's name.");
        }
        else if (command.BudgetHolderName.Trim().Length > ClinicalSpaceRequest.BudgetHolderNameMaxLength)
        {
            errors.Add("budgetHolderName", $"Budget holder name must be {ClinicalSpaceRequest.BudgetHolderNameMaxLength} characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(command.BudgetHolderEmail))
        {
            errors.Add("budgetHolderEmail", "Enter the budget holder's email address.");
        }
        else if (!ValidationErrors.IsValidEmail(command.BudgetHolderEmail))
        {
            errors.Add("budgetHolderEmail", "Enter a valid email address, like name@example.nhs.uk.");
        }

        if (command.BuildingId is null or <= 0)
        {
            errors.Add("buildingId", "Select a region, site and building.");
        }

        if (command.Start is null)
        {
            errors.Add("start", "Enter a start date and time.");
        }
        else if (command.Start.Value <= now)
        {
            errors.Add("start", "Start date and time must be in the future.");
        }
        else if (command.Start.Value > now.Add(MaxBookingHorizon))
        {
            errors.Add("start", "Start date and time must be within the next 12 months.");
        }

        if (command.End is null)
        {
            errors.Add("end", "Enter an end date and time.");
        }
        else if (command.Start is not null && command.End.Value <= command.Start.Value)
        {
            errors.Add("end", "End date and time must be after the start date and time.");
        }

        if (command.SinkRequired is null)
        {
            errors.Add("sinkRequired", "Select whether a sink is required.");
        }

        if (command.ClinicalCouchRequired is null)
        {
            errors.Add("clinicalCouchRequired", "Select whether a clinical couch is required.");
        }

        if (command.AdditionalRequirements is { Length: > ClinicalSpaceRequest.AdditionalRequirementsMaxLength })
        {
            errors.Add("additionalRequirements", $"Additional requirements must be {ClinicalSpaceRequest.AdditionalRequirementsMaxLength} characters or fewer.");
        }

        if (!command.TermsAccepted)
        {
            errors.Add("termsAccepted", "You must accept the terms and conditions to submit a request.");
        }

        errors.ThrowIfAny();
    }

    public static void ValidateDecision(RequestDecision decision, DecideRequestCommand command)
    {
        var errors = new ValidationErrors();

        if (decision == RequestDecision.Reject && string.IsNullOrWhiteSpace(command.Comment))
        {
            errors.Add("comment", "Enter a reason for rejecting the request.");
        }

        if (command.Comment is { Length: > ClinicalSpaceRequest.DecisionCommentMaxLength })
        {
            errors.Add("comment", $"Comment must be {ClinicalSpaceRequest.DecisionCommentMaxLength} characters or fewer.");
        }

        errors.ThrowIfAny();
    }
}
