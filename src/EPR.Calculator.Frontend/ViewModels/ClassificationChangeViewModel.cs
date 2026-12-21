using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.ViewModels;

public record ClassificationChangeViewModel(CalculatorRunDto Run, RunClassification To)
{
    public static string Label(RunClassification classification) =>
        classification is RunClassification.None ? "Unclassified" : classification.ToString();
}
