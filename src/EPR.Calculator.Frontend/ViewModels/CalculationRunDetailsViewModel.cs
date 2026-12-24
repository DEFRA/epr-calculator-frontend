using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.ViewModels;

public record CalculationRunDetailsViewModel
{
    public required CalculatorRunDto Run { get; init; }
    public required RunDetailsPageState State { get; init; }
    public BillingReset? ClassificationChanged { get; init; }
}
