using EPR.Calculator.Frontend.Constants;

namespace EPR.Calculator.Frontend.ViewModels;

public record PaginationViewModel : BasePaginationModel
{
    public IEnumerable<object> Records { get; init; } = Enumerable.Empty<object>();
    public int Total { get; init; }
    public IEnumerable<int> PageSizeOptions { get; init; } = CommonConstants.PageSizeOptions;
    public string ResultName { get; init; } = "result";
    public string ResultNamePlural { get; init; } = "results";

    // Route configuration
    public string RouteName { get; init; } = "index";

    public RouteValueDictionary RouteValues { get; init; } = new();

    // Calculated properties
    public int TotalPages => (int)Math.Ceiling((double)Total / PageSize);
    public int StartRecord => Total == 0 || Page > TotalPages ? 0 : (Page - 1) * PageSize + 1;
    public int EndRecord => Page > TotalPages ? 0 : Math.Min(Page * PageSize, Total);

    /// <summary>
    /// The page links to show, as in the GOV.UK pagination component: the first, last, current and adjacent pages,
    /// with null for each gap that should be shown as an ellipsis.
    /// </summary>
    public IEnumerable<int?> PageItems
    {
        get
        {
            var pages = new[] { 1, Page - 1, Page, Page + 1, TotalPages }
                .Where(page => page >= 1 && page <= TotalPages)
                .Distinct()
                .Order();

            int? previous = null;

            foreach (var page in pages)
            {
                if (previous is { } previousPage && page - previousPage > 1)
                    yield return page - previousPage == 2 ? previousPage + 1 : null;

                yield return page;
                previous = page;
            }
        }
    }
}

public record BasePaginationModel
{
    private readonly int page = CommonConstants.DefaultPage;
    private readonly int pageSize = CommonConstants.DefaultPageSize;

    public int Page
    {
        get => page;
        init => page = value > 0 ? value : CommonConstants.DefaultPage;
    }

    public int PageSize
    {
        get => pageSize;
        init => pageSize = value > 0 ? value : CommonConstants.DefaultPageSize;
    }
}
