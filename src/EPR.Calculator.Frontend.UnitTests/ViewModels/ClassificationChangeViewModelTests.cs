using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.ViewModels;

[TestClass]
public class ClassificationChangeViewModelTests
{
    [TestMethod]
    [DataRow(RunClassification.Initial, RunDetailsPageState.ShareBillingFile, BillingReset.DraftBillingFile)]
    [DataRow(RunClassification.Recalculation, RunDetailsPageState.ShareBillingFile, BillingReset.DraftBillingFile)]
    [DataRow(RunClassification.Initial, RunDetailsPageState.AcceptOrRejectReadyToReview, BillingReset.None)]
    [DataRow(RunClassification.Recalculation, RunDetailsPageState.AcceptOrRejectInProgress, BillingReset.BillingDecisions)]
    [DataRow(RunClassification.Initial, RunDetailsPageState.AcceptOrRejectNothingToBill, BillingReset.BillingDecisions)]
    [DataRow(RunClassification.Initial, RunDetailsPageState.AcceptOrRejectAllNoAction, BillingReset.BillingDecisions)]
    [DataRow(RunClassification.Initial, RunDetailsPageState.AcceptOrRejectNothingToBillAfterDraft, BillingReset.BillingDecisions)]
    [DataRow(RunClassification.Initial, RunDetailsPageState.GenerateBillingFile, BillingReset.BillingDecisions)]
    [DataRow(RunClassification.Initial, RunDetailsPageState.GenerateBillingFileDraftOutOfDate, BillingReset.BillingDecisions)]
    [DataRow(RunClassification.Initial, RunDetailsPageState.BillingFileGenerationFailed, BillingReset.BillingDecisions)]
    [DataRow(RunClassification.Test, RunDetailsPageState.TestRunCompleted, BillingReset.None)]
    [DataRow(RunClassification.None, RunDetailsPageState.AwaitingClassification, BillingReset.None)]
    public void GetBillingReset_DependsOnTheClassificationAndBillingState(RunClassification classification, RunDetailsPageState state, BillingReset expected)
    {
        var run = new CalculatorRunDto { RunClassification = classification };

        Assert.AreEqual(expected, ClassificationChangeViewModel.GetBillingReset(run, state));
    }

    [TestMethod]
    public void GetBillingReset_WithoutAState_ResetsNothing()
    {
        var run = new CalculatorRunDto { RunClassification = RunClassification.Initial };

        Assert.AreEqual(BillingReset.None, ClassificationChangeViewModel.GetBillingReset(run, null));
    }
}
