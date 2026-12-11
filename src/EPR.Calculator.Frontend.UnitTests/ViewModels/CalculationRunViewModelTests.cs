using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.ViewModels;

[TestClass]
public class CalculationRunViewModelTests
{
    [TestMethod]
    public void Status_WhenUnclassifiedRunHasFinished_IsReadyForClassificationInBlue()
    {
        // Arrange
        var viewModel = new CalculationRunViewModel
        {
            Run = new CalculatorRunDto { RunId = 1, RunClassification = RunClassification.None, CalculationRunStatus = CalculationRunStatus.Completed }
        };

        // Assert
        Assert.IsTrue(viewModel.HasTag);
        Assert.AreEqual("govuk-tag", viewModel.TagStyle);
        Assert.AreEqual("Ready for classification", viewModel.Run.ClassificationStatusLabel);
    }

    [TestMethod]
    [DataRow(CalculationRunStatus.None)]
    [DataRow(CalculationRunStatus.Started)]
    public void Status_WhenRunIsQueuedOrRunning_IsRunningInGreenAndLinksToDetails(CalculationRunStatus status)
    {
        // Arrange
        var viewModel = new CalculationRunViewModel
        {
            Run = new CalculatorRunDto { RunId = 7, RunClassification = RunClassification.None, CalculationRunStatus = status }
        };

        // Assert
        Assert.AreEqual("govuk-tag govuk-tag--green", viewModel.TagStyle);
        Assert.AreEqual("Running", viewModel.Run.ClassificationStatusLabel);
        Assert.AreEqual("/CalculationRunDetails/7", viewModel.RunDetailLink);
    }

    [TestMethod]
    [DataRow(CalculationRunStatus.Completed, RunClassification.None, "/CalculationRunDetails/7")]
    [DataRow(CalculationRunStatus.Errored, RunClassification.None, "/CalculationRunDetails/7")]
    [DataRow(CalculationRunStatus.Completed, RunClassification.Test, "/CalculationRunDetails/7")]
    [DataRow(CalculationRunStatus.Completed, RunClassification.Unknown, "")]
    public void RunDetailLink_LinksToDetailsWhenTheRunHasAPage(CalculationRunStatus status, RunClassification classification, string expected)
    {
        var viewModel = new CalculationRunViewModel
        {
            Run = new CalculatorRunDto { RunId = 7, RunClassification = classification, CalculationRunStatus = status }
        };

        Assert.AreEqual(expected, viewModel.RunDetailLink);
    }

    [TestMethod]
    public void RunDetailLink_WhenTheBillingFileIsShared_LinksToDetails()
    {
        var viewModel = new CalculationRunViewModel
        {
            Run = new CalculatorRunDto
            {
                RunId = 7,
                RunClassification = RunClassification.Initial,
                CalculationRunStatus = CalculationRunStatus.Completed,
                BillingFile = new CalculatorRunDto.BillingFileDto { IsShared = true }
            }
        };

        Assert.AreEqual("/CalculationRunDetails/7", viewModel.RunDetailLink);
    }
}
