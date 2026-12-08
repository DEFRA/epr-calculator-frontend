using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Controllers;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Controllers;

[TestClass]
public class CalculationRunDetailsControllerTests
{
    private const int RunId = 10;

    private Mock<IEprCalculatorApiService> apiService = null!;
    private CalculationRunDetailsController controller = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();
        controller = new CalculationRunDetailsController(apiService.Object);
    }

    [TestMethod]
    public async Task Index_WhenRunHasADetailsPage_RedirectsToIt()
    {
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(new CalculatorRunDto
        {
            RunId = RunId,
            CalculationRunStatus = CalculationRunStatus.Completed,
            RunClassification = RunClassification.Initial,
            BillingRunStatus = BillingRunStatus.Completed
        });

        var result = await controller.Index(RunId) as RedirectToActionResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.Index, result.ActionName);
        Assert.AreEqual(ControllerNames.CalculationRunOverview, result.ControllerName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public async Task Index_WhenRunIsStillRunning_RedirectsToTheDashboard()
    {
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(new CalculatorRunDto
        {
            RunId = RunId,
            CalculationRunStatus = CalculationRunStatus.Started
        });

        var result = await controller.Index(RunId) as RedirectToActionResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.Index, result.ActionName);
        Assert.AreEqual(ControllerNames.Dashboard, result.ControllerName);
    }

    [TestMethod]
    public async Task Index_WhenRunIsNotFound_RedirectsToTheErrorPage()
    {
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync((CalculatorRunDto?)null);

        var result = await controller.Index(RunId) as RedirectToActionResult;

        Assert.IsNotNull(result);
        Assert.AreEqual("StandardError", result.ControllerName);
    }
}
