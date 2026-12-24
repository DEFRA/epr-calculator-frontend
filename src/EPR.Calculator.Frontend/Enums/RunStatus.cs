using System.Text.Json.Serialization;

namespace EPR.Calculator.Frontend.Enums;

/// <summary>Mirrors the API's RunStatus, returned by v1/calculatorRuns and v1/calculatorRuns/{runId}; keep the values in step.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RunStatus
{
    Unknown = 0,
    CalculationRunning,
    CalculationFailed,
    AwaitingClassification,
    TestRunCompleted,
    AcceptOrRejectBillingInstructions,
    GenerateBillingFile,
    BillingFileGenerating,
    BillingFileGenerationFailed,
    ShareBillingFile,
    Completed
}

/// <summary>The Status tag on the home page and the calculation run details page, shared so the two always match.</summary>
public static class RunStatusExtensions
{
    extension(RunStatus status)
    {
        public string Label => status switch
        {
            RunStatus.CalculationRunning => "Calculation running",
            RunStatus.CalculationFailed => "Calculation failed",
            RunStatus.AwaitingClassification => "Awaiting classification",
            RunStatus.TestRunCompleted => "Test run completed",
            RunStatus.AcceptOrRejectBillingInstructions => "Accept or reject billing instructions",
            RunStatus.GenerateBillingFile or RunStatus.BillingFileGenerationFailed => "Generate billing file",
            RunStatus.BillingFileGenerating => "Billing file generating",
            RunStatus.ShareBillingFile => "Share billing file",
            RunStatus.Completed => "Completed",
            _ => ""
        };

        public bool CanChangeClassification =>
            status is not (RunStatus.CalculationRunning or RunStatus.CalculationFailed or RunStatus.BillingFileGenerating or RunStatus.Completed);

        public string TagClass => status switch
        {
            RunStatus.CalculationRunning or RunStatus.BillingFileGenerating => "govuk-tag govuk-tag--blue",
            RunStatus.CalculationFailed => "govuk-tag govuk-tag--red",
            RunStatus.TestRunCompleted or RunStatus.Completed => "govuk-tag govuk-tag--green",
            RunStatus.Unknown => "",
            _ => "govuk-tag govuk-tag--yellow"
        };
    }
}
