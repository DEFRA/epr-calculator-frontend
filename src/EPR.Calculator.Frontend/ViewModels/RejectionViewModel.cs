using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.ViewModels;

public record RejectionViewModel
{
    public required int RunId { get; init; }
    public required string RunName { get; init; }
    public required RelativeYear RelativeYear { get; init; }
    public required int OrganisationCount { get; init; }
    public string? Reason { get; init; }

    public string OrganisationCountText => OrganisationCountFormatter.Describe(OrganisationCount);

    public static RejectionViewModel Create(CalculatorRunDto run, int organisationCount, string? reason) => new()
    {
        RunId = run.RunId,
        RunName = run.RunName,
        RelativeYear = run.RelativeYear,
        OrganisationCount = organisationCount,
        Reason = reason
    };
}

public record RejectionSuccessViewModel
{
    public required int RunId { get; init; }
    public required int OrganisationCount { get; init; }

    public string OrganisationCountText => OrganisationCountFormatter.Describe(OrganisationCount);
}

// Validated by FluentValidation
public record ReasonForRejectionFormModel
{
    public required int RunId { get; init; }
    public string? Reason { get; init; }
}
