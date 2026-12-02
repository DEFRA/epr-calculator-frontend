using System.Net;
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
using Microsoft.Extensions.Logging;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Controllers;

[TestClass]
public class AcceptRejectConfirmationControllerTests
{
    private const int RunId = 345;
    private const string RunName = "October recalculation";
    private const string Reason = "Invalid billing data";

    private Mock<IEprCalculatorApiService> apiService = null!;
    private DefaultHttpContext httpContext = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();
        apiService
            .Setup(service => service.GetCalculatorRun(RunId))
            .ReturnsAsync(new CalculatorRunDto { RunId = RunId, RunName = RunName, RelativeYear = new RelativeYear(2026) });
        httpContext = new DefaultHttpContext { Session = new MockHttpSession() };
        ARJourneySessionHelper.AddToSession(httpContext.Session, [11, 22, 33]);
        httpContext.Session.SetString(SessionConstants.RejectionReason, Reason);
    }

    [TestMethod]
    public async Task IndexAsync_WithSelectionAndReason_ReturnsConfirmationViewDescribingTheRejection()
    {
        // Act
        var result = await BuildController().IndexAsync(RunId) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.AcceptRejectConfirmationIndex, result.ViewName);
        Assert.AreEqual(
            new RejectionViewModel
            {
                RunId = RunId,
                RunName = RunName,
                RelativeYear = new RelativeYear(2026),
                OrganisationCount = 3,
                Reason = Reason
            },
            result.Model);
    }

    [TestMethod]
    public async Task IndexAsync_WhenNothingSelected_RedirectsToBillingInstructionsWithNoSelectionError()
    {
        // Arrange
        ARJourneySessionHelper.ClearAllFromSession(httpContext.Session);

        // Act
        var result = await BuildController().IndexAsync(RunId) as RedirectToRouteResult;

        // Assert
        AssertRedirectsToNoSelectionError(result);
    }

    [TestMethod]
    public async Task IndexAsync_WhenNoReasonGiven_RedirectsToReasonForRejection()
    {
        // Arrange
        httpContext.Session.Remove(SessionConstants.RejectionReason);

        // Act
        var result = await BuildController().IndexAsync(RunId) as RedirectToActionResult;

        // Assert
        AssertRedirectsToReasonForRejection(result);
    }

    [TestMethod]
    public async Task IndexAsync_RunNotFound_RedirectsToStandardError()
    {
        // Arrange
        apiService.Setup(service => service.GetCalculatorRun(RunId)).ReturnsAsync((CalculatorRunDto?)null);

        // Act
        var result = await BuildController().IndexAsync(RunId) as RedirectToActionResult;

        // Assert
        AssertRedirectsToStandardError(result);
    }

    [TestMethod]
    public async Task Submit_WhenSaved_RejectsSelectionWithReasonAndRedirectsToSuccess()
    {
        // Arrange
        ProducerBillingInstructionsHttpPutRequestDto? actualBody = null;
        SetupPutResponse(HttpStatusCode.OK, body => actualBody = body);

        // Act
        var result = await BuildController().Submit(RunId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(nameof(AcceptRejectConfirmationController.Success), result.ActionName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);

        Assert.IsNotNull(actualBody);
        CollectionAssert.AreEquivalent(new[] { 11, 22, 33 }, actualBody.OrganisationIds.ToArray());
        Assert.AreEqual(nameof(BillingStatus.Rejected), actualBody.Status);
        Assert.AreEqual(Reason, actualBody.ReasonForRejection);
        apiService.Verify(service => service.CallApi(
            HttpMethod.Put,
            $"v2/producerBillingInstructions/{RunId}",
            It.IsAny<IDictionary<string, string?>>(),
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Submit_WhenSaved_ClearsSelectionAndReasonAndRecordsSuccess()
    {
        // Arrange
        SetupPutResponse(HttpStatusCode.OK);

        // Act
        await BuildController().Submit(RunId);

        // Assert
        Assert.AreEqual(0, ARJourneySessionHelper.GetFromSession(httpContext.Session).Count);
        Assert.IsNull(httpContext.Session.GetString(SessionConstants.RejectionReason));
        Assert.AreEqual(
            new BillingDecisionSuccessViewModel { Status = BillingStatus.Rejected, Count = 3 },
            httpContext.Session.GetObject<BillingDecisionSuccessViewModel>(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public async Task Submit_WhenOneOrganisationRejected_RecordsItsIdAndName()
    {
        // Arrange
        ARJourneySessionHelper.ClearAllFromSession(httpContext.Session);
        ARJourneySessionHelper.AddToSession(httpContext.Session, [123456]);
        ARJourneySessionHelper.AddNamesToSession(httpContext.Session, [KeyValuePair.Create(123456, "Global Solutions Inc.")]);
        SetupPutResponse(HttpStatusCode.OK);

        // Act
        await BuildController().Submit(RunId);

        // Assert
        Assert.AreEqual(
            new BillingDecisionSuccessViewModel { Status = BillingStatus.Rejected, Count = 1, OrganisationId = 123456, OrganisationName = "Global Solutions Inc." },
            httpContext.Session.GetObject<BillingDecisionSuccessViewModel>(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public async Task Submit_WhenApiFails_RedirectsToErrorAndKeepsSelectionAndReason()
    {
        // Arrange
        SetupPutResponse(HttpStatusCode.BadRequest);

        // Act
        var result = await BuildController().Submit(RunId) as RedirectToActionResult;

        // Assert
        AssertRedirectsToStandardError(result);
        CollectionAssert.AreEquivalent(new[] { 11, 22, 33 }, ARJourneySessionHelper.GetFromSession(httpContext.Session).ToArray());
        Assert.AreEqual(Reason, httpContext.Session.GetString(SessionConstants.RejectionReason));
        Assert.IsFalse(httpContext.Session.Keys.Contains(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public async Task Submit_WhenNothingSelected_RedirectsWithNoSelectionErrorWithoutCallingApi()
    {
        // Arrange
        ARJourneySessionHelper.ClearAllFromSession(httpContext.Session);

        // Act
        var result = await BuildController().Submit(RunId) as RedirectToRouteResult;

        // Assert
        AssertRedirectsToNoSelectionError(result);
        VerifyApiNotCalled();
    }

    [TestMethod]
    public async Task Submit_WhenNoReasonGiven_RedirectsToReasonForRejectionWithoutCallingApi()
    {
        // Arrange
        httpContext.Session.Remove(SessionConstants.RejectionReason);

        // Act
        var result = await BuildController().Submit(RunId) as RedirectToActionResult;

        // Assert
        AssertRedirectsToReasonForRejection(result);
        VerifyApiNotCalled();
    }

    [TestMethod]
    public void Success_WhenRejectionRecorded_ShowsHowManyOrganisationsWereRejectedAndKeepsItForTheBanner()
    {
        // Arrange
        httpContext.Session.SetObject(
            SessionConstants.BillingDecisionSuccess,
            new BillingDecisionSuccessViewModel { Status = BillingStatus.Rejected, Count = 3705 });

        // Act
        var result = BuildController().Success(RunId) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.RejectionSuccess, result.ViewName);
        var model = result.Model as RejectionSuccessViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(RunId, model.RunId);
        Assert.AreEqual("3,705 organisations", model.OrganisationCountText);
        Assert.IsTrue(httpContext.Session.Keys.Contains(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public void Success_WhenNoRejectionRecorded_RedirectsToBillingInstructions()
    {
        // Act
        var result = BuildController().Success(RunId) as RedirectToRouteResult;

        // Assert
        AssertRedirectsToBillingInstructions(result);
    }

    [TestMethod]
    public void Done_RemovesRecordedSuccessAndRedirectsToBillingInstructions()
    {
        // Arrange
        httpContext.Session.SetObject(
            SessionConstants.BillingDecisionSuccess,
            new BillingDecisionSuccessViewModel { Status = BillingStatus.Rejected, Count = 3 });

        // Act
        var result = BuildController().Done(RunId) as RedirectToRouteResult;

        // Assert
        AssertRedirectsToBillingInstructions(result);
        Assert.IsFalse(httpContext.Session.Keys.Contains(SessionConstants.BillingDecisionSuccess));
    }

    private void SetupPutResponse(HttpStatusCode statusCode, Action<ProducerBillingInstructionsHttpPutRequestDto?>? captureBody = null)
    {
        apiService.Setup(service => service.CallApi(
                It.IsAny<HttpMethod>(),
                It.IsAny<string>(),
                It.IsAny<IDictionary<string, string?>>(),
                It.IsAny<object>(),
                It.IsAny<CancellationToken>()))
            .Callback<HttpMethod, string, IDictionary<string, string?>?, object?, CancellationToken>((_, _, _, body, _) =>
                captureBody?.Invoke(body as ProducerBillingInstructionsHttpPutRequestDto))
            .ReturnsAsync(new HttpResponseMessage(statusCode));
    }

    private void VerifyApiNotCalled()
    {
        apiService.Verify(service => service.CallApi(
            It.IsAny<HttpMethod>(),
            It.IsAny<string>(),
            It.IsAny<IDictionary<string, string?>>(),
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private static void AssertRedirectsToStandardError(RedirectToActionResult? result)
    {
        Assert.IsNotNull(result);
        Assert.AreEqual("Index", result.ActionName);
        Assert.AreEqual("StandardError", result.ControllerName);
    }

    private static void AssertRedirectsToReasonForRejection(RedirectToActionResult? result)
    {
        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.Index, result.ActionName);
        Assert.AreEqual(ControllerNames.ReasonForRejectionController, result.ControllerName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    private static void AssertRedirectsToBillingInstructions(RedirectToRouteResult? result)
    {
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    private void AssertRedirectsToNoSelectionError(RedirectToRouteResult? result)
    {
        AssertRedirectsToBillingInstructions(result);
        Assert.IsTrue(httpContext.Session.GetBooleanFlag(SessionConstants.NoSelectionError));
    }

    private AcceptRejectConfirmationController BuildController()
    {
        return new AcceptRejectConfirmationController(apiService.Object, new Mock<ILogger<AcceptRejectConfirmationController>>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }
}
