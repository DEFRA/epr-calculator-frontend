using System.Text.Json.Serialization;

namespace EPR.Calculator.Frontend.Enums;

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
