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
}
