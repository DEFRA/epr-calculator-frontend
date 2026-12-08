using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.UnitTests.Helpers;

[TestClass]
public class CalculationRunDetailsPageTests
{
    [TestMethod]
    [DataRow(CalculationRunStatus.Errored, RunClassification.None, BillingRunStatus.None, false, ControllerNames.CalculationRunDetailsNew)]
    [DataRow(CalculationRunStatus.Errored, RunClassification.Initial, BillingRunStatus.Completed, true, ControllerNames.CalculationRunDetailsNew)]
    [DataRow(CalculationRunStatus.Started, RunClassification.None, BillingRunStatus.None, false, null)]
    [DataRow(CalculationRunStatus.Completed, RunClassification.Initial, BillingRunStatus.Completed, true, ControllerNames.CompletedRun)]
    [DataRow(CalculationRunStatus.None, RunClassification.None, BillingRunStatus.None, false, null)]
    [DataRow(CalculationRunStatus.Unknown, RunClassification.Unknown, BillingRunStatus.None, false, null)]
    [DataRow(CalculationRunStatus.Completed, RunClassification.None, BillingRunStatus.None, false, ControllerNames.CalculationRunDetailsNew)]
    [DataRow(CalculationRunStatus.Completed, RunClassification.Test, BillingRunStatus.None, false, ControllerNames.ClassifyRunConfirmation)]
    [DataRow(CalculationRunStatus.Completed, RunClassification.Initial, BillingRunStatus.None, false, ControllerNames.ClassifyRunConfirmation)]
    [DataRow(CalculationRunStatus.Completed, RunClassification.Recalculation, BillingRunStatus.Started, false, ControllerNames.CalculationRunOverview)]
    [DataRow(CalculationRunStatus.Completed, RunClassification.Initial, BillingRunStatus.Completed, false, ControllerNames.CalculationRunOverview)]
    public void GetControllerName_ReturnsThePageForTheRunsState(
        CalculationRunStatus calculationRunStatus,
        RunClassification classification,
        BillingRunStatus billingRunStatus,
        bool isShared,
        string? expected)
    {
        var run = new CalculatorRunDto
        {
            CalculationRunStatus = calculationRunStatus,
            RunClassification = classification,
            BillingRunStatus = billingRunStatus,
            BillingFile = isShared ? new CalculatorRunDto.BillingFileDto { IsShared = true } : null
        };

        Assert.AreEqual(expected, CalculationRunDetailsPage.GetControllerName(run));
    }
}
