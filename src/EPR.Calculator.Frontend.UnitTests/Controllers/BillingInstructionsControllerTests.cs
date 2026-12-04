using System.Net;
using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Controllers;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Extensions;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Mappers;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.UnitTests.Mocks;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Newtonsoft.Json;

namespace EPR.Calculator.Frontend.UnitTests.Controllers;

[TestClass]
public class BillingInstructionsControllerTests
{
    private const int RunId = 1;
    private BillingInstructionsController controller = null!;
    private Mock<ILogger<BillingInstructionsController>> mockLogger = null!;
    private Mock<IBillingInstructionsMapper> mockMapper = null!;
    private Mock<IBillingDecisionService> mockDecisionService = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        mockLogger = new Mock<ILogger<BillingInstructionsController>>();
        mockMapper = new Mock<IBillingInstructionsMapper>();
        mockDecisionService = new Mock<IBillingDecisionService>();
        SetupDecisionSaved(true);
        controller = BuildController();
    }

    [TestMethod]
    public async Task IndexAsync_WhenRunIdIsNotPositive_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

        // Act & Assert
        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() => controller.IndexAsync(-1, request));
    }

    [TestMethod]
    public async Task IndexAsync_WhenApiReturnsNonSuccess_ThrowsHttpRequestExceptionWithDetails()
    {
        // Arrange
        const string errorContent = "API failure response";
        var apiService = TestMockUtils.BuildMockApiService(HttpStatusCode.InternalServerError, errorContent).Object;
        var controllerUnderTest = BuildController(apiService);
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

        // Act
        var act = async () => await controllerUnderTest.IndexAsync(RunId, request);

        // Assert
        var exception = await Assert.ThrowsExceptionAsync<HttpRequestException>(act);
        StringAssert.Contains(exception.Message, $"BillingInstructions API call failed for run {RunId}");
        StringAssert.Contains(exception.Message, "InternalServerError");
        StringAssert.Contains(exception.Message, errorContent);
    }

    [TestMethod]
    public async Task IndexAsync_WhenApiSucceeds_ReturnsViewWithMapperResult()
    {
        // Arrange
        var expectedViewModel = CreateViewModel();
        SetupMapperReturns(expectedViewModel);
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData());
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

        // Act
        var result = await controllerUnderTest.IndexAsync(RunId, request) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreSame(expectedViewModel, result.Model);
    }

    [TestMethod]
    public async Task IndexAsync_MapsApiResponseAndRequestToViewModel()
    {
        // Arrange
        var billingData = CreateBillingData();
        SetupMapperReturns(CreateViewModel());
        var controllerUnderTest = BuildController(HttpStatusCode.OK, billingData);
        var request = new BillingInstructionsIndexModel { Page = 2, PageSize = 25 };

        // Act
        await controllerUnderTest.IndexAsync(RunId, request);

        // Assert
        mockMapper.Verify(
            m => m.MapToViewModel(
                It.Is<ProducerBillingInstructionsResponseDto>(dto =>
                    dto.CalculatorRunId == billingData.CalculatorRunId &&
                    dto.TotalRecords == billingData.TotalRecords &&
                    dto.RunName == billingData.RunName &&
                    dto.Records[0].ProducerId == billingData.Records[0].ProducerId),
                It.Is<BillingInstructionsIndexModel>(r =>
                    r.Page == request.Page && r.PageSize == request.PageSize),
                false,
                false),
            Times.Once);
    }

    [TestMethod]
    public async Task IndexAsync_WhenSelectAllIsSet_AddsMappedProducerIdsToSession()
    {
        // Arrange
        var producerIds = new List<int> { 101, 102 };
        ISession session = new MockHttpSession();
        session.SetString(SessionConstants.IsSelectAll, "true");
        SetupMapperReturns(CreateViewModel(producerIds: producerIds));
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData(), session);
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

        // Act
        await controllerUnderTest.IndexAsync(RunId, request);

        // Assert
        var stored = session.GetObject<IEnumerable<int>>(SessionConstants.ProducerIds);
        Assert.IsNotNull(stored);
        CollectionAssert.AreEquivalent(producerIds, stored.ToList());
    }

    [TestMethod]
    public async Task IndexAsync_WhenRowsOnPageAreSelected_MarksThemSelectedAndRecordsNames()
    {
        // Arrange
        ISession session = new MockHttpSession();
        session.SetObject(SessionConstants.ProducerIds, new List<int> { 123, 456 });
        var named = new Organisation { OrganisationId = 123, OrganisationName = "Test Producer" };
        var unnamed = new Organisation { OrganisationId = 456, OrganisationName = null };
        var notSelected = new Organisation { OrganisationId = 789, OrganisationName = "Other Producer" };
        var viewModel = CreateViewModel(selectedRows: [named, unnamed, notSelected]);
        SetupMapperReturns(viewModel);
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData(), session);
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

        // Act
        await controllerUnderTest.IndexAsync(RunId, request);

        // Assert
        Assert.IsTrue(named.IsSelected);
        Assert.IsTrue(unnamed.IsSelected);
        Assert.IsFalse(notSelected.IsSelected);

        // Every record returned by the API (producer 123) is selected, so the page counts as selected.
        Assert.IsTrue(viewModel.OrganisationSelections.SelectPage);
        Assert.AreEqual("true", session.GetString(SessionConstants.IsSelectAllPage));

        Assert.AreEqual("Test Producer", ARJourneySessionHelper.GetNameFromSession(session, 123));
        Assert.IsNull(ARJourneySessionHelper.GetNameFromSession(session, 456));
        Assert.IsNull(ARJourneySessionHelper.GetNameFromSession(session, 789));
    }

    [TestMethod]
    public async Task IndexAsync_WhenNothingInSession_DoesNotShowBannerOrError()
    {
        // Arrange
        SetupMapperReturns(CreateViewModel());
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData());
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

        // Act
        var result = await controllerUnderTest.IndexAsync(RunId, request) as ViewResult;

        // Assert
        var model = result?.Model as BillingInstructionsViewModel;
        Assert.IsNotNull(model);
        Assert.IsNull(model.DecisionSuccess);
        Assert.IsFalse(model.HasNoSelectionError);
    }

    [TestMethod]
    public async Task IndexAsync_WhenDecisionSuccessInSession_PassesItToViewAndRemovesIt()
    {
        // Arrange
        ISession session = new MockHttpSession();
        var decisionSuccess = new BillingDecisionSuccessViewModel { RunId = RunId, Status = BillingStatus.Accepted, Count = 1, OrganisationId = 123, OrganisationName = "Test Producer" };
        session.SetObject(SessionConstants.BillingDecisionSuccess, decisionSuccess);
        SetupMapperReturns(CreateViewModel());
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData(), session);
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

        // Act
        var result = await controllerUnderTest.IndexAsync(RunId, request) as ViewResult;

        // Assert
        var model = result?.Model as BillingInstructionsViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(decisionSuccess, model.DecisionSuccess);

        // Removed so the banner is not shown again on refresh or return.
        Assert.IsFalse(session.Keys.Contains(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public async Task IndexAsync_WhenDecisionSuccessIsForAnotherRun_DoesNotShowItButRemovesIt()
    {
        // Arrange
        ISession session = new MockHttpSession();
        session.SetObject(
            SessionConstants.BillingDecisionSuccess,
            new BillingDecisionSuccessViewModel { RunId = RunId + 1, Status = BillingStatus.Rejected, Count = 3 });
        SetupMapperReturns(CreateViewModel());
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData(), session);
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

        // Act
        var result = await controllerUnderTest.IndexAsync(RunId, request) as ViewResult;

        // Assert
        var model = result?.Model as BillingInstructionsViewModel;
        Assert.IsNotNull(model);
        Assert.IsNull(model.DecisionSuccess);
        Assert.IsFalse(session.Keys.Contains(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public async Task IndexAsync_WhenNoSelectionErrorInSession_PassesItToViewAndRemovesIt()
    {
        // Arrange
        ISession session = new MockHttpSession();
        session.SetBooleanFlag(SessionConstants.NoSelectionError, true);
        SetupMapperReturns(CreateViewModel());
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData(), session);
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

        // Act
        var result = await controllerUnderTest.IndexAsync(RunId, request) as ViewResult;

        // Assert
        var model = result?.Model as BillingInstructionsViewModel;
        Assert.IsNotNull(model);
        Assert.IsTrue(model.HasNoSelectionError);
        Assert.IsFalse(session.Keys.Contains(SessionConstants.NoSelectionError));
    }

    [TestMethod]
    [DataRow("a", null)]
    [DataRow("99999999999", null)]
    [DataRow("0", 0)]
    [DataRow("-1", -1)]
    public async Task IndexAsync_WhenSearchIsNotAValidId_ShowsNoOrganisations(string searchText, int? organisationId)
    {
        // Arrange
        var viewModel = CreateViewModel();
        SetupMapperReturns(viewModel);
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData());
        controllerUnderTest.ModelState.SetModelValue(nameof(BillingInstructionsIndexModel.OrganisationId), searchText, searchText);
        var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10, OrganisationId = organisationId };

        // Act
        await controllerUnderTest.IndexAsync(RunId, request, search: true);

        // Assert
        Assert.AreEqual(searchText, viewModel.InvalidOrganisationId);
        Assert.IsFalse(viewModel.HasEmptySearchError);
        mockMapper.Verify(
            m => m.MapToViewModel(
                It.Is<ProducerBillingInstructionsResponseDto>(dto =>
                    dto.Records.Count == 0 && !dto.AllProducerIds.Any() && dto.TotalRecords == 0 && dto.RunName == "Test Run"),
                It.Is<BillingInstructionsIndexModel>(r => r.OrganisationId == null),
                false,
                false),
            Times.Once);
    }

    [TestMethod]
    [DataRow(null, false, DisplayName = "No draft")]
    [DataRow(false, false, DisplayName = "Out of date draft")]
    [DataRow(true, true, DisplayName = "Up to date draft")]
    public async Task IndexAsync_ShowsWhetherTheDraftBillingFileIsUpToDate(bool? isLatest, bool expected)
    {
        // Arrange
        var viewModel = CreateViewModel();
        SetupMapperReturns(viewModel);
        var apiService = TestMockUtils.BuildMockApiService(HttpStatusCode.OK, JsonConvert.SerializeObject(CreateBillingData()));
        apiService
            .Setup(s => s.GetCalculatorRun(RunId))
            .ReturnsAsync(new CalculatorRunDto { BillingFile = isLatest is { } latest ? new CalculatorRunDto.BillingFileDto { IsLatest = latest } : null });

        // Act
        await BuildController(apiService.Object).IndexAsync(RunId, new BillingInstructionsIndexModel());

        // Assert
        Assert.AreEqual(expected, viewModel.IsDraftBillingFileUpToDate);
    }

    [TestMethod]
    public async Task IndexAsync_WhenTheBillingFileIsShared_RedirectsToCompletedRun()
    {
        // Arrange
        var apiService = TestMockUtils.BuildMockApiService(HttpStatusCode.OK, JsonConvert.SerializeObject(CreateBillingData()));
        apiService
            .Setup(s => s.GetCalculatorRun(RunId))
            .ReturnsAsync(new CalculatorRunDto { BillingFile = new CalculatorRunDto.BillingFileDto { IsLatest = true, IsShared = true } });

        // Act
        var result = await BuildController(apiService.Object).IndexAsync(RunId, new BillingInstructionsIndexModel()) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.Index, result.ActionName);
        Assert.AreEqual("CompletedRun", result.ControllerName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    [DataRow("", true, true)]
    [DataRow(" ", true, true)]
    [DataRow("", false, false)]
    [DataRow("123", true, false)]
    public async Task IndexAsync_ShowsEmptySearchErrorOnlyWhenSearchButtonUsed(string searchText, bool search, bool expectedError)
    {
        // Arrange
        var viewModel = CreateViewModel();
        SetupMapperReturns(viewModel);
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData());
        controllerUnderTest.ModelState.SetModelValue(nameof(BillingInstructionsIndexModel.OrganisationId), searchText, searchText);
        var request = new BillingInstructionsIndexModel
        {
            Page = 1,
            PageSize = 10,
            OrganisationId = int.TryParse(searchText, out var id) ? id : null
        };

        // Act
        await controllerUnderTest.IndexAsync(RunId, request, search);

        // Assert
        Assert.AreEqual(expectedError, viewModel.HasEmptySearchError);
        Assert.IsNull(viewModel.InvalidOrganisationId);
        mockMapper.Verify(
            m => m.MapToViewModel(
                It.Is<ProducerBillingInstructionsResponseDto>(dto => dto.Records.Count > 0),
                It.IsAny<BillingInstructionsIndexModel>(),
                false,
                false),
            Times.Once);
    }

    [TestMethod]
    public void ProcessSelection_RedirectsToIndexWithRunId()
    {
        // Arrange
        var selections = new OrganisationSelectionsViewModel();

        // Act
        var result = controller.ProcessSelection(RunId, selections) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.Index, result.ActionName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public void SelectAll_WhenSelected_SetsSessionFlagAndRedirects()
    {
        // Arrange
        ISession session = new MockHttpSession();
        var controllerUnderTest = BuildController(session: session);
        var model = new BillingInstructionsSelectModel
        {
            RunId = RunId,
            OrganisationSelections = new OrganisationSelectionsViewModel { SelectAll = true }
        };

        // Act
        var result = controllerUnderTest.SelectAll(model) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual(true.ToString(), session.GetString(SessionConstants.IsSelectAll));
    }

    [TestMethod]
    public void SelectAll_WhenDeselected_ClearsSelectionAndRedirects()
    {
        // Arrange
        ISession session = new MockHttpSession();
        session.SetObject(SessionConstants.ProducerIds, new List<int> { 1, 2, 3 });
        var controllerUnderTest = BuildController(session: session);
        var model = new BillingInstructionsSelectModel
        {
            RunId = RunId,
            OrganisationSelections = new OrganisationSelectionsViewModel { SelectAll = false }
        };

        // Act
        var result = controllerUnderTest.SelectAll(model) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual("false", session.GetString(SessionConstants.IsSelectAll));
        Assert.IsNull(session.GetObject<IEnumerable<int>>(SessionConstants.ProducerIds));
    }

    [TestMethod]
    public void SelectAll_PreservesFiltersInRedirectRoute()
    {
        // Arrange
        var controllerUnderTest = BuildController();
        var model = new BillingInstructionsSelectModel
        {
            RunId = RunId,
            OrganisationId = 42,
            BillingInstructions = [BillingInstruction.Initial],
            BillingStatuses = [BillingStatus.Rejected],
            OrganisationSelections = new OrganisationSelectionsViewModel { SelectAll = true }
        };

        // Act
        var result = controllerUnderTest.SelectAll(model) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(42, result.RouteValues![nameof(BillingInstructionsIndexModel.OrganisationId)]);
        CollectionAssert.AreEqual(
            new[] { BillingInstruction.Initial },
            (List<BillingInstruction>)result.RouteValues[nameof(BillingInstructionsIndexModel.BillingInstructions)]!);
        CollectionAssert.AreEqual(
            new[] { BillingStatus.Rejected },
            (List<BillingStatus>)result.RouteValues[nameof(BillingInstructionsIndexModel.BillingStatuses)]!);
    }

    [TestMethod]
    public async Task SelectAllPage_WhenPageSelected_AddsProducerIdsToSessionAndRedirects()
    {
        // Arrange
        ISession session = new MockHttpSession();
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData(), session);
        var model = new BillingInstructionsSelectModel
        {
            RunId = RunId,
            OrganisationSelections = new OrganisationSelectionsViewModel { SelectPage = true }
        };

        // Act
        var result = await controllerUnderTest.SelectAllPage(model) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual(true.ToString(), session.GetString(SessionConstants.IsSelectAllPage));
        Assert.AreEqual("true", session.GetString(SessionConstants.IsRedirected));

        var stored = session.GetObject<IEnumerable<int>>(SessionConstants.ProducerIds);
        Assert.IsNotNull(stored);
        CollectionAssert.AreEquivalent(new List<int> { 123 }, stored.ToList());
        Assert.AreEqual("Test Producer", ARJourneySessionHelper.GetNameFromSession(session, 123));
    }

    [TestMethod]
    public async Task SelectAllPage_WhenProducerNameIsMissing_SelectsProducerWithoutStoringName()
    {
        // Arrange
        ISession session = new MockHttpSession();
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData(producerName: null), session);
        var model = new BillingInstructionsSelectModel
        {
            RunId = RunId,
            OrganisationSelections = new OrganisationSelectionsViewModel { SelectPage = true }
        };

        // Act
        await controllerUnderTest.SelectAllPage(model);

        // Assert
        var stored = session.GetObject<IEnumerable<int>>(SessionConstants.ProducerIds);
        Assert.IsNotNull(stored);
        CollectionAssert.AreEquivalent(new List<int> { 123 }, stored.ToList());
        Assert.IsNull(ARJourneySessionHelper.GetNameFromSession(session, 123));
    }

    [TestMethod]
    public async Task SelectAllPage_WhenPageDeselected_ClearsProducerIdsFromSession()
    {
        // Arrange
        ISession session = new MockHttpSession();
        session.SetObject(SessionConstants.ProducerIds, new List<int> { 123, 999 });
        var controllerUnderTest = BuildController(HttpStatusCode.OK, CreateBillingData(), session);
        var model = new BillingInstructionsSelectModel
        {
            RunId = RunId,
            OrganisationSelections = new OrganisationSelectionsViewModel { SelectPage = false }
        };

        // Act
        var result = await controllerUnderTest.SelectAllPage(model) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("False", session.GetString(SessionConstants.IsSelectAllPage));
        Assert.IsNull(session.GetObject<IEnumerable<int>>(SessionConstants.ProducerIds));
    }

    [TestMethod]
    public void UpdateOrganisationSelection_WhenSelected_AddsToSessionAndReturnsOk()
    {
        // Arrange
        var orgDto = new BillingSelectionOrgDto { Id = 42, IsSelected = true, OrganisationName = "Acme Ltd" };

        // Act
        var result = controller.UpdateOrganisationSelectionAsync(orgDto) as OkObjectResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(StatusCodes.Status200OK, result.StatusCode);
        var stored = controller.HttpContext.Session.GetObject<IEnumerable<int>>(SessionConstants.ProducerIds);
        Assert.IsNotNull(stored);
        Assert.IsTrue(stored.Contains(42));
        Assert.AreEqual(
            "1 organisation selected: Acme Ltd (42)",
            result.Value!.GetType().GetProperty("summary")!.GetValue(result.Value));
    }

    [TestMethod]
    public void UpdateOrganisationSelection_WhenSelectedWithoutName_AddsIdOnly()
    {
        // Arrange
        var orgDto = new BillingSelectionOrgDto { Id = 42, IsSelected = true, OrganisationName = null };

        // Act
        var result = controller.UpdateOrganisationSelectionAsync(orgDto) as OkObjectResult;

        // Assert
        Assert.IsNotNull(result);
        var stored = controller.HttpContext.Session.GetObject<IEnumerable<int>>(SessionConstants.ProducerIds);
        Assert.IsNotNull(stored);
        Assert.IsTrue(stored.Contains(42));
        Assert.IsNull(ARJourneySessionHelper.GetNameFromSession(controller.HttpContext.Session, 42));
    }

    [TestMethod]
    public void UpdateOrganisationSelection_WhenDeselected_RemovesFromSessionAndUnsetsSelectAll()
    {
        // Arrange
        var session = controller.HttpContext.Session;
        session.SetObject(SessionConstants.ProducerIds, new List<int> { 99 });
        session.SetString(SessionConstants.IsSelectAll, "true");
        var orgDto = new BillingSelectionOrgDto { Id = 99, IsSelected = false };

        // Act
        var result = controller.UpdateOrganisationSelectionAsync(orgDto) as OkObjectResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(StatusCodes.Status200OK, result.StatusCode);
        var stored = session.GetObject<IEnumerable<int>>(SessionConstants.ProducerIds);
        Assert.IsFalse(stored != null && stored.Contains(99));
        Assert.AreEqual("False", session.GetString(SessionConstants.IsSelectAll));
    }

    [TestMethod]
    public void RejectSelected_RedirectsToReasonForRejection()
    {
        // Arrange
        const int testRunId = 46023;
        ARJourneySessionHelper.AddToSession(controller.HttpContext.Session, [1]);

        // Act
        var result = controller.RejectSelected(testRunId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ActionNames.Index, result.ActionName);
        Assert.AreEqual(ControllerNames.ReasonForRejectionController, result.ControllerName);
        Assert.AreEqual(testRunId, result.RouteValues!["runId"]);
    }

    [TestMethod]
    public void RejectSelected_ClearsReasonFromEarlierRejection()
    {
        // Arrange
        ARJourneySessionHelper.AddToSession(controller.HttpContext.Session, [1]);
        controller.HttpContext.Session.SetString(SessionConstants.RejectionReason, "Earlier reason");

        // Act
        controller.RejectSelected(RunId);

        // Assert
        Assert.IsFalse(controller.HttpContext.Session.Keys.Contains(SessionConstants.RejectionReason));
    }

    [TestMethod]
    public void RejectSelected_WhenNothingSelected_SetsNoSelectionErrorAndRedirectsToIndex()
    {
        // Act
        var result = controller.RejectSelected(RunId) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        Assert.IsTrue(controller.HttpContext.Session.GetBooleanFlag(SessionConstants.NoSelectionError));
    }

    [TestMethod]
    public async Task AcceptSelected_WhenNothingSelected_SetsNoSelectionErrorAndDoesNotSave()
    {
        // Arrange
        ISession session = new MockHttpSession();
        var controllerUnderTest = BuildController(session: session);

        // Act
        var result = await controllerUnderTest.AcceptSelected(RunId) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);
        Assert.IsTrue(session.GetBooleanFlag(SessionConstants.NoSelectionError));
        Assert.IsFalse(session.Keys.Contains(SessionConstants.BillingDecisionSuccess));
        mockDecisionService.Verify(
            service => service.SaveAsync(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<BillingStatus>(), It.IsAny<string?>()),
            Times.Never);
    }

    [TestMethod]
    public async Task AcceptSelected_WhenOrganisationsSelected_AcceptsThemAndRedirectsToIndex()
    {
        // Arrange
        ISession session = new MockHttpSession();
        ARJourneySessionHelper.AddToSession(session, [11, 22, 33]);
        var controllerUnderTest = BuildController(session: session);

        // Act
        var result = await controllerUnderTest.AcceptSelected(RunId) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues!["runId"]);

        mockDecisionService.Verify(
            service => service.SaveAsync(
                RunId,
                It.Is<IEnumerable<int>>(ids => ids.OrderBy(id => id).SequenceEqual(new[] { 11, 22, 33 })),
                BillingStatus.Accepted,
                null),
            Times.Once);

        Assert.AreEqual(0, ARJourneySessionHelper.GetFromSession(session).Count);
        Assert.AreEqual(
            new BillingDecisionSuccessViewModel { RunId = RunId, Status = BillingStatus.Accepted, Count = 3 },
            session.GetObject<BillingDecisionSuccessViewModel>(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public async Task AcceptSelected_WhenOneOrganisationSelected_RecordsItsIdAndName()
    {
        // Arrange
        ISession session = new MockHttpSession();
        ARJourneySessionHelper.AddToSession(session, [123456]);
        ARJourneySessionHelper.AddNamesToSession(session, [KeyValuePair.Create(123456, "Global Solutions Inc.")]);
        var controllerUnderTest = BuildController(session: session);

        // Act
        await controllerUnderTest.AcceptSelected(RunId);

        // Assert
        Assert.AreEqual(
            new BillingDecisionSuccessViewModel { RunId = RunId, Status = BillingStatus.Accepted, Count = 1, OrganisationId = 123456, OrganisationName = "Global Solutions Inc." },
            session.GetObject<BillingDecisionSuccessViewModel>(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public async Task AcceptSelected_WhenSaveFails_RedirectsToErrorAndKeepsSelection()
    {
        // Arrange
        ISession session = new MockHttpSession();
        ARJourneySessionHelper.AddToSession(session, [11, 22]);
        SetupDecisionSaved(false);
        var controllerUnderTest = BuildController(session: session);

        // Act
        var result = await controllerUnderTest.AcceptSelected(RunId) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual("Index", result.ActionName);
        Assert.AreEqual("StandardError", result.ControllerName);
        CollectionAssert.AreEquivalent(new[] { 11, 22 }, ARJourneySessionHelper.GetFromSession(session).ToArray());
        Assert.IsFalse(session.Keys.Contains(SessionConstants.BillingDecisionSuccess));
    }

    [TestMethod]
    public void ClearSelection_ClearsSessionAndRedirects()
    {
        // Arrange
        ISession session = new MockHttpSession();
        session.SetString(SessionConstants.IsSelectAll, "true");
        session.SetObject(SessionConstants.ProducerIds, new List<int> { 1, 2, 3 });
        var controllerUnderTest = BuildController(session: session);
        var model = new BillingInstructionsClearModel { RunId = RunId, Page = 1, PageSize = 10 };

        // Act
        var result = controllerUnderTest.ClearSelection(model) as RedirectToRouteResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.RouteName);
        Assert.AreEqual(RunId, result.RouteValues![nameof(BillingInstructionsClearModel.RunId)]);
        Assert.IsFalse(session.Keys.Contains(SessionConstants.IsSelectAll));
        Assert.IsNull(session.GetObject<IEnumerable<int>>(SessionConstants.ProducerIds));
    }

    [TestMethod]
    public void BillingFileSuccess_ReturnsViewWithRunId()
    {
        // Act
        var result = controller.BillingFileSuccess(RunId) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(ViewNames.BillingConfirmationSuccess, result.ViewName);

        var model = result.Model as BillingFileSuccessViewModel;
        Assert.IsNotNull(model);

        Assert.AreEqual(RunId, model.RunId);
    }

    private static ProducerBillingInstructionsResponseDto CreateBillingData(
        int runId = RunId,
        string? producerName = "Test Producer")
    {
        return new ProducerBillingInstructionsResponseDto
        {
            Records =
            [
                new ProducerBillingInstructionsDto
                {
                    ProducerName = producerName,
                    ProducerId = 123,
                    SuggestedBillingInstruction = "Initial",
                    SuggestedInvoiceAmount = 100.0m,
                    BillingInstructionAcceptReject = "Accepted"
                }
            ],
            TotalRecords = 1,
            CalculatorRunId = runId,
            RunName = "Test Run",
            PageNumber = 1,
            PageSize = 10
        };
    }

    private static BillingInstructionsViewModel CreateViewModel(
        int runId = RunId,
        IEnumerable<int>? producerIds = null,
        ICollection<Organisation>? selectedRows = null,
        int totalRecords = 1)
    {
        return new BillingInstructionsViewModel
        {
            RunId = runId,
            RunName = "Test Run",
            OrganisationId = null,
            BillingInstructions = [],
            BillingStatuses = [],
            InstructionCounts = new Dictionary<BillingInstruction, int>(),
            StatusCounts = new Dictionary<BillingStatus, int>(),
            OrganisationSelections = new OrganisationSelectionsViewModel(),
            SelectedRows = selectedRows ?? new List<Organisation>(),
            TablePaginationModel = new PaginationViewModel { Total = totalRecords },
            ProducerIds = producerIds,
            TotalRecords = totalRecords,
            BillingInstructionOptions = [],
            BillingStatusOptions = [],
            BillingInstructionsDefinitionsDetails = new DefinitionsDetailsViewModel("", []),
            BillingStatusDefinitionsDetails = new DefinitionsDetailsViewModel("", []),
        };
    }

    private void SetupMapperReturns(BillingInstructionsViewModel viewModel)
    {
        mockMapper
            .Setup(m => m.MapToViewModel(
                It.IsAny<ProducerBillingInstructionsResponseDto>(),
                It.IsAny<BillingInstructionsIndexModel>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(viewModel);
    }

    private BillingInstructionsController BuildController(
        HttpStatusCode statusCode = HttpStatusCode.OK,
        object? apiResponseData = null,
        ISession? session = null)
    {
        var responseJson = apiResponseData is null ? "{}" : JsonConvert.SerializeObject(apiResponseData);
        var apiService = TestMockUtils.BuildMockApiService(statusCode, responseJson).Object;
        return BuildController(apiService, session);
    }

    private void SetupDecisionSaved(bool saved)
    {
        mockDecisionService
            .Setup(service => service.SaveAsync(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<BillingStatus>(), It.IsAny<string?>()))
            .ReturnsAsync(saved);
    }

    private BillingInstructionsController BuildController(IEprCalculatorApiService apiService, ISession? session = null)
    {
        return new BillingInstructionsController(mockLogger.Object, mockMapper.Object, apiService, mockDecisionService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { Session = session ?? new MockHttpSession() }
            }
        };
    }
}
