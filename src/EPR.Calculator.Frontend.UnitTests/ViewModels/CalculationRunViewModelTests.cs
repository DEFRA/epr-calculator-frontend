using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.ViewModels;

[TestClass]
public class CalculationRunViewModelTests
{
    [TestMethod]
    public void RunDetailLink_WhenRunIsStillRunning_HasNoLink()
    {
        // Arrange
        var viewModel = new CalculationRunViewModel
        {
            Run = new CalculatorRunDto { RunId = 7, CalculationRunStatus = CalculationRunStatus.Started }
        };

        // Assert
        Assert.IsFalse(viewModel.HasLink);
    }
}
