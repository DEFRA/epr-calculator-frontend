using System.ComponentModel.DataAnnotations;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.ViewModels;

public record CalculationRunDeleteViewModel : CalculationRunDeleteFormModel
{
    public required string RunName { get; init; }
    public required RelativeYear RelativeYear { get; init; }
    public required RunClassification RunClassification { get; init; }
    public required bool HasDraftBillingFile { get; init; }

    public string ClassificationLabel => RunClassification is RunClassification.None ? "Unclassified" : RunClassification.ToString();

    public string Warning => RunClassification switch
    {
        RunClassification.Initial or RunClassification.Recalculation when HasDraftBillingFile =>
            "You cannot undo this deletion. Any billing decisions or draft billing file for this calculation will be lost.",
        RunClassification.Initial or RunClassification.Recalculation =>
            "You cannot undo this deletion. Any billing decisions for this calculation will be lost.",
        _ => "You cannot undo this deletion."
    };
}

public record CalculationRunDeleteFormModel
{
    [Range(1, int.MaxValue)] public required int RunId { get; init; }
}
