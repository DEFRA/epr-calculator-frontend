using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.Helpers;

public static class CalculationRunDetailsPage
{
    /// <summary>
    ///     The controller whose page shows this run's details, or <see langword="null" /> if the run has no details page.
    /// </summary>
    public static string? GetControllerName(CalculatorRunDto run) => run switch
    {
        { CalculationRunStatus: CalculationRunStatus.Errored } => ControllerNames.CalculationRunDetailsNew,
        { CalculationRunStatus: CalculationRunStatus.Started } => null,
        { BillingFile.IsShared: true } => ControllerNames.CompletedRun,
        { RunClassification: RunClassification.Unknown or RunClassification.None, CalculationRunStatus: CalculationRunStatus.None or CalculationRunStatus.Unknown } => null,
        { RunClassification: RunClassification.Unknown or RunClassification.None } => ControllerNames.CalculationRunDetailsNew,
        { BillingRunStatus: BillingRunStatus.None } => ControllerNames.ClassifyRunConfirmation,
        _ => ControllerNames.CalculationRunOverview
    };
}
