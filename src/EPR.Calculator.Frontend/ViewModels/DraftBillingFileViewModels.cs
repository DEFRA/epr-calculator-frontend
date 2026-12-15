using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.ViewModels;

public record BillingDecisionsViewModel
{
    public required int Accepted { get; init; }
    public required int Rejected { get; init; }
    public required int NoAction { get; init; }
    public required int Pending { get; init; }

    public int Organisations => Accepted + Rejected + NoAction + Pending;

    public static BillingDecisionsViewModel From(ProducerBillingInstructionsResponseDto billingData) => new()
    {
        Accepted = billingData.TotalAcceptedRecords,
        Rejected = billingData.TotalRejectedRecords,
        NoAction = billingData.TotalNoactionRecords,
        Pending = billingData.TotalPendingRecords
    };
}

public record CheckBillingDecisionsViewModel
{
    public required CalculatorRunDto Run { get; init; }
    public required BillingDecisionsViewModel Decisions { get; init; }
    public required RouteValueDictionary BillingInstructionsRouteValues { get; init; }
}

public record DraftBillingFileGeneratingViewModel
{
    public required CalculatorRunDto Run { get; init; }
    public required BillingDecisionsViewModel Decisions { get; init; }
}
