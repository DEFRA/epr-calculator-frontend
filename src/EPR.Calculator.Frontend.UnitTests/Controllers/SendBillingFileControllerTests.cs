using System.Net;
using System.Security.Claims;
using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Controllers;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Controllers;

[TestClass]
public class SendBillingFileControllerTests
{
    private const string TestUserName = "Test User";

    private Mock<IEprCalculatorApiService> apiService = null!;
    private DefaultHttpContext httpContext = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();
        httpContext = CreateHttpContext();
    }

    [TestMethod]
    public async Task Index_RunNotFound_RedirectsToStandardError()
    {
        // Arrange
        const int runId = 123;
        apiService.Setup(service => service.GetCalculatorRun(runId))
            .ReturnsAsync((CalculatorRunDto?)null);
        var controller = BuildController();

        // Act
        var result = await controller.Index(runId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("Index", result.ActionName);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    [TestMethod]
    public async Task Index_BillingFileNotLatest_RedirectsToCalculationRunDetails()
    {
        // Arrange
        const int runId = 123;
        apiService.Setup(service => service.GetCalculatorRun(runId))
            .ReturnsAsync(CreateRunDto(runId, "Run 123", false));
        var controller = BuildController();

        // Act
        var result = await controller.Index(runId) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.CalculationRunDetails, result.RouteName);
        Assert.AreEqual(runId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public async Task Index_BillingFileShared_RedirectsToCalculationRunDetails()
    {
        // Arrange
        const int runId = 124;
        apiService.Setup(service => service.GetCalculatorRun(runId))
            .ReturnsAsync(CreateRunDto(runId, "Run 124", true, isShared: true));
        var controller = BuildController();

        // Act
        var result = await controller.Index(runId) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.CalculationRunDetails, result.RouteName);
        Assert.AreEqual(runId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    [DataRow(RunClassification.Test)]
    [DataRow(RunClassification.Deleted)]
    public async Task Index_RunNotInitialOrRecalculation_RedirectsToStandardError(RunClassification classification)
    {
        // Arrange
        const int runId = 125;
        apiService.Setup(service => service.GetCalculatorRun(runId))
            .ReturnsAsync(CreateRunDto(runId, "Run 125", true, classification: classification));
        var controller = BuildController();

        // Act
        var result = await controller.Index(runId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("Index", result.ActionName);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    [TestMethod]
    public async Task Index_BillingFileLatest_ReturnsViewModelWithBackLink()
    {
        // Arrange
        const int runId = 456;
        const string runName = "Quarterly Billing Run";
        apiService.Setup(service => service.GetCalculatorRun(runId))
            .ReturnsAsync(CreateRunDto(runId, runName, true));
        var controller = BuildController();

        // Act
        var result = await controller.Index(runId) as ViewResult;

        // Assert
        Assert.IsNotNull(result);

        var model = result.Model as ShareBillingFileViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(runId, model.RunId);
        Assert.AreEqual(runName, model.Run.RunName);
    }

    [TestMethod]
    public async Task Submit_ModelStateInvalid_ReturnsViewAndDoesNotCallApi()
    {
        // Arrange
        const int runId = 13;
        apiService.Setup(service => service.GetCalculatorRun(runId))
            .ReturnsAsync(CreateRunDto(runId, $"Run {runId}", true));
        var controller = BuildController();
        var model = CreateFormModel(runId, true);
        controller.ModelState.AddModelError(nameof(model.ConfirmShare), "Invalid");

        // Act
        var result = await controller.Submit(model) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.SendBillingFileIndex, result.ViewName);

        var resultModel = result.Model as ShareBillingFileViewModel;
        Assert.IsNotNull(resultModel);
        Assert.AreEqual(runId, resultModel.RunId);
        apiService.Verify(service => service.CallApi(
            It.IsAny<HttpMethod>(),
            It.IsAny<string>(),
            It.IsAny<IDictionary<string, string?>?>(),
            It.IsAny<object?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task Submit_ApiAccepted_RedirectsToBillingFileSuccess()
    {
        // Arrange
        const int runId = 42;
        var controller = BuildController();
        var model = CreateFormModel(runId, true);

        HttpMethod? capturedMethod = null;
        string? capturedRelativePath = null;

        apiService.Setup(service => service.CallApi(
                It.IsAny<HttpMethod>(),
                It.IsAny<string>(),
                It.IsAny<IDictionary<string, string?>?>(),
                It.IsAny<object?>(),
                It.IsAny<CancellationToken>()))
            .Callback<HttpMethod, string, IDictionary<string, string?>?, object?, CancellationToken>((method, relativePath, _, _, _) =>
            {
                capturedMethod = method;
                capturedRelativePath = relativePath;
            })
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.Accepted));

        // Act
        var result = await controller.Submit(model) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.BillingFileSuccess, result.ActionName);
        Assert.IsNull(result.ControllerName);
        Assert.AreEqual(runId, result.RouteValues!["runId"]);
        Assert.AreEqual(HttpMethod.Post, capturedMethod);
        Assert.AreEqual($"v2/prepareBillingFileSendToFSS/{runId}", capturedRelativePath);
    }

    [TestMethod]
    public async Task Submit_ApiUnprocessableEntityAndBillingFileNotLatest_RedirectsToCalculationRunDetails()
    {
        // Arrange
        const int runId = 43;
        apiService.Setup(service => service.GetCalculatorRun(runId))
            .ReturnsAsync(CreateRunDto(runId, $"Run {runId}", false));
        SetupShareApiResponse(HttpStatusCode.UnprocessableEntity);
        var controller = BuildController();

        // Act
        var result = await controller.Submit(CreateFormModel(runId, true)) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.CalculationRunDetails, result.RouteName);
        Assert.AreEqual(runId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public async Task Submit_ApiUnprocessableEntityAndBillingFileShared_RedirectsToCalculationRunDetails()
    {
        // Arrange
        const int runId = 45;
        apiService.Setup(service => service.GetCalculatorRun(runId))
            .ReturnsAsync(CreateRunDto(runId, $"Run {runId}", true, isShared: true));
        SetupShareApiResponse(HttpStatusCode.UnprocessableEntity);
        var controller = BuildController();

        // Act
        var result = await controller.Submit(CreateFormModel(runId, true)) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.CalculationRunDetails, result.RouteName);
        Assert.AreEqual(runId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public async Task Submit_ApiUnprocessableEntityAndRunStillShareable_RedirectsToNotShared()
    {
        // Arrange
        const int runId = 46;
        apiService.Setup(service => service.GetCalculatorRun(runId))
            .ReturnsAsync(CreateRunDto(runId, $"Run {runId}", true));
        SetupShareApiResponse(HttpStatusCode.UnprocessableEntity);
        var controller = BuildController();

        // Act
        var result = await controller.Submit(CreateFormModel(runId, true)) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.NotShared, result.ActionName);
        Assert.IsNull(result.ControllerName);
        Assert.AreEqual(runId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public async Task Submit_ApiError_RedirectsToNotShared()
    {
        // Arrange
        const int runId = 44;
        var controller = BuildController();
        var model = CreateFormModel(runId, true);

        apiService.Setup(service => service.CallApi(
                It.IsAny<HttpMethod>(),
                It.IsAny<string>(),
                It.IsAny<IDictionary<string, string?>?>(),
                It.IsAny<object?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("error")
            });

        // Act
        var result = await controller.Submit(model) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.NotShared, result.ActionName);
        Assert.IsNull(result.ControllerName);
        Assert.AreEqual(runId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public void BillingFileSuccess_ShowsTheBillingFileSharedPageForTheRun()
    {
        var result = BuildController().BillingFileSuccess(47) as ViewResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.BillingConfirmationSuccess, result.ViewName);
        Assert.AreEqual(47, (result.Model as BillingFileSuccessViewModel)?.RunId);
    }

    [TestMethod]
    public void NotShared_ShowsTheNotSharedPageForTheRun()
    {
        var result = BuildController().NotShared(47) as ViewResult;

        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.SendBillingFileNotShared, result.ViewName);
        Assert.AreEqual(47, result.Model);
    }

    private void SetupShareApiResponse(HttpStatusCode statusCode)
    {
        apiService.Setup(service => service.CallApi(
                It.IsAny<HttpMethod>(),
                It.IsAny<string>(),
                It.IsAny<IDictionary<string, string?>?>(),
                It.IsAny<object?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HttpResponseMessage(statusCode) { Content = new StringContent("") });
    }

    private SendBillingFileController BuildController()
    {
        return new SendBillingFileController(NullLogger<SendBillingFileController>.Instance, apiService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };
    }

    private static ShareBillingFileFormModel CreateFormModel(int runId, bool? confirmSend)
    {
        return new ShareBillingFileFormModel
        {
            RunId = runId,
            ConfirmShare = confirmSend
        };
    }

    private static CalculatorRunDto CreateRunDto(
        int runId,
        string runName,
        bool isBillingFileLatest,
        bool isShared = false,
        RunClassification classification = RunClassification.Recalculation)
    {
        return new CalculatorRunDto
        {
            RunId = runId,
            RunName = runName,
            RunClassification = classification,
            RelativeYear = new RelativeYear(2026),
            BillingFile = new CalculatorRunDto.BillingFileDto
            {
                Id = 1,
                IsLatest = isBillingFileLatest,
                IsShared = isShared,
                CsvFileName = "billing.csv",
                JsonFileName = "billing.json",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "test-user"
            }
        };
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        return new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, TestUserName)
            ]))
        };
    }
}
