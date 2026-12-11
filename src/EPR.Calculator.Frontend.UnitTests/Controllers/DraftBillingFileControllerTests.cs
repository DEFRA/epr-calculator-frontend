using System.Net;
using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Controllers;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Controllers;

[TestClass]
public class DraftBillingFileControllerTests
{
    private const int RunId = 12;

    private Mock<IEprCalculatorApiService> apiService = null!;
    private DraftBillingFileController controller = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();
        controller = new DraftBillingFileController(apiService.Object, NullLogger<DraftBillingFileController>.Instance);

        SetupRun(BuildRun());
        SetupDecisions(BuildDecisions());
        apiService
            .Setup(s => s.CallApi(HttpMethod.Put, $"v1/producerBillingInstructionsAccept/{RunId}", null, null, default))
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.Accepted));
    }

    [TestMethod]
    public async Task Check_WhenEveryInstructionHasADecision_ShowsTheRunAndItsDecisions()
    {
        // Act
        var result = await controller.Check(RunId, new DraftBillingFileJourneyModel()) as ViewResult;

        // Assert
        var model = result?.Model as CheckBillingDecisionsViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(RunId, model.Run.RunId);
        Assert.AreEqual(2008, model.Decisions.Accepted);
        Assert.AreEqual(3, model.Decisions.Rejected);
        Assert.AreEqual(1697, model.Decisions.NoAction);
        Assert.AreEqual(3708, model.Decisions.Organisations);
    }

    [TestMethod]
    public async Task Check_KeepsTheBillingInstructionsSearchFiltersAndPageForTheLinksBack()
    {
        // Arrange
        var billingInstructions = new DraftBillingFileJourneyModel
        {
            OrganisationId = 900007,
            BillingInstructions = [BillingInstruction.Delta],
            BillingStatuses = [BillingStatus.Accepted],
            Page = 3,
            PageSize = 25
        };

        // Act
        var result = await controller.Check(RunId, billingInstructions) as ViewResult;

        // Assert
        var routeValues = (result?.Model as CheckBillingDecisionsViewModel)?.Journey.GetBillingInstructionsRouteValues(RunId);
        Assert.IsNotNull(routeValues);
        Assert.AreEqual(RunId, routeValues["runId"]);
        Assert.AreEqual(900007, routeValues[nameof(BillingInstructionsIndexModel.OrganisationId)]);
        CollectionAssert.AreEqual(new[] { BillingInstruction.Delta }, (BillingInstruction[])routeValues[nameof(BillingInstructionsIndexModel.BillingInstructions)]!);
        CollectionAssert.AreEqual(new[] { BillingStatus.Accepted }, (BillingStatus[])routeValues[nameof(BillingInstructionsIndexModel.BillingStatuses)]!);
        Assert.AreEqual(3, routeValues["page"]);
        Assert.AreEqual(25, routeValues["pageSize"]);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "First draft")]
    [DataRow(true, DisplayName = "Out of date draft")]
    public async Task Check_IsAnUpdateWhenADraftAlreadyExists(bool hasDraft)
    {
        // Arrange
        SetupRun(hasDraft ? BuildRunWithOutOfDateDraft() : BuildRun());

        // Act
        var result = await controller.Check(RunId, new DraftBillingFileJourneyModel()) as ViewResult;

        // Assert
        Assert.AreEqual(hasDraft, (result?.Model as CheckBillingDecisionsViewModel)?.IsUpdate);
    }

    [TestMethod]
    [DataRow(1, 2008, DisplayName = "Some instructions are still pending")]
    [DataRow(0, 0, DisplayName = "No instruction has been accepted")]
    public async Task Check_WhenTheDraftCannotBeGeneratedYet_ReturnsToBillingInstructions(int pending, int accepted)
    {
        // Arrange
        SetupDecisions(BuildDecisions(pending: pending, accepted: accepted));
        var billingInstructions = new DraftBillingFileJourneyModel { BillingStatuses = [BillingStatus.Pending], Page = 2 };

        // Act
        var result = await controller.Check(RunId, billingInstructions) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        Assert.AreEqual(2, result.RouteValues["page"]);
        CollectionAssert.AreEqual(new[] { BillingStatus.Pending }, (BillingStatus[])result.RouteValues[nameof(BillingInstructionsIndexModel.BillingStatuses)]!);
    }

    [TestMethod]
    public async Task Check_WhenTheRunIsNotAnOfficialRun_ShowsTheErrorPage()
    {
        // Arrange
        SetupRun(BuildRun(RunClassification.Test));

        // Act
        var result = await controller.Check(RunId, new DraftBillingFileJourneyModel()) as RedirectToActionResult;

        // Assert
        Assert.AreEqual("StandardError", result?.ControllerName);
    }

    [TestMethod]
    [DataRow(BillingRunStatus.Completed, true, true, DisplayName = "The billing file is already shared")]
    [DataRow(BillingRunStatus.Completed, false, true, DisplayName = "The draft is up to date")]
    [DataRow(BillingRunStatus.Started, false, false, DisplayName = "A draft is already generating")]
    public async Task Check_WhenTheDraftCannotBeGenerated_GoesToCalculationDetails(BillingRunStatus billingRunStatus, bool isShared, bool isLatest)
    {
        // Arrange
        SetupRun(BuildRun() with
        {
            BillingRunStatus = billingRunStatus,
            BillingFile = new CalculatorRunDto.BillingFileDto { IsShared = isShared, IsLatest = isLatest }
        });

        // Act
        var result = await controller.Check(RunId, new DraftBillingFileJourneyModel()) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.CalculationRunDetails, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public async Task Check_WhenTheRunIsNotFound_Throws()
    {
        // Arrange
        SetupRun(null);

        // Act & Assert
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => controller.Check(RunId, new DraftBillingFileJourneyModel()));
    }

    [TestMethod]
    public async Task Generate_StartsGeneratingTheDraftAndShowsTheGeneratingPage()
    {
        // Act
        var result = await controller.Generate(RunId, new DraftBillingFileJourneyModel()) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.DraftBillingFileGenerating, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        apiService.Verify(s => s.CallApi(HttpMethod.Put, $"v1/producerBillingInstructionsAccept/{RunId}", null, null, default), Times.Once);
    }

    [TestMethod]
    public async Task Generate_WhenTheDraftIsOutOfDate_ShowsTheUpdatingPage()
    {
        // Arrange
        SetupRun(BuildRunWithOutOfDateDraft());

        // Act
        var result = await controller.Generate(RunId, new DraftBillingFileJourneyModel()) as RedirectToRouteResult;

        // Assert
        Assert.AreEqual(RouteNames.DraftBillingFileUpdating, result?.RouteName);
        apiService.Verify(s => s.CallApi(HttpMethod.Put, $"v1/producerBillingInstructionsAccept/{RunId}", null, null, default), Times.Once);
    }

    [TestMethod]
    public async Task Generate_WhenTheDraftCannotBeGeneratedYet_DoesNotStartGenerating()
    {
        // Arrange
        SetupDecisions(BuildDecisions(pending: 1));

        // Act
        var result = await controller.Generate(RunId, new DraftBillingFileJourneyModel()) as RedirectToRouteResult;

        // Assert
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result?.RouteName);
        apiService.Verify(s => s.CallApi(HttpMethod.Put, It.IsAny<string>(), null, null, default), Times.Never);
    }

    [TestMethod]
    public async Task Generate_WhenTheRequestFails_ShowsTheErrorPageAndKeepsTheJourney()
    {
        // Arrange
        apiService
            .Setup(s => s.CallApi(HttpMethod.Put, $"v1/producerBillingInstructionsAccept/{RunId}", null, null, default))
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var journey = new DraftBillingFileJourneyModel { OrganisationId = 900007, Page = 3, PageSize = 25, FromCalculationDetails = true };

        // Act
        var result = await controller.Generate(RunId, journey) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.DraftBillingFileError, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        Assert.AreEqual(900007, result.RouteValues[nameof(journey.OrganisationId)]);
        Assert.AreEqual(3, result.RouteValues["page"]);
        Assert.AreEqual(25, result.RouteValues["pageSize"]);
        Assert.AreEqual(true, result.RouteValues[nameof(journey.FromCalculationDetails)]);
    }

    [TestMethod]
    public async Task Generate_WhenTheApiCannotBeReached_ShowsTheErrorPage()
    {
        // Arrange
        apiService.Setup(s => s.GetCalculatorRun(RunId)).ThrowsAsync(new HttpRequestException());

        // Act
        var result = await controller.Generate(RunId, new DraftBillingFileJourneyModel()) as RedirectToRouteResult;

        // Assert
        Assert.AreEqual(RouteNames.DraftBillingFileError, result?.RouteName);
    }

    [TestMethod]
    public async Task Generate_WhenTheUserNeedsToSignInAgain_LeavesItToTheSignInHandling()
    {
        // Arrange
        apiService
            .Setup(s => s.GetCalculatorRun(RunId))
            .ThrowsAsync(new MicrosoftIdentityWebChallengeUserException(new MsalUiRequiredException("code", "message"), []));

        // Act & Assert
        await Assert.ThrowsExceptionAsync<MicrosoftIdentityWebChallengeUserException>(() => controller.Generate(RunId, new DraftBillingFileJourneyModel()));
    }

    [TestMethod]
    public async Task Retry_WhenGeneratingFailed_StartsGeneratingAgainAndShowsCalculationDetails()
    {
        // Arrange
        SetupRun(BuildRun() with { BillingRunStatus = BillingRunStatus.Errored });

        // Act
        var result = await controller.Retry(RunId) as RedirectToRouteResult;

        // Assert
        Assert.AreEqual(RouteNames.CalculationRunDetails, result?.RouteName);
        apiService.Verify(s => s.CallApi(HttpMethod.Put, $"v1/producerBillingInstructionsAccept/{RunId}", null, null, default), Times.Once);
    }

    [TestMethod]
    public async Task Retry_WhenGeneratingHasNotFailed_ShowsCalculationDetailsWithoutStartingGenerating()
    {
        // Arrange
        SetupRun(BuildRun() with { BillingRunStatus = BillingRunStatus.Started, BillingRunStartedAt = DateTime.UtcNow });

        // Act
        var result = await controller.Retry(RunId) as RedirectToRouteResult;

        // Assert
        Assert.AreEqual(RouteNames.CalculationRunDetails, result?.RouteName);
        apiService.Verify(s => s.CallApi(HttpMethod.Put, It.IsAny<string>(), null, null, default), Times.Never);
    }

    [TestMethod]
    public async Task Retry_WhenTheRequestFails_ShowsTheErrorPageWithALinkBackToCalculationDetails()
    {
        // Arrange
        SetupRun(BuildRun() with { BillingRunStatus = BillingRunStatus.Errored });
        apiService
            .Setup(s => s.CallApi(HttpMethod.Put, $"v1/producerBillingInstructionsAccept/{RunId}", null, null, default))
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.InternalServerError));

        // Act
        var result = await controller.Retry(RunId) as RedirectToRouteResult;

        // Assert
        Assert.AreEqual(RouteNames.DraftBillingFileError, result?.RouteName);
        Assert.AreEqual(true, result?.RouteValues![nameof(DraftBillingFileJourneyModel.FromCalculationDetails)]);
    }

    [TestMethod]
    public void Error_KeepsTheJourneyWithoutCallingTheApi()
    {
        // Arrange
        apiService.Invocations.Clear();
        var journey = new DraftBillingFileJourneyModel { Page = 3 };

        // Act
        var result = controller.Error(RunId, journey) as ViewResult;

        // Assert
        var model = result?.Model as DraftBillingFileErrorViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(RunId, model.RunId);
        Assert.AreSame(journey, model.Journey);
        apiService.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Generating_ShowsTheRunAndItsDecisions()
    {
        // Act
        var result = await controller.Generating(RunId) as ViewResult;

        // Assert
        var model = result?.Model as DraftBillingFileGeneratingViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(RunId, model.Run.RunId);
        Assert.AreEqual(3708, model.Decisions.Organisations);
        Assert.IsFalse(model.IsUpdate);
    }

    [TestMethod]
    public async Task Updating_ShowsTheRunAndItsDecisionsAsAnUpdate()
    {
        // Act
        var result = await controller.Updating(RunId) as ViewResult;

        // Assert
        var model = result?.Model as DraftBillingFileGeneratingViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual("Generating", result!.ViewName);
        Assert.AreEqual(3708, model.Decisions.Organisations);
        Assert.IsTrue(model.IsUpdate);
    }

    private static CalculatorRunDto BuildRunWithOutOfDateDraft() => BuildRun() with
    {
        BillingRunStatus = BillingRunStatus.Completed,
        BillingFile = new CalculatorRunDto.BillingFileDto { IsLatest = false }
    };

    private static CalculatorRunDto BuildRun(RunClassification classification = RunClassification.Initial) => new()
    {
        RunId = RunId,
        RunName = "November initial",
        RelativeYear = new RelativeYear(2026),
        RunClassification = classification,
        CalculationRunStatus = CalculationRunStatus.Completed,
        BillingRunStatus = BillingRunStatus.None
    };

    private static ProducerBillingInstructionsResponseDto BuildDecisions(int pending = 0, int accepted = 2008) => new()
    {
        CalculatorRunId = RunId,
        TotalAcceptedRecords = accepted,
        TotalRejectedRecords = 3,
        TotalNoactionRecords = 1697,
        TotalPendingRecords = pending
    };

    private void SetupRun(CalculatorRunDto? run) =>
        apiService.Setup(s => s.GetCalculatorRun(RunId)).ReturnsAsync(run);

    private void SetupDecisions(ProducerBillingInstructionsResponseDto decisions) =>
        apiService.Setup(s => s.GetBillingDecisions(RunId)).ReturnsAsync(BillingDecisionsViewModel.From(decisions));
}
