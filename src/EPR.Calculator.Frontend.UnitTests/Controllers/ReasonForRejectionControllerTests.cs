using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Controllers;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Extensions;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.UnitTests.Mocks;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Controllers;

[TestClass]
public class ReasonForRejectionControllerTests
{
    private const int RunId = 101;
    private const string RunName = "October recalculation";
    private const int RelativeYearValue = 2026;

    private Mock<IEprCalculatorApiService> apiService = null!;
    private DefaultHttpContext httpContext = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();
        apiService
            .Setup(service => service.GetCalculatorRun(RunId))
            .ReturnsAsync(BuildRun());
        httpContext = new DefaultHttpContext { Session = new MockHttpSession() };
        ARJourneySessionHelper.AddToSession(httpContext.Session, [11, 22, 33]);
    }

    [TestMethod]
    public async Task Index_WhenNoReasonGivenYet_ReturnsReasonViewDescribingTheRejection()
    {
        // Act
        var result = await BuildController().Index(RunId) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.ReasonForRejectionIndex, result.ViewName);
        Assert.AreEqual(
            new RejectionViewModel
            {
                RunId = RunId,
                RunName = RunName,
                RelativeYear = new RelativeYear(RelativeYearValue),
                OrganisationCount = 3,
                Reason = null
            },
            result.Model);
    }

    [TestMethod]
    public async Task Index_WhenReasonAlreadyGiven_PrefillsIt()
    {
        // Arrange
        httpContext.Session.SetString(SessionConstants.RejectionReason, "Threshold validation failed");

        // Act
        var result = await BuildController().Index(RunId) as ViewResult;

        // Assert
        var model = result?.Model as RejectionViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual("Threshold validation failed", model.Reason);
    }

    [TestMethod]
    public async Task Index_WhenNothingSelected_RedirectsToBillingInstructionsWithNoSelectionError()
    {
        // Arrange
        ARJourneySessionHelper.ClearAllFromSession(httpContext.Session);

        // Act
        var result = await BuildController().Index(RunId) as RedirectToRouteResult;

        // Assert
        AssertRedirectsToNoSelectionError(result);
    }

    [TestMethod]
    public async Task Index_WhenRunNotFound_RedirectsToStandardError()
    {
        // Arrange
        apiService
            .Setup(service => service.GetCalculatorRun(RunId))
            .ReturnsAsync((CalculatorRunDto?)null);

        // Act
        var result = await BuildController().Index(RunId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("Index", result.ActionName);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    [TestMethod]
    public async Task IndexPost_WhenModelStateIsInvalid_RedisplaysReasonViewWithPostedReasonAndDoesNotKeepIt()
    {
        // Arrange
        const string postedReason = "   ";
        var controller = BuildController();
        controller.ModelState.AddModelError(nameof(ReasonForRejectionFormModel.Reason), ErrorMessages.ReasonForRejectionRequired);

        // Act
        var result = await controller.IndexPost(RunId, BuildModel(postedReason)) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.ReasonForRejectionIndex, result.ViewName);
        var model = result.Model as RejectionViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(postedReason, model.Reason);
        Assert.IsNull(httpContext.Session.GetString(SessionConstants.RejectionReason));
    }

    [TestMethod]
    public async Task IndexPost_WhenModelStateIsValid_KeepsReasonAndRedirectsToConfirmation()
    {
        // Act
        var result = await BuildController().IndexPost(RunId, BuildModel("Threshold validation failed")) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.Index, result.ActionName);
        Assert.AreEqual(ControllerNames.AcceptRejectConfirmationController, result.ControllerName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        Assert.AreEqual("Threshold validation failed", httpContext.Session.GetString(SessionConstants.RejectionReason));
        apiService.Verify(service => service.CallApi(
            It.IsAny<HttpMethod>(),
            It.IsAny<string>(),
            It.IsAny<IDictionary<string, string?>>(),
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private void AssertRedirectsToNoSelectionError(RedirectToRouteResult? result)
    {
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        Assert.IsTrue(httpContext.Session.GetBooleanFlag(SessionConstants.NoSelectionError));
    }

    private ReasonForRejectionController BuildController()
    {
        return new ReasonForRejectionController(apiService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    private static ReasonForRejectionFormModel BuildModel(string? reason)
    {
        return new ReasonForRejectionFormModel
        {
            RunId = RunId,
            Reason = reason
        };
    }

    private static CalculatorRunDto BuildRun()
    {
        return new CalculatorRunDto
        {
            RunId = RunId,
            RunName = RunName,
            RunClassification = RunClassification.None,
            CalculationRunStatus = CalculationRunStatus.None,
            RelativeYear = new RelativeYear(RelativeYearValue),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "Test User",
            BillingRunStatus = BillingRunStatus.None
        };
    }
}
