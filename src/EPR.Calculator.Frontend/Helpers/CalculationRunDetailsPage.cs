using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.Helpers;

public static class CalculationRunDetailsPage
{
    /// <summary>
    ///     The old page that still shows this run's details, or <see langword="null" /> if there isn't one.
    /// </summary>
    public static string? GetControllerName(CalculatorRunDto run) => run switch
    {
        { CalculationRunStatus: CalculationRunStatus.Errored or CalculationRunStatus.Started } => null,
        { BillingFile.IsShared: true } => null,
        { RunClassification: RunClassification.Unknown or RunClassification.None } => null,
        { BillingRunStatus: BillingRunStatus.None } => ControllerNames.ClassifyRunConfirmation,
        _ => ControllerNames.CalculationRunOverview
    };
}
