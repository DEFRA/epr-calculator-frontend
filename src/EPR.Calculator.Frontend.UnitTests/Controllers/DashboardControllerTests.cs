using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Controllers;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.UnitTests.Mocks;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;

namespace EPR.Calculator.Frontend.UnitTests.Controllers;

[TestClass]
public class DashboardControllerTests
{
    private const int RelativeYearStartingMonth = 4;

    private static readonly KeyValuePair<string, string?>[] RelativeYearStartingMonthConfiguration =
    [
        new(
            CommonConstants.RelativeYearStartingMonth,
            RelativeYearStartingMonth.ToString())
    ];

    private Mock<IEprCalculatorApiService> apiService = null!;
    private IConfiguration configuration = null!;
    private InMemorySession session = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        apiService = new Mock<IEprCalculatorApiService>();

        apiService
            .Setup(service => service.FindCalculatorRuns(It.IsAny<RelativeYear>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CalculatorRunsSort>()))
            .ReturnsAsync((RelativeYear _, int page, int pageSize, CalculatorRunsSort _) => new CalculatorRunsPageDto { PageNumber = page, PageSize = pageSize });

        session = new InMemorySession();
        configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(RelativeYearStartingMonthConfiguration)
            .Build();
    }

    [TestMethod]
    public async Task Index_PassesThePageItemsPerPageAndSortToTheApi()
    {
        // Arrange
        session.SetInt32(SessionConstants.RelativeYear, 2024);
        apiService
            .Setup(service => service.FindCalculatorRuns(new RelativeYear(2024), 2, 25, CalculatorRunsSort.Oldest))
            .ReturnsAsync(new CalculatorRunsPageDto { Records = [BuildRun(1, RunClassification.Test)], TotalRecords = 26, PageNumber = 2, PageSize = 25 });
        var controller = BuildController();

        // Act
        var result = await controller.Index(new DashboardIndexModel { Page = 2, PageSize = 25, Sort = CalculatorRunsSort.Oldest }) as ViewResult;

        // Assert
        var model = result?.Model as DashboardViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(1, model.Calculations.Single().Run.RunId);
        Assert.AreEqual(CalculatorRunsSort.Oldest, model.Sort);
        Assert.AreEqual(2, model.Pagination.Page);
        Assert.AreEqual(25, model.Pagination.PageSize);
        Assert.AreEqual(26, model.Pagination.Total);
        Assert.AreEqual(RouteNames.DashboardIndex, model.Pagination.RouteName);
        Assert.AreEqual(CalculatorRunsSort.Oldest, model.Pagination.RouteValues["sort"]);
    }

    [TestMethod]
    public async Task Index_WhenItemsPerPageIsNotAnOption_UsesTheDefault()
    {
        // Arrange
        var controller = BuildController();

        // Act
        await controller.Index(new DashboardIndexModel { PageSize = 37 });

        // Assert
        apiService.Verify(service => service.FindCalculatorRuns(It.IsAny<RelativeYear>(), 1, CommonConstants.DefaultPageSize, CalculatorRunsSort.Newest));
    }

    [TestMethod]
    public async Task Index_WhenPageIsPastTheEnd_ShowsTheLastPage()
    {
        // Arrange
        apiService
            .Setup(service => service.FindCalculatorRuns(It.IsAny<RelativeYear>(), 9, 10, CalculatorRunsSort.Newest))
            .ReturnsAsync(new CalculatorRunsPageDto { TotalRecords = 23, PageNumber = 9, PageSize = 10 });
        apiService
            .Setup(service => service.FindCalculatorRuns(It.IsAny<RelativeYear>(), 3, 10, CalculatorRunsSort.Newest))
            .ReturnsAsync(new CalculatorRunsPageDto { Records = [BuildRun(21, RunClassification.Test)], TotalRecords = 23, PageNumber = 3, PageSize = 10 });
        var controller = BuildController();

        // Act
        var result = await controller.Index(new DashboardIndexModel { Page = 9 }) as ViewResult;

        // Assert
        var model = result?.Model as DashboardViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(3, model.Pagination.Page);
        Assert.AreEqual(21, model.Calculations.Single().Run.RunId);
    }

    [TestMethod]
    public async Task Index_WhenRunIsCompleted_ReturnsCalculationRunDetailsLink()
    {
        // Arrange
        var runId = 10;

        apiService
            .Setup(service => service.FindCalculatorRuns(It.IsAny<RelativeYear>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CalculatorRunsSort>()))
            .ReturnsAsync(new CalculatorRunsPageDto
            {
                Records = [BuildRun(runId, RunClassification.Initial, CalculationRunStatus.Completed, isShared: true)],
                TotalRecords = 1,
                PageNumber = 1,
                PageSize = 10
            });

        var controller = BuildController();

        // Act
        var result = await controller.Index(new DashboardIndexModel()) as ViewResult;

        // Assert
        var model = result?.Model as DashboardViewModel;
        Assert.IsNotNull(model);

        var calculation = model.Calculations.Single();
        Assert.AreEqual(
            string.Format(ActionNames.CalculationRunDetails, runId),
            calculation.RunDetailLink);
    }

    [TestMethod]
    public async Task Index_WhenSessionHasNoYear_UsesCurrentYearAndStoresIt()
    {
        // Arrange
        var currentRelativeYear = CommonUtil.GetDefaultRelativeYear(DateTime.UtcNow, RelativeYearStartingMonth);
        var controller = BuildController();

        // Act
        var result = await controller.Index(new DashboardIndexModel()) as ViewResult;

        // Assert
        var model = result?.Model as DashboardViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(currentRelativeYear, model.RelativeYear);
        Assert.AreEqual(currentRelativeYear.Value, session.GetInt32(SessionConstants.RelativeYear));
        apiService.Verify(service => service.FindCalculatorRuns(currentRelativeYear, 1, 10, CalculatorRunsSort.Newest));
    }

    [TestMethod]
    public async Task Index_WhenSessionHasYear_UsesSessionYear()
    {
        // Arrange
        session.SetInt32(SessionConstants.RelativeYear, 2024);
        var controller = BuildController();

        // Act
        var result = await controller.Index(new DashboardIndexModel()) as ViewResult;

        // Assert
        var model = result?.Model as DashboardViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(new RelativeYear(2024), model.RelativeYear);
        apiService.Verify(service => service.FindCalculatorRuns(new RelativeYear(2024), 1, 10, CalculatorRunsSort.Newest));
    }

    [TestMethod]
    public async Task Index_WhenNoTemplatesUploaded_ShowsThemAsNotSet()
    {
        // Arrange
        var controller = BuildController();

        // Act
        var result = await controller.Index(new DashboardIndexModel()) as ViewResult;

        // Assert
        var model = result?.Model as DashboardViewModel;
        Assert.IsNotNull(model);
        Assert.IsFalse(model.HasDefaultParameters);
        Assert.IsFalse(model.HasLocalAuthorityDisposalCosts);
        Assert.IsFalse(model.CanRunCalculation);
    }

    [TestMethod]
    public async Task Index_WhenOnlyDefaultParametersUploaded_CannotRunCalculation()
    {
        // Arrange
        SetupDefaultParameters();
        var controller = BuildController();

        // Act
        var result = await controller.Index(new DashboardIndexModel()) as ViewResult;

        // Assert
        var model = result?.Model as DashboardViewModel;
        Assert.IsNotNull(model);
        Assert.IsTrue(model.HasDefaultParameters);
        Assert.IsFalse(model.HasLocalAuthorityDisposalCosts);
        Assert.IsFalse(model.CanRunCalculation);
    }

    [TestMethod]
    public async Task Index_WhenBothTemplatesUploadedForSelectedYear_CanRunCalculation()
    {
        // Arrange
        session.SetInt32(SessionConstants.RelativeYear, 2024);
        SetupDefaultParameters();
        SetupDisposalCosts();
        var controller = BuildController();

        // Act
        var result = await controller.Index(new DashboardIndexModel()) as ViewResult;

        // Assert
        var model = result?.Model as DashboardViewModel;
        Assert.IsNotNull(model);
        Assert.IsTrue(model.HasDefaultParameters);
        Assert.IsTrue(model.HasLocalAuthorityDisposalCosts);
        Assert.IsTrue(model.CanRunCalculation);
        apiService.Verify(service => service.Get<List<DefaultSchemeParameters>>("v1/defaultParameterSetting/2024", null, default));
        apiService.Verify(service => service.Get<List<LocalAuthorityDisposalCost>>("v1/lapcapData/2024", null, default));
    }

    private void SetupDefaultParameters()
    {
        apiService
            .Setup(service => service.Get<List<DefaultSchemeParameters>>(It.IsAny<string>(), null, default))
            .ReturnsAsync([
                new DefaultSchemeParameters
                {
                    RelativeYear = new RelativeYear(2024),
                    CreatedBy = "Test User",
                    ParameterUniqueRef = "BADEBT-P",
                    ParameterType = "Bad debt provision",
                    ParameterCategory = "Percentage",
                    ParameterValue = "6"
                }
            ]);
    }

    private void SetupDisposalCosts()
    {
        apiService
            .Setup(service => service.Get<List<LocalAuthorityDisposalCost>>(It.IsAny<string>(), null, default))
            .ReturnsAsync([
                new LocalAuthorityDisposalCost
                {
                    RelativeYear = new RelativeYear(2024),
                    EffectiveFrom = new DateTime(2024, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                    CreatedBy = "Test User",
                    CreatedAt = new DateTime(2024, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                    LapcapDataMasterId = 1,
                    LapcapTempUniqueRef = "ENG-AL",
                    Country = "England",
                    Material = "Aluminium",
                    TotalCost = 100m
                }
            ]);
    }

    private DashboardController BuildController()
    {
        return new DashboardController(
            configuration,
            apiService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    Session = session
                }
            }
        };
    }

    private static CalculatorRunDto BuildRun(
        int runId,
        RunClassification classification,
        CalculationRunStatus calculationRunStatus = CalculationRunStatus.None,
        bool isShared = false)
    {
        return new CalculatorRunDto
        {
            RunId = runId,
            RunClassification = classification,
            CalculationRunStatus = calculationRunStatus,
            RunName = $"Run {runId}",
            CreatedAt = new DateTime(2025, 6, 30, 10, 0, 0, DateTimeKind.Utc),
            CreatedBy = "Test User",
            RelativeYear = new RelativeYear(2024),
            BillingRunStatus = isShared ? BillingRunStatus.Started : BillingRunStatus.None,
            BillingFile = new()
            {
                IsShared = isShared
            }
        };
    }
}
