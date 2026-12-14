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
    /// <param name="decisions">Only needed when the run's status is <see cref="RunStatus.AcceptOrRejectBillingInstructions" />.</param>
    public static CalculationRunState? GetState(CalculatorRunDto run, BillingDecisionsViewModel? decisions) => run.RunStatus switch
    {
        RunStatus.CalculationRunning => CalculationRunState.CalculationRunning,
        RunStatus.CalculationFailed => CalculationRunState.CalculationFailed,
        RunStatus.AwaitingClassification => CalculationRunState.AwaitingClassification,
        RunStatus.TestRunCompleted => CalculationRunState.TestRun,
        RunStatus.GenerateBillingFile => run.BillingFile is null ? CalculationRunState.ReadyToGenerate : CalculationRunState.DraftOutOfDate,
        RunStatus.BillingFileGenerating => CalculationRunState.BillingFileGenerating,
        RunStatus.BillingFileGenerationFailed => CalculationRunState.BillingFileFailed,
        RunStatus.ShareBillingFile => CalculationRunState.DraftReadyToShare,
        RunStatus.Completed => CalculationRunState.Completed,
        RunStatus.AcceptOrRejectBillingInstructions when decisions is not null => GetAcceptOrRejectState(run, decisions),
        _ => null
    };

    private static CalculationRunState GetAcceptOrRejectState(CalculatorRunDto run, BillingDecisionsViewModel decisions) => decisions switch
    {
        { Pending: > 0, Accepted: 0, Rejected: 0 } or { Organisations: 0 } => CalculationRunState.ReadyToReview,
        { Pending: > 0 } => CalculationRunState.DecisionsInProgress,
        _ when run.BillingFile is not null => CalculationRunState.NothingToBillAfterDraft,
        { Rejected: 0 } => CalculationRunState.NothingToBillAllNoAction,
        _ => CalculationRunState.NothingToBill
    };
}
