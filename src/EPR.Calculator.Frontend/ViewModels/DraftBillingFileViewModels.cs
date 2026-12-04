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

public record DraftBillingFileJourneyModel : BillingInstructionsIndexModel
{
    public bool FromCalculationDetails { get; init; }

    public RouteValueDictionary GetBillingInstructionsRouteValues(int runId) => new()
    {
        ["runId"] = runId,
        [nameof(OrganisationId)] = OrganisationId,
        [nameof(BillingInstructions)] = BillingInstructions.ToArray(),
        [nameof(BillingStatuses)] = BillingStatuses.ToArray(),
        ["page"] = Page,
        ["pageSize"] = PageSize
    };

    public RouteValueDictionary GetRouteValues(int runId) => new(GetBillingInstructionsRouteValues(runId))
    {
        [nameof(FromCalculationDetails)] = FromCalculationDetails
    };
}

public record DraftBillingFileErrorViewModel
{
    public required int RunId { get; init; }
    public required DraftBillingFileJourneyModel Journey { get; init; }
}

public record CheckBillingDecisionsViewModel
{
    public required CalculatorRunDto Run { get; init; }
    public required BillingDecisionsViewModel Decisions { get; init; }
    public required DraftBillingFileJourneyModel Journey { get; init; }

    public bool IsUpdate => Run.BillingFile is not null;
}

public record DraftBillingFileGeneratingViewModel
{
    public required CalculatorRunDto Run { get; init; }
    public required BillingDecisionsViewModel Decisions { get; init; }
    public required bool IsUpdate { get; init; }
}
