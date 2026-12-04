using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;

namespace StudioBench.Services.Validation;

/// <summary>
/// Canonical Stage 1 + Stage 2 project and deliverable validators and status transition rules.
/// </summary>
public static class ProjectValidators
{
    public static IReadOnlyList<FieldError> ValidateProjectRequest(CreateProjectRequest sanitized)
    {
        ArgumentNullException.ThrowIfNull(sanitized);

        var errors = new List<FieldError>();

        if (sanitized.ClientId <= 0)
        {
            errors.Add(new FieldError
            {
                Field = "clientId",
                Rule = ValidationRuleCodes.Required,
                Message = "Client selection is required."
            });
        }

        P2BValidators.ValidateRequiredLength(errors, "title", sanitized.Title, 3, 150, "Project title");
        P2BValidators.ValidateOptionalMaxLength(errors, "category", sanitized.Category, 60, "Category");

        if (!Enum.IsDefined(typeof(ProjectStatus), sanitized.Status))
        {
            errors.Add(new FieldError
            {
                Field = "status",
                Rule = ValidationRuleCodes.Range,
                Message = "Project status is invalid."
            });
        }

        if (sanitized.AgreedRate < 0m ||
            sanitized.AgreedRate > MoneyConverter.MaxItemOrRateMajor ||
            !MoneyConverter.HasValidCentPrecision(sanitized.AgreedRate))
        {
            errors.Add(new FieldError
            {
                Field = "agreedRate",
                Rule = ValidationRuleCodes.Range,
                Message = "Agreed rate must be between 0.00 and 9,999,999.99 with at most 2 decimal places."
            });
        }

        if (sanitized.MaxRevisions is < 0 or > 99)
        {
            errors.Add(new FieldError
            {
                Field = "maxRevisions",
                Rule = ValidationRuleCodes.Range,
                Message = "Max revisions must be between 0 and 99."
            });
        }

        return errors;
    }

    public static IReadOnlyList<FieldError> ValidateDeliverableTitle(string trimmedTitle)
    {
        var errors = new List<FieldError>();
        P2BValidators.ValidateRequiredLength(errors, "title", trimmedTitle, 2, 150, "Deliverable title");
        return errors;
    }

    public static bool IsTransitionAllowed(ProjectStatus from, ProjectStatus to) => (from, to) switch
    {
        (ProjectStatus.Lead, ProjectStatus.InProgress or ProjectStatus.Archived) => true,
        (ProjectStatus.InProgress, ProjectStatus.ForReview or ProjectStatus.Completed or ProjectStatus.Archived) => true,
        (ProjectStatus.ForReview, ProjectStatus.InProgress or ProjectStatus.Completed or ProjectStatus.Archived) => true,
        (ProjectStatus.Completed, ProjectStatus.InProgress or ProjectStatus.Archived) => true,
        (ProjectStatus.Archived, ProjectStatus.Lead or ProjectStatus.InProgress) => true,
        _ => false
    };
}
