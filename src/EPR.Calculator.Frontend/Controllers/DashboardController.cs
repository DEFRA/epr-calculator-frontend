using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;
using SessionExtensions = EPR.Calculator.Frontend.Extensions.SessionExtensions;

namespace EPR.Calculator.Frontend.Controllers;

[Route("/")]
public class DashboardController(
    IConfiguration configuration,
    IEprCalculatorApiService eprCalculatorApiService)
    : BaseController
{
    private readonly int relativeYearStartingMonth = CommonUtil.GetRelativeYearStartingMonth(configuration);

    /// <summary>
    ///     Handles the Index action for the controller.
    /// </summary>
    /// <returns>
    ///     An <see cref="IActionResult" /> that renders the Dashboard Index view with the calculation runs data,
    ///     or redirects to the Standard Error page if an error occurs.
    /// </returns>
    [HttpGet("", Name = RouteNames.DashboardIndex)]
    public async Task<IActionResult> Index([FromQuery] DashboardIndexModel request)
    {
        SessionExtensions.ClearAllSession(HttpContext.Session);
        var model = await GetDashboardViewModel(CommonUtil.GetRelativeYear(HttpContext.Session, relativeYearStartingMonth), request);
        return View(ViewNames.DashboardIndex, model);
    }

    private async Task<DashboardViewModel> GetDashboardViewModel(RelativeYear relativeYear, DashboardIndexModel request)
    {
        HttpContext.Session.SetInt32(SessionConstants.RelativeYear, relativeYear.Value);

        var defaultParameters = await eprCalculatorApiService.Get<List<DefaultSchemeParameters>>($"v1/defaultParameterSetting/{relativeYear}");
        var disposalCosts = await eprCalculatorApiService.Get<List<LocalAuthorityDisposalCost>>($"v1/lapcapData/{relativeYear}");

        var pageSize = CommonConstants.PageSizeOptions.Contains(request.PageSize) ? request.PageSize : CommonConstants.DefaultPageSize;
        var runs = await FindCalculatorRunsAsync(relativeYear, request.Page, pageSize, request.Sort);

        return new DashboardViewModel
        {
            RelativeYear = relativeYear,
            Calculations = runs.Records.Select(run => new CalculationRunViewModel { Run = run }).ToList(),
            Sort = request.Sort,
            Pagination = new PaginationViewModel
            {
                Page = runs.PageNumber,
                PageSize = pageSize,
                Total = runs.TotalRecords,
                RouteName = RouteNames.DashboardIndex,
                RouteValues = new RouteValueDictionary { ["sort"] = request.Sort }
            },
            HasDefaultParameters = defaultParameters?.Count > 0,
            HasLocalAuthorityDisposalCosts = disposalCosts?.Count > 0
        };
    }

    private async Task<CalculatorRunsPageDto> FindCalculatorRunsAsync(RelativeYear relativeYear, int page, int pageSize, CalculatorRunsSort sort)
    {
        var runs = await eprCalculatorApiService.FindCalculatorRuns(relativeYear, page, pageSize, sort);
        var lastPage = (int)Math.Ceiling((double)runs.TotalRecords / pageSize);

        return page > lastPage && lastPage > 0
            ? await eprCalculatorApiService.FindCalculatorRuns(relativeYear, lastPage, pageSize, sort)
            : runs;
    }
}
