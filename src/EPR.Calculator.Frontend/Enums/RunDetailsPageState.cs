using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.Enums;

public enum RunDetailsPageState
{
    CalculationRunning,
    CalculationFailed,
    AwaitingClassification,
    TestRunCompleted,
    AcceptOrRejectReadyToReview,
    AcceptOrRejectInProgress,
    AcceptOrRejectNothingToBill,
    AcceptOrRejectAllNoAction,
    AcceptOrRejectNothingToBillAfterDraft,
    GenerateBillingFile,
    GenerateBillingFileDraftOutOfDate,
    BillingFileGenerating,
    BillingFileGenerationFailed,
    ShareBillingFile,
    Completed
}

public static class RunDetailsPageStateHelper
{
    /// <summary>
    ///     The state of a run the calculation run details page can show, or <see langword="null" /> if another page shows it.
    /// </summary>
    /// <param name="decisions">Only needed when the run's status is <see cref="RunStatus.AcceptOrRejectBillingInstructions" />.</param>
    public static RunDetailsPageState? GetState(CalculatorRunDto run, BillingDecisionsViewModel? decisions) => run.RunStatus switch
    {
        RunStatus.CalculationRunning => RunDetailsPageState.CalculationRunning,
        RunStatus.CalculationFailed => RunDetailsPageState.CalculationFailed,
        RunStatus.AwaitingClassification => RunDetailsPageState.AwaitingClassification,
        RunStatus.TestRunCompleted => RunDetailsPageState.TestRunCompleted,
        RunStatus.GenerateBillingFile => run.BillingFile is null ? RunDetailsPageState.GenerateBillingFile : RunDetailsPageState.GenerateBillingFileDraftOutOfDate,
        RunStatus.BillingFileGenerating => RunDetailsPageState.BillingFileGenerating,
        RunStatus.BillingFileGenerationFailed => RunDetailsPageState.BillingFileGenerationFailed,
        RunStatus.ShareBillingFile => RunDetailsPageState.ShareBillingFile,
        RunStatus.Completed => RunDetailsPageState.Completed,
        RunStatus.AcceptOrRejectBillingInstructions when decisions is not null => GetAcceptOrRejectState(run, decisions),
        _ => null
    };

    public static async Task<RunDetailsPageState?> GetState(this IEprCalculatorApiService apiService, CalculatorRunDto run)
    {
        var decisions = run.RunStatus is RunStatus.AcceptOrRejectBillingInstructions ? await apiService.GetBillingDecisions(run.RunId) : null;
        return GetState(run, decisions);
    }

    private static RunDetailsPageState GetAcceptOrRejectState(CalculatorRunDto run, BillingDecisionsViewModel decisions) => decisions switch
    {
        { Pending: > 0, Accepted: 0, Rejected: 0 } or { Organisations: 0 } => RunDetailsPageState.AcceptOrRejectReadyToReview,
        { Pending: > 0 } => RunDetailsPageState.AcceptOrRejectInProgress,
        _ when run.BillingFile is not null => RunDetailsPageState.AcceptOrRejectNothingToBillAfterDraft,
        { Rejected: 0 } => RunDetailsPageState.AcceptOrRejectAllNoAction,
        _ => RunDetailsPageState.AcceptOrRejectNothingToBill
    };
}
