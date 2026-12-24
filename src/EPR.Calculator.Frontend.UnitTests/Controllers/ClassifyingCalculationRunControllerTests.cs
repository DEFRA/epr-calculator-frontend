using System.Net;
using System.Security.Claims;
using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Controllers;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Extensions;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Controllers;

[TestClass]
public class ClassifyingCalculationRunControllerTests
{
    private const int RelativeYearValue = 2025;
    private const int RunId = 123;
    private Mock<IEprCalculatorApiService> apiService = null!;

    private DefaultHttpContext httpContext = null!;
    private Mock<ILogger<SetRunClassificationController>> logger = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();
        logger = new Mock<ILogger<SetRunClassificationController>>();
        httpContext = new DefaultHttpContext
        {
            Session = BuildSession(),
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, "Test User")
            ]))
        };
        httpContext.Session.SetInt32(SessionConstants.RelativeYear, RelativeYearValue);
    }

    [TestMethod]
    public async Task Index_WhenDependenciesSucceed_ReturnsIndexViewWithExpectedModel()
    {
        // Arrange
        var classificationResponse = BuildClassificationResponse([RunClassification.Initial]);
        SetupClassificationApiSequence(classificationResponse);
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId));
        var controller = BuildController();

        // Act
        var result = await controller.Index(RunId) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.SetRunClassificationIndex, result.ViewName);

        var model = result.Model as SetRunClassificationViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(RunId, model.RunId);
        Assert.AreEqual(RunClassification.Initial, model.RelativeYearClassifications.Classifications[0]);
        apiService.Verify(service => service.Get<RelativeYearClassificationResponseDto>(
                $"v1/calculatorRuns/{RunId}/classifications",
                null,
                It.IsAny<CancellationToken>()),
            Times.Exactly(1));
    }

    [TestMethod]
    public async Task Index_WhenClassificationsApiReturnsNullPayload_RedirectsToStandardError()
    {
        // Arrange
        SetupClassificationApiSequence([null]);
        var controller = BuildController();

        // Act
        var result = await controller.Index(RunId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("Index", result.ActionName);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    [TestMethod]
    public async Task Index_WhenCalculatorRunIsMissing_RedirectsToStandardError()
    {
        // Arrange
        SetupClassificationApiSequence(BuildClassificationResponse());
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync((CalculatorRunDto?)null);
        var controller = BuildController();

        // Act
        var result = await controller.Index(RunId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("Index", result.ActionName);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    [TestMethod]
    public async Task Index_WhenSecondClassificationsApiCallFails_RedirectsToStandardError()
    {
        // Arrange
        SetupClassificationApiSequence(BuildClassificationResponse(), null);
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId));
        var controller = BuildController();

        // Act
        var result = await controller.Index(RunId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("Index", result.ActionName);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    [TestMethod]
    public async Task Index_WhenOnlyTestRunIsAvailable_SetsDisplayTestRun()
    {
        // Arrange
        var testRunOnlyResponse = BuildClassificationResponse([RunClassification.Test]);
        SetupClassificationApiSequence(testRunOnlyResponse);
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId));
        var controller = BuildController();

        // Act
        var result = await controller.Index(RunId) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        var model = result.Model as SetRunClassificationViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(ImportantSectionViewModel.NotificationType.TestOnlyOutdated, model.ImportantViewModel.Notification);
    }

    [TestMethod]
    public async Task Submit_WhenModelStateIsInvalid_ReturnsIndexViewWithRehydratedModel()
    {
        // Arrange
        var model = BuildSubmitModel();
        SetupClassificationApiSequence(BuildClassificationResponse());
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId));
        var controller = BuildController();
        controller.ModelState.AddModelError(nameof(SetRunClassificationFormModel.ClassifyRunType), "Required");

        // Act
        var result = await controller.Submit(model) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.SetRunClassificationIndex, result.ViewName);
        var returnedModel = result.Model as SetRunClassificationViewModel;
        Assert.IsNotNull(returnedModel);
        Assert.AreEqual(RunId, returnedModel.RunId);
        apiService.Verify(service => service.CallApi(
                HttpMethod.Put,
                "v2/calculatorRuns",
                It.IsAny<IDictionary<string, string?>?>(),
                It.IsAny<object?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestMethod]
    [DataRow(RunClassification.None, new[] { RunClassification.Initial, RunClassification.Test }, new[] { RunClassification.Test, RunClassification.Initial })]
    [DataRow(RunClassification.Initial, new[] { RunClassification.Initial, RunClassification.Test }, new[] { RunClassification.None, RunClassification.Test })]
    [DataRow(RunClassification.Recalculation, new[] { RunClassification.Recalculation, RunClassification.Test }, new[] { RunClassification.None, RunClassification.Test })]
    [DataRow(RunClassification.Test, new[] { RunClassification.Recalculation, RunClassification.Test }, new[] { RunClassification.None, RunClassification.Recalculation })]
    [DataRow(RunClassification.Test, new[] { RunClassification.Test }, new[] { RunClassification.None })]
    public async Task Index_OffersUnclassified_ForAClassifiedRun_AndNotItsCurrentClassification(
        RunClassification current, RunClassification[] available, RunClassification[] expected)
    {
        // Arrange
        SetupClassificationApiSequence(BuildClassificationResponse(available));
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, current));
        var controller = BuildController();

        // Act
        var result = await controller.Index(RunId) as ViewResult;

        // Assert
        var model = result?.Model as SetRunClassificationViewModel;
        Assert.IsNotNull(model);
        CollectionAssert.AreEqual(expected, model.Options.ToArray());
    }

    [TestMethod]
    [DataRow(RunClassification.None)]
    [DataRow(RunClassification.Test)]
    [DataRow(RunClassification.Initial)]
    public async Task Submit_RedirectsToTheConfirmationPage_WithoutChangingTheRun(RunClassification classification)
    {
        // Arrange
        var controller = BuildController();

        // Act
        var result = await controller.Submit(new SetRunClassificationFormModel { RunId = RunId, ClassifyRunType = classification }) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(nameof(SetRunClassificationController.Confirm), result.ActionName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        Assert.AreEqual(classification, result.RouteValues!["classification"]);
        VerifyClassificationNeverSet();
    }

    [TestMethod]
    [DataRow(RunStatus.CalculationRunning)]
    [DataRow(RunStatus.CalculationFailed)]
    [DataRow(RunStatus.BillingFileGenerating)]
    [DataRow(RunStatus.Completed)]
    public async Task Index_WhenClassificationCannotBeChanged_RedirectsToDetailsPage(RunStatus runStatus)
    {
        // Arrange
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, RunClassification.Initial, runStatus));
        var controller = BuildController();

        // Act
        var result = await controller.Index(RunId) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.CalculationRunDetails, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    [DataRow(RunStatus.CalculationRunning)]
    [DataRow(RunStatus.CalculationFailed)]
    [DataRow(RunStatus.BillingFileGenerating)]
    [DataRow(RunStatus.Completed)]
    public async Task Confirm_WhenClassificationCannotBeChanged_RedirectsToDetailsPage(RunStatus runStatus)
    {
        // Arrange
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, RunClassification.Initial, runStatus));
        var controller = BuildController();

        // Act
        var result = await controller.Confirm(RunId, RunClassification.None) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.CalculationRunDetails, result.RouteName);
    }

    [TestMethod]
    [DataRow(RunClassification.None, RunClassification.Test, RunClassification.Initial)]
    [DataRow(RunClassification.Test, RunClassification.Initial, RunClassification.Initial)]
    [DataRow(RunClassification.Initial, RunClassification.None, RunClassification.Test)]
    [DataRow(RunClassification.Recalculation, RunClassification.Test, RunClassification.Test)]
    public async Task Confirm_ShowsTheChange(RunClassification from, RunClassification to, RunClassification available)
    {
        // Arrange
        var run = BuildRun(RunId, from);
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(run);
        SetupClassificationApiSequence(BuildClassificationResponse([available, RunClassification.Test]));
        var controller = BuildController();

        // Act
        var result = await controller.Confirm(RunId, to) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.SetRunClassificationConfirm, result.ViewName);
        var model = result.Model as ClassificationChangeViewModel;
        Assert.IsNotNull(model);
        Assert.AreSame(run, model.Run);
        Assert.AreEqual(to, model.To);
    }

    [TestMethod]
    public async Task Confirm_ShowsWhatTheChangeResets()
    {
        // Arrange
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, RunClassification.Initial, RunStatus.AcceptOrRejectBillingInstructions));
        apiService.Setup(service => service.GetBillingDecisions(RunId)).ReturnsAsync(new BillingDecisionsViewModel { Accepted = 2, Rejected = 0, NoAction = 0, Pending = 1 });
        SetupClassificationApiSequence(BuildClassificationResponse([RunClassification.Test]));
        var controller = BuildController();

        // Act
        var result = await controller.Confirm(RunId, RunClassification.Test) as ViewResult;

        // Assert
        Assert.AreEqual(BillingReset.BillingDecisions, (result?.Model as ClassificationChangeViewModel)?.Reset);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(RunClassification.Initial)]
    [DataRow(RunClassification.Recalculation)]
    public async Task Confirm_WhenTheChoiceIsMissingOrNotAvailable_RedirectsToTheChangePage(RunClassification? classification)
    {
        // Arrange
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, RunClassification.Initial));
        SetupClassificationApiSequence(BuildClassificationResponse([RunClassification.Initial, RunClassification.Test]));
        var controller = BuildController();

        // Act
        var result = await controller.Confirm(RunId, classification) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(nameof(SetRunClassificationController.Index), result.ActionName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public async Task Confirm_WhenRunIsMissing_RedirectsToStandardError()
    {
        // Arrange
        var controller = BuildController();

        // Act
        var result = await controller.Confirm(RunId, RunClassification.Test) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    [TestMethod]
    public async Task ConfirmSubmit_ChangesTheClassification_AndRedirectsToTheChangedPage()
    {
        // Arrange
        ClassificationDto? capturedBody = null;
        apiService
            .Setup(service => service.CallApi(HttpMethod.Put, "v2/calculatorRuns", It.IsAny<IDictionary<string, string?>?>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()))
            .Callback<HttpMethod, string, IDictionary<string, string?>?, object?, CancellationToken>((_, _, _, body, _) => capturedBody = body as ClassificationDto)
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.Created));
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, RunClassification.Initial, RunStatus.ShareBillingFile));
        SetupClassificationApiSequence(BuildClassificationResponse([RunClassification.Initial, RunClassification.Test]));
        var controller = BuildController();

        // Act
        var result = await controller.ConfirmSubmit(RunId, RunClassification.Test, BillingReset.DraftBillingFile) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(nameof(SetRunClassificationController.Changed), result.ActionName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        Assert.AreEqual(RunId, capturedBody?.RunId);
        Assert.AreEqual(RunClassification.Test, capturedBody?.Classification);
        Assert.AreEqual(new ClassificationChanged(RunId, RunClassification.Test, BillingReset.DraftBillingFile), httpContext.Session.GetObject<ClassificationChanged>(SessionConstants.ClassificationChanged));
    }

    [TestMethod]
    [DataRow(BillingReset.None)]
    [DataRow(BillingReset.BillingDecisions)]
    public async Task ConfirmSubmit_WhenWhatTheChangeResetsHasChanged_ShowsTheConfirmPageAgain_WithoutChangingIt(BillingReset shown)
    {
        // Arrange
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, RunClassification.Initial, RunStatus.ShareBillingFile));
        SetupClassificationApiSequence(BuildClassificationResponse([RunClassification.Initial, RunClassification.Test]));
        var controller = BuildController();

        // Act
        var result = await controller.ConfirmSubmit(RunId, RunClassification.Test, shown) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(nameof(SetRunClassificationController.Confirm), result.ActionName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        Assert.AreEqual(RunClassification.Test, result.RouteValues!["classification"]);
        VerifyClassificationNeverSet();
    }

    [TestMethod]
    [DataRow(RunStatus.CalculationRunning)]
    [DataRow(RunStatus.CalculationFailed)]
    [DataRow(RunStatus.BillingFileGenerating)]
    [DataRow(RunStatus.Completed)]
    public async Task ConfirmSubmit_WhenClassificationCannotBeChanged_RedirectsToDetailsPage_WithoutChangingIt(RunStatus runStatus)
    {
        // Arrange
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, RunClassification.Initial, runStatus));
        var controller = BuildController();

        // Act
        var result = await controller.ConfirmSubmit(RunId, RunClassification.None, BillingReset.None) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.CalculationRunDetails, result.RouteName);
        VerifyClassificationNeverSet();
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(RunClassification.Initial)]
    [DataRow(RunClassification.Recalculation)]
    [DataRow(RunClassification.Deleted)]
    public async Task ConfirmSubmit_WhenTheChoiceIsMissingOrNotAvailable_RedirectsToTheChangePage_WithoutChangingIt(RunClassification? classification)
    {
        // Arrange
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, RunClassification.Initial));
        SetupClassificationApiSequence(BuildClassificationResponse([RunClassification.Initial, RunClassification.Test]));
        var controller = BuildController();

        // Act
        var result = await controller.ConfirmSubmit(RunId, classification, BillingReset.None) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(nameof(SetRunClassificationController.Index), result.ActionName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        VerifyClassificationNeverSet();
    }

    [TestMethod]
    public async Task ConfirmSubmit_WhenRunIsMissing_RedirectsToStandardError_WithoutChangingIt()
    {
        // Arrange
        var controller = BuildController();

        // Act
        var result = await controller.ConfirmSubmit(RunId, RunClassification.Test, BillingReset.None) as RedirectToActionResult;

        // Assert
        Assert.AreEqual("StandardError", result?.ControllerName);
        VerifyClassificationNeverSet();
    }

    [TestMethod]
    public async Task ConfirmSubmit_WhenApiFails_RedirectsToStandardError()
    {
        // Arrange
        apiService
            .Setup(service => service.CallApi(HttpMethod.Put, "v2/calculatorRuns", It.IsAny<IDictionary<string, string?>?>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.UnprocessableEntity));
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(BuildRun(RunId, RunClassification.Initial, RunStatus.ShareBillingFile));
        SetupClassificationApiSequence(BuildClassificationResponse([RunClassification.Initial, RunClassification.Test]));
        var controller = BuildController();

        // Act
        var result = await controller.ConfirmSubmit(RunId, RunClassification.None, BillingReset.DraftBillingFile) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("StandardError", result.ControllerName);
        Assert.IsNull(httpContext.Session.GetObject<ClassificationChanged>(SessionConstants.ClassificationChanged));
    }

    [TestMethod]
    [DataRow(RunId, RunClassification.None, BillingReset.DraftBillingFile)]
    [DataRow(RunId + 1, RunClassification.None, BillingReset.None)]
    [DataRow(RunId, RunClassification.Test, BillingReset.None)]
    public async Task Changed_ShowsTheChange_AndWhatItResetForThisRunAndClassification(int changedRunId, RunClassification changedTo, BillingReset expectedReset)
    {
        // Arrange
        var run = BuildRun(RunId);
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync(run);
        httpContext.Session.SetObject(SessionConstants.ClassificationChanged, new ClassificationChanged(changedRunId, changedTo, BillingReset.DraftBillingFile));
        var controller = BuildController();

        // Act
        var result = await controller.Changed(RunId) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.SetRunClassificationChanged, result.ViewName);
        var model = result.Model as ClassificationChangeViewModel;
        Assert.IsNotNull(model);
        Assert.AreSame(run, model.Run);
        Assert.AreEqual(RunClassification.None, model.To);
        Assert.AreEqual(expectedReset, model.Reset);
    }

    [TestMethod]
    public async Task Changed_WhenRunIsMissing_RedirectsToStandardError()
    {
        // Arrange
        var controller = BuildController();

        // Act
        var result = await controller.Changed(RunId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    private void VerifyClassificationNeverSet() =>
        apiService.Verify(service => service.CallApi(It.IsAny<HttpMethod>(), It.IsAny<string>(), It.IsAny<IDictionary<string, string?>?>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);

    private SetRunClassificationController BuildController()
    {
        var controller = new SetRunClassificationController(apiService.Object, logger.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
        return controller;
    }

    private void SetupClassificationApiSequence(params RelativeYearClassificationResponseDto?[] responses)
    {
        var sequence = apiService
            .Setup(service => service.Get<RelativeYearClassificationResponseDto>($"v1/calculatorRuns/{RunId}/classifications", It.IsAny<IDictionary<string, string?>?>(), It.IsAny<CancellationToken>()));

        foreach (var response in responses)
            sequence.ReturnsAsync(response);
    }

    private static SetRunClassificationFormModel BuildSubmitModel()
    {
        return new SetRunClassificationFormModel
        {
            RunId = RunId,
            ClassifyRunType = RunClassification.Initial
        };
    }

    private static CalculatorRunDto BuildRun(
        int runId,
        RunClassification classification = RunClassification.None,
        RunStatus runStatus = RunStatus.AwaitingClassification)
    {
        return new CalculatorRunDto
        {
            RunId = runId,
            RunStatus = runStatus,
            RunName = $"Run {runId}",
            RunClassification = classification,
            RelativeYear = new RelativeYear(RelativeYearValue),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "Test User"
        };
    }

    private static RelativeYearClassificationResponseDto BuildClassificationResponse(
        IEnumerable<RunClassification>? classifications = null,
        IEnumerable<CalculatorRunDto>? classifiedRuns = null)
    {
        classifications ??= [RunClassification.Test];
        classifiedRuns ??= [];

        return new RelativeYearClassificationResponseDto
        {
            RelativeYear = new RelativeYear(RelativeYearValue),
            Classifications = [..classifications],
            ClassifiedRuns = [..classifiedRuns]
        };
    }

    private static ISession BuildSession()
    {
        var storage = new Dictionary<string, byte[]>();
        var session = new Mock<ISession>();
        session.SetupGet(x => x.Id).Returns("unit-test-session");
        session.SetupGet(x => x.IsAvailable).Returns(true);
        session.SetupGet(x => x.Keys).Returns(() => storage.Keys);
        session.Setup(x => x.Clear()).Callback(storage.Clear);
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
        session.Setup(x => x.LoadAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        session.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return session.Object;
    }
}
