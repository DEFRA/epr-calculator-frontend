using System.Diagnostics.CodeAnalysis;
using EPR.Calculator.Frontend.Enums;

namespace EPR.Calculator.Frontend.Models;

[ExcludeFromCodeCoverage]
public record CalculatorRunDto
{
    public int RunId { get; init; }
    public RunClassification RunClassification { get; init; }
    public RelativeYear RelativeYear { get; init; }
    public string RunName { get; init; } = null!;
    public DateTime CreatedAt { get; init; }
    public string CreatedBy { get; init; } = null!;
    public DateTime? UpdatedAt { get; init; }
    public string? UpdatedBy { get; init; }
    public CalculationRunStatus CalculationRunStatus { get; init; }
    public BillingRunStatus BillingRunStatus { get; init; }
    public DateTime? BillingRunStartedAt { get; init; }
    public BillingFileDto? BillingFile { get; init; }

    public record BillingFileDto
    {
        public int Id { get ; init; }
        public bool IsLatest { get ; init; }
        public bool IsShared { get; init; }
        public string CsvFileName { get; init; } = null!;
        public string JsonFileName { get; init; } = null!;
        public DateTime CreatedAt { get; init; }
        public string CreatedBy { get; init; } = null!;
        public DateTime? SharedAt { get; init; }
        public string? SharedBy { get; init; }
    }
}

public static class CalculatorRunDtoExtensions
{
    extension(CalculatorRunDto dto)
    {
        public string ClassificationStatusLabel
        {
            get
            {
                if (dto.CalculationRunStatus is CalculationRunStatus.Errored)
                    return "Error";

                if (dto.CalculationRunStatus is CalculationRunStatus.None or CalculationRunStatus.Started)
                    return "Running";

                if (dto.BillingFile?.IsShared ?? false)
                    return $"{dto.RunClassification.DisplayLabel} completed";

                if (dto.RunClassification is RunClassification.Initial or RunClassification.Recalculation)
                    return $"{dto.RunClassification.DisplayLabel} classified";

                if (dto.RunClassification is RunClassification.None && dto.CalculationRunStatus is CalculationRunStatus.Completed)
                    return "Ready for classification";

                return dto.RunClassification.DisplayLabel;
            }
        }
    }
}
