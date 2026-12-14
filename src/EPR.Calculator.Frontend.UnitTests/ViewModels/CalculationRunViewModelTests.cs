using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.ViewModels;

[TestClass]
public class CalculationRunViewModelTests
{
    [TestMethod]
    [DataRow(RunStatus.CalculationRunning)]
    [DataRow(RunStatus.CalculationFailed)]
    [DataRow(RunStatus.AcceptOrRejectBillingInstructions)]
    [DataRow(RunStatus.Completed)]
    public void WhenTheRunHasAStatus_ShowsItsTagAndLinksToDetails(RunStatus status)
    {
        var viewModel = new CalculationRunViewModel { Run = new CalculatorRunDto { RunId = 7, RunStatus = status } };

        Assert.IsTrue(viewModel.HasTag);
        Assert.AreEqual("/CalculationRunDetails/7", viewModel.RunDetailLink);
    }

    [TestMethod]
    public void WhenTheRunHasNoStatus_ShowsNoTagOrLink()
    {
        var viewModel = new CalculationRunViewModel { Run = new CalculatorRunDto { RunId = 7, RunStatus = RunStatus.Unknown } };

        Assert.IsFalse(viewModel.HasTag);
        Assert.IsFalse(viewModel.HasLink);
        Assert.AreEqual("", viewModel.RunDetailLink);
    }
}
