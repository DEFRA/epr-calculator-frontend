using System.Net;
using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Controllers;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Extensions;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Controllers;

[TestClass]
public class CalculationRunDetailsControllerTests
{
    private const int RunId = 10;

    private Mock<IEprCalculatorApiService> apiService = null!;
    private CalculationRunDetailsController controller = null!;
    private DefaultHttpContext httpContext = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();
        httpContext = new DefaultHttpContext { Session = BuildSession() };
        controller = new CalculationRunDetailsController(apiService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    [TestMethod]
    public async Task Index_WhenTheRunIsAwaitingClassification_ShowsTheDetailsPage()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, RunStatus = RunStatus.AwaitingClassification });

        var result = await controller.Index(RunId) as ViewResult;

        var model = result?.Model as CalculationRunDetailsViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(RunDetailsPageState.AwaitingClassification, model.State);
        apiService.Verify(s => s.CallApi(It.IsAny<HttpMethod>(), It.IsAny<string>(), It.IsAny<IDictionary<string, string?>?>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task Index_WhenTheRunHasBillingDecisions_UsesThemForTheState()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, RunStatus = RunStatus.AcceptOrRejectBillingInstructions });
        SetupDecisions(new ProducerBillingInstructionsResponseDto { TotalAcceptedRecords = 3, TotalPendingRecords = 2 });

        var result = await controller.Index(RunId) as ViewResult;

        var model = result?.Model as CalculationRunDetailsViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(RunDetailsPageState.AcceptOrRejectInProgress, model.State);
    }

    [TestMethod]
    public async Task Index_WhenTheCalculationFailed_ShowsTheFailedState()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, RunStatus = RunStatus.CalculationFailed });

        var result = await controller.Index(RunId) as ViewResult;

        var model = result?.Model as CalculationRunDetailsViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(RunDetailsPageState.CalculationFailed, model.State);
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

    [TestMethod]
    public async Task Index_ShowsTheClassificationChangedBanner_Once()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, RunStatus = RunStatus.AwaitingClassification, RunClassification = RunClassification.None });
        httpContext.Session.SetObject(SessionConstants.ClassificationChanged, new ClassificationChanged(RunId, RunClassification.None, BillingReset.BillingDecisions));

        var first = (await controller.Index(RunId) as ViewResult)?.Model as CalculationRunDetailsViewModel;
        var second = (await controller.Index(RunId) as ViewResult)?.Model as CalculationRunDetailsViewModel;

        Assert.AreEqual(BillingReset.BillingDecisions, first?.ClassificationChanged);
        Assert.IsNotNull(second);
        Assert.IsNull(second.ClassificationChanged);
    }

    [TestMethod]
    public async Task Index_DoesNotShowAnotherRunsClassificationChangedBanner()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, RunStatus = RunStatus.AwaitingClassification });
        var otherRun = new ClassificationChanged(RunId + 1, RunClassification.None, BillingReset.None);
        httpContext.Session.SetObject(SessionConstants.ClassificationChanged, otherRun);

        var model = (await controller.Index(RunId) as ViewResult)?.Model as CalculationRunDetailsViewModel;

        Assert.IsNotNull(model);
        Assert.IsNull(model.ClassificationChanged);
        Assert.AreEqual(otherRun, httpContext.Session.GetObject<ClassificationChanged>(SessionConstants.ClassificationChanged));
    }

    [TestMethod]
    public async Task Index_DoesNotShowTheClassificationChangedBanner_WhenTheRunHasSinceBeenReclassified()
    {
        SetupRun(new CalculatorRunDto { RunId = RunId, RunStatus = RunStatus.TestRunCompleted, RunClassification = RunClassification.Test });
        httpContext.Session.SetObject(SessionConstants.ClassificationChanged, new ClassificationChanged(RunId, RunClassification.None, BillingReset.BillingDecisions));

        var model = (await controller.Index(RunId) as ViewResult)?.Model as CalculationRunDetailsViewModel;

        Assert.IsNotNull(model);
        Assert.IsNull(model.ClassificationChanged);
        Assert.IsNull(httpContext.Session.GetObject<ClassificationChanged>(SessionConstants.ClassificationChanged));
    }

    private void SetupRun(CalculatorRunDto? run) =>
        apiService.Setup(s => s.GetCalculatorRun(RunId)).ReturnsAsync(run);

    private void SetupDecisions(ProducerBillingInstructionsResponseDto decisions) =>
        apiService.Setup(s => s.GetBillingDecisions(RunId)).ReturnsAsync(BillingDecisionsViewModel.From(decisions));

    private static ISession BuildSession()
    {
        var storage = new Dictionary<string, byte[]>();
        var session = new Mock<ISession>();
        session.SetupGet(x => x.Keys).Returns(() => storage.Keys);
        session.Setup(x => x.Remove(It.IsAny<string>())).Callback<string>(key => storage.Remove(key));
        session.Setup(x => x.Set(It.IsAny<string>(), It.IsAny<byte[]>()))
            .Callback<string, byte[]>((key, value) => storage[key] = value);
        session.Setup(x => x.TryGetValue(It.IsAny<string>(), out It.Ref<byte[]?>.IsAny))
            .Returns((string key, out byte[]? value) =>
            {
                var found = storage.TryGetValue(key, out var data);
                value = data;
                return found;
            });
        return session.Object;
    }
}
