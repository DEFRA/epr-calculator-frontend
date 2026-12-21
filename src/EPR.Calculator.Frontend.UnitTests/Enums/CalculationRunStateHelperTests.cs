using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.Enums;

[TestClass]
public class CalculationRunStateHelperTests
{
    private static readonly CalculatorRunDto InitialRun = new()
    {
        CalculationRunStatus = CalculationRunStatus.Completed,
        RunClassification = RunClassification.Initial
    };

    [TestMethod]
    public void GetState_CalculationRunning() =>
        AssertState(CalculationRunState.CalculationRunning, new CalculatorRunDto { CalculationRunStatus = CalculationRunStatus.Started });

    [TestMethod]
    public void GetState_AwaitingClassification() =>
        AssertState(CalculationRunState.AwaitingClassification, InitialRun with { RunClassification = RunClassification.None });

    [TestMethod]
    public void GetState_TestRun() =>
        AssertState(CalculationRunState.TestRun, InitialRun with { RunClassification = RunClassification.Test });

    [TestMethod]
    public void GetState_ReadyToReview() =>
        AssertState(CalculationRunState.ReadyToReview, InitialRun, Decisions(pending: 5));

    [TestMethod]
    [DataRow(1, 0, DisplayName = "Some accepted")]
    [DataRow(0, 1, DisplayName = "Some rejected")]
    public void GetState_DecisionsInProgress(int accepted, int rejected) =>
        AssertState(CalculationRunState.DecisionsInProgress, InitialRun, Decisions(pending: 5, accepted: accepted, rejected: rejected));

    [TestMethod]
    public void GetState_DecisionsInProgress_WhenAnOldDraftExists() =>
        AssertState(CalculationRunState.DecisionsInProgress, InitialRun with { BillingFile = new() { IsLatest = false } }, Decisions(pending: 1, accepted: 1));

    [TestMethod]
    public void GetState_ReadyToGenerate() =>
        AssertState(CalculationRunState.ReadyToGenerate, InitialRun with { RunClassification = RunClassification.Recalculation }, Decisions(accepted: 1));

    [TestMethod]
    public void GetState_BillingFileGenerating() =>
        AssertState(CalculationRunState.BillingFileGenerating, InitialRun with { BillingRunStatus = BillingRunStatus.Started });

    [TestMethod]
    public void GetState_BillingFileFailed() =>
        AssertState(CalculationRunState.BillingFileFailed, InitialRun with { BillingRunStatus = BillingRunStatus.Errored });

    [TestMethod]
    public void GetState_BillingFileFailed_WhenUpdatingTheDraftFailed() =>
        AssertState(CalculationRunState.BillingFileFailed, InitialRun with { BillingRunStatus = BillingRunStatus.Errored, BillingFile = new() { IsLatest = false } });

    [TestMethod]
    [DataRow(59, CalculationRunState.BillingFileGenerating)]
    [DataRow(61, CalculationRunState.BillingFileFailed)]
    public void GetState_TreatsGeneratingForOverAnHourAsFailed(int minutesAgo, CalculationRunState expected) =>
        AssertState(expected, InitialRun with { BillingRunStatus = BillingRunStatus.Started, BillingRunStartedAt = DateTime.UtcNow.AddMinutes(-minutesAgo) });

    [TestMethod]
    public void GetState_DraftReadyToShare() =>
        AssertState(CalculationRunState.DraftReadyToShare, InitialRun with { BillingFile = new() { IsLatest = true } }, Decisions(accepted: 1));

    [TestMethod]
    public void GetState_DraftOutOfDate() =>
        AssertState(CalculationRunState.DraftOutOfDate, InitialRun with { BillingFile = new() { IsLatest = false } }, Decisions(accepted: 1));

    [TestMethod]
    public void GetState_Completed() =>
        AssertState(CalculationRunState.Completed, InitialRun with { BillingFile = new() { IsShared = true } });

    [TestMethod]
    public void GetState_CalculationFailed() =>
        AssertState(CalculationRunState.CalculationFailed, InitialRun with { CalculationRunStatus = CalculationRunStatus.Errored }, Decisions(accepted: 1));

    [TestMethod]
    public void GetState_ReadyToReview_WhenTheRunHasNoProducers() =>
        AssertState(CalculationRunState.ReadyToReview, InitialRun, Decisions());

    [TestMethod]
    [DataRow(0, DisplayName = "All rejected")]
    [DataRow(4, DisplayName = "Rejected and No action")]
    public void GetState_NothingToBill(int noAction) =>
        AssertState(CalculationRunState.NothingToBill, InitialRun, Decisions(rejected: 3, noAction: noAction));

    [TestMethod]
    public void GetState_NothingToBillAllNoAction() =>
        AssertState(CalculationRunState.NothingToBillAllNoAction, InitialRun, Decisions(noAction: 4));

    [TestMethod]
    public void GetState_NothingToBillAfterDraft() =>
        AssertState(CalculationRunState.NothingToBillAfterDraft, InitialRun with { BillingFile = new() { IsLatest = false } }, Decisions(rejected: 3));

    [TestMethod]
    [DataRow(CalculationRunState.CalculationRunning, "Calculation running", "govuk-tag govuk-tag--blue")]
    [DataRow(CalculationRunState.CalculationFailed, "Calculation failed", "govuk-tag govuk-tag--red")]
    [DataRow(CalculationRunState.TestRun, "Test run completed", "govuk-tag govuk-tag--grey")]
    [DataRow(CalculationRunState.DecisionsInProgress, "Accept or reject billing instructions", "govuk-tag govuk-tag--yellow")]
    [DataRow(CalculationRunState.DraftOutOfDate, "Generate billing file", "govuk-tag govuk-tag--yellow")]
    [DataRow(CalculationRunState.Completed, "Completed", "govuk-tag govuk-tag--green")]
    public void Status_ShowsTheLabelAndColourForTheState(CalculationRunState state, string status, string tagClass)
    {
        Assert.AreEqual(status, state.Status);
        Assert.AreEqual(tagClass, state.StatusTagClass);
    }

    private static BillingDecisionsViewModel Decisions(int pending = 0, int accepted = 0, int rejected = 0, int noAction = 0) =>
        new() { Pending = pending, Accepted = accepted, Rejected = rejected, NoAction = noAction };

    private static void AssertState(CalculationRunState? expected, CalculatorRunDto run, BillingDecisionsViewModel? decisions = null) =>
        Assert.AreEqual(expected, CalculationRunStateHelper.GetState(run, decisions));
}
