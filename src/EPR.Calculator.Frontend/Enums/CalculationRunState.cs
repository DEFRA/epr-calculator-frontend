using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.Enums;

public enum CalculationRunState
{
    CalculationRunning,
    CalculationFailed,
    AwaitingClassification,
    TestRun,
    ReadyToReview,
    DecisionsInProgress,
    ReadyToGenerate,
    BillingFileGenerating,
    BillingFileFailed,
    DraftReadyToShare,
    DraftOutOfDate,
    NothingToBill,
    NothingToBillAllNoAction,
    NothingToBillAfterDraft,
    Completed
}

public static class CalculationRunStateHelper
{
    /// <summary>
    ///     The state of a run the calculation run details page can show, or <see langword="null" /> if another page shows it.
    /// </summary>
    /// <param name="decisions">Only needed for Initial and Recalculation runs that haven't been shared.</param>
    public static CalculationRunState? GetState(CalculatorRunDto run, BillingDecisionsViewModel? decisions) => run switch
    {
        { CalculationRunStatus: CalculationRunStatus.Errored } => CalculationRunState.CalculationFailed,
        { CalculationRunStatus: CalculationRunStatus.Started } => CalculationRunState.CalculationRunning,
        { BillingFile.IsShared: true } => CalculationRunState.Completed,
        { RunClassification: RunClassification.None, CalculationRunStatus: CalculationRunStatus.Completed } => CalculationRunState.AwaitingClassification,
        { RunClassification: RunClassification.Test } => CalculationRunState.TestRun,
        { RunClassification: not (RunClassification.Initial or RunClassification.Recalculation) } => null,
        { BillingRunStatus: BillingRunStatus.Errored } => CalculationRunState.BillingFileFailed,
        { BillingRunStatus: BillingRunStatus.Started, BillingRunStartedAt: var startedAt } when startedAt < DateTime.UtcNow.AddMinutes(-60) => CalculationRunState.BillingFileFailed,
        { BillingRunStatus: BillingRunStatus.Started } => CalculationRunState.BillingFileGenerating,
        _ when decisions is null => null,
        _ when decisions.Organisations == 0 => CalculationRunState.ReadyToReview,
        _ when decisions.Pending > 0 && decisions.Accepted + decisions.Rejected == 0 => CalculationRunState.ReadyToReview,
        _ when decisions.Pending > 0 => CalculationRunState.DecisionsInProgress,
        _ when decisions.Accepted == 0 && run.BillingFile is not null => CalculationRunState.NothingToBillAfterDraft,
        _ when decisions.Accepted == 0 && decisions.Rejected == 0 => CalculationRunState.NothingToBillAllNoAction,
        _ when decisions.Accepted == 0 => CalculationRunState.NothingToBill,
        { BillingFile.IsLatest: true } => CalculationRunState.DraftReadyToShare,
        { BillingFile: not null } => CalculationRunState.DraftOutOfDate,
        _ => CalculationRunState.ReadyToGenerate
    };

    extension(CalculationRunState state)
    {
        public string Status => state switch
        {
            CalculationRunState.CalculationRunning => "Calculation running",
            CalculationRunState.CalculationFailed => "Calculation failed",
            CalculationRunState.AwaitingClassification => "Awaiting classification",
            CalculationRunState.TestRun => "Test run completed",
            CalculationRunState.ReadyToReview or CalculationRunState.DecisionsInProgress
                or CalculationRunState.NothingToBill or CalculationRunState.NothingToBillAllNoAction or CalculationRunState.NothingToBillAfterDraft => "Accept or reject billing instructions",
            CalculationRunState.ReadyToGenerate or CalculationRunState.DraftOutOfDate or CalculationRunState.BillingFileFailed => "Generate billing file",
            CalculationRunState.BillingFileGenerating => "Billing file generating",
            CalculationRunState.DraftReadyToShare => "Share billing file",
            _ => "Completed"
        };

        public string StatusTagClass => state switch
        {
            CalculationRunState.Completed => "govuk-tag govuk-tag--green",
            CalculationRunState.CalculationFailed => "govuk-tag govuk-tag--red",
            CalculationRunState.TestRun => "govuk-tag govuk-tag--grey",
            CalculationRunState.CalculationRunning or CalculationRunState.BillingFileGenerating => "govuk-tag govuk-tag--blue",
            _ => "govuk-tag govuk-tag--yellow"
        };
    }
}
