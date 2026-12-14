using EPR.Calculator.Frontend.Enums;

namespace EPR.Calculator.Frontend.UnitTests.Enums;

[TestClass]
public class RunStatusTests
{
    [TestMethod]
    [DataRow(RunStatus.CalculationRunning, "Calculation running", "govuk-tag govuk-tag--blue")]
    [DataRow(RunStatus.CalculationFailed, "Calculation failed", "govuk-tag govuk-tag--red")]
    [DataRow(RunStatus.AwaitingClassification, "Awaiting classification", "govuk-tag govuk-tag--yellow")]
    [DataRow(RunStatus.TestRunCompleted, "Test run completed", "govuk-tag govuk-tag--green")]
    [DataRow(RunStatus.AcceptOrRejectBillingInstructions, "Accept or reject billing instructions", "govuk-tag govuk-tag--yellow")]
    [DataRow(RunStatus.GenerateBillingFile, "Generate billing file", "govuk-tag govuk-tag--yellow")]
    [DataRow(RunStatus.BillingFileGenerating, "Billing file generating", "govuk-tag govuk-tag--blue")]
    [DataRow(RunStatus.BillingFileGenerationFailed, "Generate billing file", "govuk-tag govuk-tag--yellow")]
    [DataRow(RunStatus.ShareBillingFile, "Share billing file", "govuk-tag govuk-tag--yellow")]
    [DataRow(RunStatus.Completed, "Completed", "govuk-tag govuk-tag--green")]
    [DataRow(RunStatus.Unknown, "", "")]
    public void ShowsTheLabelAndColourFromTheAcceptanceCriteria(RunStatus status, string label, string tagClass)
    {
        Assert.AreEqual(label, status.Label);
        Assert.AreEqual(tagClass, status.TagClass);
    }
}
