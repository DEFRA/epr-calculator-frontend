using System.Net;
using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Controllers;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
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
    public async Task Index_WhenTheRunIsAwaitingClassification_ShowsTheDetailsPage()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, CalculationRunStatus = CalculationRunStatus.Completed, RunClassification = RunClassification.None });

        var result = await controller.Index(RunId) as ViewResult;

        var model = result?.Model as CalculationRunDetailsViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(CalculationRunState.AwaitingClassification, model.State);
        apiService.Verify(s => s.CallApi(It.IsAny<HttpMethod>(), It.IsAny<string>(), It.IsAny<IDictionary<string, string?>?>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task Index_WhenTheRunHasBillingDecisions_UsesThemForTheState()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, CalculationRunStatus = CalculationRunStatus.Completed, RunClassification = RunClassification.Initial });
        SetupDecisions(new ProducerBillingInstructionsResponseDto { TotalAcceptedRecords = 3, TotalPendingRecords = 2 });

        var result = await controller.Index(RunId) as ViewResult;

        var model = result?.Model as CalculationRunDetailsViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(CalculationRunState.DecisionsInProgress, model.State);
    }

    [TestMethod]
    public async Task Index_WhenTheCalculationFailed_RedirectsToTheOldPage()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, CalculationRunStatus = CalculationRunStatus.Errored });

        var result = await controller.Index(RunId) as RedirectToActionResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.Index, result.ActionName);
        Assert.AreEqual(ControllerNames.CalculationRunDetailsNew, result.ControllerName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public async Task Index_WhenThereIsNothingToBill_RedirectsToTheOldPage()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, CalculationRunStatus = CalculationRunStatus.Completed, RunClassification = RunClassification.Initial, BillingRunStatus = BillingRunStatus.None });
        SetupDecisions(new ProducerBillingInstructionsResponseDto { TotalRejectedRecords = 5 });

        var result = await controller.Index(RunId) as RedirectToActionResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(ControllerNames.ClassifyRunConfirmation, result.ControllerName);
    }

    [TestMethod]
    public async Task Index_WhenTheRunHasNoStatus_RedirectsToTheDashboard()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId });

        var result = await controller.Index(RunId) as RedirectToActionResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(ControllerNames.Dashboard, result.ControllerName);
    }

    [TestMethod]
    public async Task Index_WhenRunIsNotFound_RedirectsToTheErrorPage()
    {
        SetupRun(null);

        var result = await controller.Index(RunId) as RedirectToActionResult;

        Assert.IsNotNull(result);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    private void SetupRun(CalculatorRunDto? run) =>
        apiService.Setup(s => s.GetCalculatorRun(RunId)).ReturnsAsync(run);

    private void SetupDecisions(ProducerBillingInstructionsResponseDto decisions) =>
        apiService.Setup(s => s.GetBillingDecisions(RunId)).ReturnsAsync(BillingDecisionsViewModel.From(decisions));
}
