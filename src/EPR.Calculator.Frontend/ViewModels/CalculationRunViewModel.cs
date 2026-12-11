using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.ViewModels;

public record CalculationRunViewModel
{
    public required CalculatorRunDto Run { get; init; }
    private bool IsShared => Run.BillingFile?.IsShared ?? false;
    private bool IsErrored => Run.CalculationRunStatus is CalculationRunStatus.Errored;
    private bool IsRunning => Run.CalculationRunStatus is CalculationRunStatus.None or CalculationRunStatus.Started;
    private bool IsAwaitingClassification => Run is { RunClassification: RunClassification.None, CalculationRunStatus: CalculationRunStatus.Completed };

    public bool HasTag => !string.IsNullOrWhiteSpace(TagStyle);
    public bool HasLink => !string.IsNullOrWhiteSpace(RunDetailLink);

    public string TagStyle
    {
        get
        {
            if (IsErrored)
                return "govuk-tag govuk-tag--red";

            if (IsRunning)
                return "govuk-tag govuk-tag--green";

            if (IsShared)
                return "govuk-tag govuk-tag--purple";

            return Run.RunClassification switch
            {
                RunClassification.Initial or RunClassification.Recalculation => "govuk-tag govuk-tag--purple",
                RunClassification.Test => "govuk-tag govuk-tag--yellow",
                RunClassification.None when Run.CalculationRunStatus is CalculationRunStatus.Completed => "govuk-tag",
                _ => ""
            };
        }
    }

    public string RunDetailLink =>
        IsRunning || IsErrored || IsShared || IsAwaitingClassification || CalculationRunDetailsPage.GetControllerName(Run) is not null
            ? string.Format(ActionNames.CalculationRunDetails, Run.RunId)
            : "";
}
