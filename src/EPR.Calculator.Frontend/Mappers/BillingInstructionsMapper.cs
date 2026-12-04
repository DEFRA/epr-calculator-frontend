using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Extensions;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.Mappers;

public interface IBillingInstructionsMapper
{
    /// <summary>
    ///     Maps a <see cref="ProducerBillingInstructionsResponseDto" /> and pagination request to a
    ///     <see cref="BillingInstructionsViewModel" />.
    /// </summary>
    /// <param name="billingData">The billing data response DTO.</param>
    /// <param name="request">The pagination request view model.</param>
    /// <param name="isSelectAll">IsSelectAll.</param>
    /// <param name="isSelectAllPage">IsSelectAllPage.</param>
    /// <returns>A populated <see cref="BillingInstructionsViewModel" />.</returns>
    BillingInstructionsViewModel MapToViewModel(
        ProducerBillingInstructionsResponseDto? billingData,
        BillingInstructionsIndexModel request,
        bool isSelectAll,
        bool isSelectAllPage);
}

public class BillingInstructionsMapper : IBillingInstructionsMapper
{
    public BillingInstructionsViewModel MapToViewModel(
        ProducerBillingInstructionsResponseDto? billingData,
        BillingInstructionsIndexModel request,
        bool isSelectAll,
        bool isSelectAllPage)
    {
        var organisations = billingData?.Records.Select(x => new Organisation
        {
            Id = x.ProducerId,
            OrganisationName = x.ProducerName ?? string.Empty,
            OrganisationId = x.ProducerId,
            BillingInstruction = MapBillingInstruction(x.SuggestedBillingInstruction),
            InvoiceAmount = x.SuggestedInvoiceAmount,
            Status = MapBillingStatus(x.BillingInstructionAcceptReject)
        }).ToList() ?? [];

        if (request.OrganisationId > 0)
            organisations = organisations.Where(x => x.OrganisationId == request.OrganisationId).ToList();

        return new BillingInstructionsViewModel
        {
            RunId                = billingData?.CalculatorRunId ?? 0,
            RunName              = billingData?.RunName ?? string.Empty,
            OrganisationId       = request.OrganisationId,
            BillingInstructions  = request.BillingInstructions,
            BillingStatuses      = request.BillingStatuses,
            SelectedRows         = organisations,
            TablePaginationModel = new PaginationViewModel
            {
                Records          = organisations,
                Page             = request.Page,
                PageSize         = request.PageSize,
                Total            = billingData?.TotalRecords ?? 0,
                ResultName       = "organisation",
                ResultNamePlural = "organisations",
                RouteName        = RouteNames.BillingInstructionsIndex,
                RouteValues      = new RouteValueDictionary
                {
                    ["runId"]                                                   = billingData?.CalculatorRunId ?? 0,
                    [nameof(BillingInstructionsIndexModel.PageSize)]            = request.PageSize,
                    [nameof(BillingInstructionsIndexModel.OrganisationId)]      = request.OrganisationId,
                    [nameof(BillingInstructionsIndexModel.BillingInstructions)] = request.BillingInstructions.ToArray(),
                    [nameof(BillingInstructionsIndexModel.BillingStatuses)]     = request.BillingStatuses.ToArray()
                }
            },
            TotalRecords = billingData!.TotalRecords,
            StatusCounts = new Dictionary<BillingStatus, int>
            {
                [BillingStatus.Accepted] = billingData.TotalAcceptedRecords,
                [BillingStatus.Rejected] = billingData.TotalRejectedRecords,
                [BillingStatus.Pending]  = billingData.TotalPendingRecords,
                [BillingStatus.Noaction] = billingData.TotalNoStatusRecords
            },

            InstructionCounts = new Dictionary<BillingInstruction, int>
            {
                [BillingInstruction.Noaction] = billingData.TotalNoactionRecords,
                [BillingInstruction.Initial] = billingData.TotalInitialRecords,
                [BillingInstruction.Delta] = billingData.TotalDeltaRecords,
                [BillingInstruction.Rebill] = billingData.TotalRebillRecords,
                [BillingInstruction.Cancel] = billingData.TotalCancelbillRecords
            },


            ProducerIds = billingData.AllProducerIds,
            OrganisationSelections = new OrganisationSelectionsViewModel { SelectAll = isSelectAll, SelectPage = isSelectAllPage },

            BillingInstructionOptions = EnumExtension.GetValuesInDisplayOrder<BillingInstruction>(),
            BillingStatusOptions = EnumExtension.GetValuesInDisplayOrder<BillingStatus>(),

            BillingInstructionsDefinitionsDetails = GetBillingInstructionsDefinitionsDetails(),
            BillingStatusDefinitionsDetails = GetBillingStatusDefinitionsDetails()
        };
    }

    /// <summary>
    ///     Maps a string value to a <see cref="BillingInstruction" /> enum value.
    /// </summary>
    /// <param name="suggested">The suggested billing instruction as a string.</param>
    /// <returns>The corresponding <see cref="BillingInstruction" /> enum value.</returns>
    private static BillingInstruction MapBillingInstruction(string suggested)
    {
        if (string.IsNullOrWhiteSpace(suggested))
            return BillingInstruction.Noaction;

        var normalized = suggested.Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .Replace("_", string.Empty)
            .ToLowerInvariant();

        if (Enum.TryParse<BillingInstruction>(normalized, true, out var result))
            return result;

        return BillingInstruction.Noaction;
    }

    /// <summary>
    ///     Maps a string value to a <see cref="BillingStatus" /> enum value.
    /// </summary>
    /// <param name="acceptReject">The acceptReject column as a string.</param>
    /// <returns>The corresponding <see cref="BillingStatus" /> enum value.</returns>
    private static BillingStatus MapBillingStatus(string? acceptReject)
    {
        if (string.IsNullOrWhiteSpace(acceptReject))
            return BillingStatus.Pending;

        var normalized = acceptReject.Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .Replace("_", string.Empty)
            .ToLowerInvariant();

        if (Enum.TryParse<BillingStatus>(normalized, true, out var result))
            return result;

        return BillingStatus.Noaction;
    }

    private static DefinitionsDetailsViewModel GetBillingInstructionsDefinitionsDetails()
        => new (
            "What do the billing instructions mean?",
            [
                .. EnumExtension
                    .GetValuesInDisplayOrder<BillingInstruction>()
                    .Select(x => new DefinitionDetail(x.GetDisplayName(), x.GetDisplayDescription()))
            ]
        );

    private static DefinitionsDetailsViewModel GetBillingStatusDefinitionsDetails()
        => new(
            "What do these statuses mean?",
            [
                .. EnumExtension
                    .GetValuesInDisplayOrder<BillingStatus>()
                    .Select(x => new DefinitionDetail(x.GetDisplayName(), x.GetDisplayDescription()))
            ]
        );
}
