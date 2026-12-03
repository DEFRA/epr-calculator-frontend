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
    private Mock<IBillingDecisionService> decisionService = null!;
    private DefaultHttpContext httpContext = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();
        apiService
            .Setup(service => service.GetCalculatorRun(RunId))
            .ReturnsAsync(new CalculatorRunDto { RunId = RunId, RunName = RunName, RelativeYear = new RelativeYear(2026) });
        decisionService = new Mock<IBillingDecisionService>();
        SetupDecisionSaved(true);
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
    public async Task IndexAsync_WhenNothingSelected_RedirectsToBillingInstructionsWithoutError()
    {
        // Arrange
        ARJourneySessionHelper.ClearAllFromSession(httpContext.Session);

        // Act
        var result = await BuildController().IndexAsync(RunId) as RedirectToRouteResult;

        // Assert
        AssertRedirectsToBillingInstructions(result);
        Assert.IsFalse(httpContext.Session.GetBooleanFlag(SessionConstants.NoSelectionError));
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
        // Act
        var result = await BuildController().Submit(RunId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(nameof(AcceptRejectConfirmationController.Success), result.ActionName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        decisionService.Verify(
            service => service.SaveAsync(
                RunId,
                It.Is<IEnumerable<int>>(ids => ids.OrderBy(id => id).SequenceEqual(new[] { 11, 22, 33 })),
                BillingStatus.Rejected,
                Reason),
            Times.Once);
    }

    [TestMethod]
    public async Task Submit_WhenSaved_ClearsSelectionAndReasonAndRecordsSuccessForTheRun()
    {
        // Act
        await BuildController().Submit(RunId);

        // Assert
        Assert.AreEqual(0, ARJourneySessionHelper.GetFromSession(httpContext.Session).Count);
        Assert.IsNull(httpContext.Session.GetString(SessionConstants.RejectionReason));
        Assert.AreEqual(
            new BillingDecisionSuccessViewModel { RunId = RunId, Status = BillingStatus.Rejected, Count = 3 },
            httpContext.Session.GetObject<BillingDecisionSuccessViewModel>(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public async Task Submit_WhenSaveFails_RedirectsToErrorAndKeepsSelectionAndReason()
    {
        // Arrange
        SetupDecisionSaved(false);

        // Act
        var result = await BuildController().Submit(RunId) as RedirectToActionResult;

        // Assert
        AssertRedirectsToStandardError(result);
        CollectionAssert.AreEquivalent(new[] { 11, 22, 33 }, ARJourneySessionHelper.GetFromSession(httpContext.Session).ToArray());
        Assert.AreEqual(Reason, httpContext.Session.GetString(SessionConstants.RejectionReason));
        Assert.IsFalse(httpContext.Session.Keys.Contains(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public async Task Submit_WhenNothingSelected_RedirectsWithNoSelectionErrorWithoutSaving()
    {
        // Arrange
        ARJourneySessionHelper.ClearAllFromSession(httpContext.Session);

        // Act
        var result = await BuildController().Submit(RunId) as RedirectToRouteResult;

        // Assert
        AssertRedirectsToBillingInstructions(result);
        Assert.IsTrue(httpContext.Session.GetBooleanFlag(SessionConstants.NoSelectionError));
        VerifyNothingSaved();
    }

    [TestMethod]
    public async Task Submit_WhenNoReasonGiven_RedirectsToReasonForRejectionWithoutSaving()
    {
        // Arrange
        httpContext.Session.Remove(SessionConstants.RejectionReason);

        // Act
        var result = await BuildController().Submit(RunId) as RedirectToActionResult;

        // Assert
        AssertRedirectsToReasonForRejection(result);
        VerifyNothingSaved();
    }

    [TestMethod]
    public void Success_WhenRejectionRecordedForTheRun_ShowsHowManyOrganisationsWereRejectedAndKeepsItForTheBanner()
    {
        // Arrange
        RecordSuccessFor(RunId);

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
    public void Success_WhenRejectionRecordedForAnotherRun_RedirectsToBillingInstructions()
    {
        // Arrange
        RecordSuccessFor(RunId + 1);

        // Act
        var result = BuildController().Success(RunId) as RedirectToRouteResult;

        // Assert
        AssertRedirectsToBillingInstructions(result);
    }

    [TestMethod]
    public void Done_RemovesRecordedSuccessAndRedirectsToBillingInstructions()
    {
        // Arrange
        RecordSuccessFor(RunId);

        // Act
        var result = BuildController().Done(RunId)as RedirectToActionResult;

        // Assert
        AssertRedirectsToDesignatedRunWithBillingFileController(result);
        Assert.IsFalse(httpContext.Session.Keys.Contains(SessionConstants.BillingDecisionSuccess));
    }

    private void RecordSuccessFor(int runId)
    {
        httpContext.Session.SetObject(
            SessionConstants.BillingDecisionSuccess,
            new BillingDecisionSuccessViewModel { RunId = runId, Status = BillingStatus.Rejected, Count = 3705 });
    }

    private void SetupDecisionSaved(bool saved)
    {
        decisionService
            .Setup(service => service.SaveAsync(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<BillingStatus>(), It.IsAny<string?>()))
            .ReturnsAsync(saved);
    }

    private void VerifyNothingSaved()
    {
        decisionService.Verify(
            service => service.SaveAsync(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<BillingStatus>(), It.IsAny<string?>()),
            Times.Never);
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

    private static void AssertRedirectsToDesignatedRunWithBillingFileController(RedirectToActionResult? result)
    {
        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.Index, result.ActionName);
        Assert.AreEqual(ControllerNames.CalculationRunOverview, result.ControllerName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    private AcceptRejectConfirmationController BuildController()
    {
        return new AcceptRejectConfirmationController(
            apiService.Object,
            decisionService.Object,
            new Mock<ILogger<AcceptRejectConfirmationController>>().Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }
}
