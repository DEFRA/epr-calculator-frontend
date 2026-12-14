using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.Enums;

[TestClass]
public class CalculationRunStateHelperTests
{
    private static readonly CalculatorRunDto AcceptOrRejectRun = new() { RunStatus = RunStatus.AcceptOrRejectBillingInstructions };

    [TestMethod]
    [DataRow(RunStatus.CalculationRunning, CalculationRunState.CalculationRunning)]
    [DataRow(RunStatus.CalculationFailed, CalculationRunState.CalculationFailed)]
    [DataRow(RunStatus.AwaitingClassification, CalculationRunState.AwaitingClassification)]
    [DataRow(RunStatus.TestRunCompleted, CalculationRunState.TestRun)]
    [DataRow(RunStatus.BillingFileGenerating, CalculationRunState.BillingFileGenerating)]
    [DataRow(RunStatus.BillingFileGenerationFailed, CalculationRunState.BillingFileFailed)]
    [DataRow(RunStatus.ShareBillingFile, CalculationRunState.DraftReadyToShare)]
    [DataRow(RunStatus.Completed, CalculationRunState.Completed)]
    public void GetState_FollowsTheRunStatus(RunStatus status, CalculationRunState expected) =>
        AssertState(expected, new CalculatorRunDto { RunStatus = status });

    [TestMethod]
    public void GetState_ReadyToGenerate() =>
        AssertState(CalculationRunState.ReadyToGenerate, new CalculatorRunDto { RunStatus = RunStatus.GenerateBillingFile });

    [TestMethod]
    public void GetState_DraftOutOfDate() =>
        AssertState(CalculationRunState.DraftOutOfDate, new CalculatorRunDto { RunStatus = RunStatus.GenerateBillingFile, BillingFile = new() { IsLatest = false } });

    [TestMethod]
    public void GetState_IsNull_WhenTheRunHasNoStatus() =>
        AssertState(null, new CalculatorRunDto { RunStatus = RunStatus.Unknown });

    [TestMethod]
    public void GetState_IsNull_WhenBillingDecisionsAreNeededButMissing() =>
        AssertState(null, AcceptOrRejectRun);

    [TestMethod]
    public void GetState_ReadyToReview() =>
        AssertState(CalculationRunState.ReadyToReview, AcceptOrRejectRun, Decisions(pending: 5));

    [TestMethod]
    public void GetState_ReadyToReview_WhenTheRunHasNoProducers() =>
        AssertState(CalculationRunState.ReadyToReview, AcceptOrRejectRun, Decisions());

    [TestMethod]
    [DataRow(1, 0, DisplayName = "Some accepted")]
    [DataRow(0, 1, DisplayName = "Some rejected")]
    public void GetState_DecisionsInProgress(int accepted, int rejected) =>
        AssertState(CalculationRunState.DecisionsInProgress, AcceptOrRejectRun, Decisions(pending: 5, accepted: accepted, rejected: rejected));

    [TestMethod]
    public void GetState_DecisionsInProgress_WhenAnOldDraftExists() =>
        AssertState(CalculationRunState.DecisionsInProgress, AcceptOrRejectRun with { BillingFile = new() { IsLatest = false } }, Decisions(pending: 1, accepted: 1));

    [TestMethod]
    [DataRow(0, DisplayName = "All rejected")]
    [DataRow(4, DisplayName = "Rejected and No action")]
    public void GetState_NothingToBill(int noAction) =>
        AssertState(CalculationRunState.NothingToBill, AcceptOrRejectRun, Decisions(rejected: 3, noAction: noAction));

    [TestMethod]
    public void GetState_NothingToBillAllNoAction() =>
        AssertState(CalculationRunState.NothingToBillAllNoAction, AcceptOrRejectRun, Decisions(noAction: 4));

    [TestMethod]
    public void GetState_NothingToBillAfterDraft() =>
        AssertState(CalculationRunState.NothingToBillAfterDraft, AcceptOrRejectRun with { BillingFile = new() { IsLatest = false } }, Decisions(rejected: 3));

    private static BillingDecisionsViewModel Decisions(int pending = 0, int accepted = 0, int rejected = 0, int noAction = 0) =>
        new() { Pending = pending, Accepted = accepted, Rejected = rejected, NoAction = noAction };

    private static void AssertState(CalculationRunState? expected, CalculatorRunDto run, BillingDecisionsViewModel? decisions = null) =>
        Assert.AreEqual(expected, CalculationRunStateHelper.GetState(run, decisions));
}
