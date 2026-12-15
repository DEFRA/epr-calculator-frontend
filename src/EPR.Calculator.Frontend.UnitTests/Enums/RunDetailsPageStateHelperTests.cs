using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.Enums;

[TestClass]
public class RunDetailsPageStateHelperTests
{
    private static readonly CalculatorRunDto AcceptOrRejectRun = new() { RunStatus = RunStatus.AcceptOrRejectBillingInstructions };

    [TestMethod]
    [DataRow(RunStatus.CalculationRunning, RunDetailsPageState.CalculationRunning)]
    [DataRow(RunStatus.CalculationFailed, RunDetailsPageState.CalculationFailed)]
    [DataRow(RunStatus.AwaitingClassification, RunDetailsPageState.AwaitingClassification)]
    [DataRow(RunStatus.TestRunCompleted, RunDetailsPageState.TestRunCompleted)]
    [DataRow(RunStatus.BillingFileGenerating, RunDetailsPageState.BillingFileGenerating)]
    [DataRow(RunStatus.BillingFileGenerationFailed, RunDetailsPageState.BillingFileGenerationFailed)]
    [DataRow(RunStatus.ShareBillingFile, RunDetailsPageState.ShareBillingFile)]
    [DataRow(RunStatus.Completed, RunDetailsPageState.Completed)]
    public void GetState_FollowsTheRunStatus(RunStatus status, RunDetailsPageState expected) =>
        AssertState(expected, new CalculatorRunDto { RunStatus = status });

    [TestMethod]
    public void GetState_GenerateBillingFile() =>
        AssertState(RunDetailsPageState.GenerateBillingFile, new CalculatorRunDto { RunStatus = RunStatus.GenerateBillingFile });

    [TestMethod]
    public void GetState_GenerateBillingFileDraftOutOfDate() =>
        AssertState(RunDetailsPageState.GenerateBillingFileDraftOutOfDate, new CalculatorRunDto { RunStatus = RunStatus.GenerateBillingFile, BillingFile = new() { IsLatest = false } });

    [TestMethod]
    public void GetState_IsNull_WhenTheRunHasNoStatus() =>
        AssertState(null, new CalculatorRunDto { RunStatus = RunStatus.Unknown });

    [TestMethod]
    public void GetState_IsNull_WhenBillingDecisionsAreNeededButMissing() =>
        AssertState(null, AcceptOrRejectRun);

    [TestMethod]
    public void GetState_AcceptOrRejectReadyToReview() =>
        AssertState(RunDetailsPageState.AcceptOrRejectReadyToReview, AcceptOrRejectRun, Decisions(pending: 5));

    [TestMethod]
    public void GetState_AcceptOrRejectReadyToReview_WhenTheRunHasNoProducers() =>
        AssertState(RunDetailsPageState.AcceptOrRejectReadyToReview, AcceptOrRejectRun, Decisions());

    [TestMethod]
    [DataRow(1, 0, DisplayName = "Some accepted")]
    [DataRow(0, 1, DisplayName = "Some rejected")]
    public void GetState_AcceptOrRejectInProgress(int accepted, int rejected) =>
        AssertState(RunDetailsPageState.AcceptOrRejectInProgress, AcceptOrRejectRun, Decisions(pending: 5, accepted: accepted, rejected: rejected));

    [TestMethod]
    public void GetState_AcceptOrRejectInProgress_WhenAnOldDraftExists() =>
        AssertState(RunDetailsPageState.AcceptOrRejectInProgress, AcceptOrRejectRun with { BillingFile = new() { IsLatest = false } }, Decisions(pending: 1, accepted: 1));

    [TestMethod]
    [DataRow(0, DisplayName = "All rejected")]
    [DataRow(4, DisplayName = "Rejected and No action")]
    public void GetState_AcceptOrRejectNothingToBill(int noAction) =>
        AssertState(RunDetailsPageState.AcceptOrRejectNothingToBill, AcceptOrRejectRun, Decisions(rejected: 3, noAction: noAction));

    [TestMethod]
    public void GetState_AcceptOrRejectAllNoAction() =>
        AssertState(RunDetailsPageState.AcceptOrRejectAllNoAction, AcceptOrRejectRun, Decisions(noAction: 4));

    [TestMethod]
    public void GetState_AcceptOrRejectNothingToBillAfterDraft() =>
        AssertState(RunDetailsPageState.AcceptOrRejectNothingToBillAfterDraft, AcceptOrRejectRun with { BillingFile = new() { IsLatest = false } }, Decisions(rejected: 3));

    private static BillingDecisionsViewModel Decisions(int pending = 0, int accepted = 0, int rejected = 0, int noAction = 0) =>
        new() { Pending = pending, Accepted = accepted, Rejected = rejected, NoAction = noAction };

    private static void AssertState(RunDetailsPageState? expected, CalculatorRunDto run, BillingDecisionsViewModel? decisions = null) =>
        Assert.AreEqual(expected, RunDetailsPageStateHelper.GetState(run, decisions));
}
