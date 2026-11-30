using System.Diagnostics.CodeAnalysis;

namespace EPR.Calculator.Frontend.Models;

[ExcludeFromCodeCoverage]
public record CalculatorRunsPageDto
{
    public List<CalculatorRunDto> Records { get; init; } = [];
    public int TotalRecords { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
}
