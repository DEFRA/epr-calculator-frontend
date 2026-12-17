using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.ViewModels;

public record CalculationRunViewModel
{
    public required CalculatorRunDto Run { get; init; }

    public bool HasTag => Run.RunStatus is not RunStatus.Unknown;
    public bool HasLink => Run.RunStatus is not RunStatus.Unknown;

    public string RunDetailLink => HasLink ? string.Format(ActionNames.CalculationRunDetails, Run.RunId) : "";
}
