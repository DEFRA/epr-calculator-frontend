using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;
using static EPR.Calculator.Frontend.ViewModels.BillingInstructionsViewModel;

namespace EPR.Calculator.Frontend.UnitTests.ViewModels;

[TestClass]
public class BillingInstructionsViewModelTests
{
    [TestMethod]
    [DataRow(0, 0, 1, DraftBillingFileReadiness.AwaitingDecisions, DisplayName = "Pending, nothing decided")]
    [DataRow(0, 3, 1, DraftBillingFileReadiness.AwaitingDecisions, DisplayName = "Pending, none accepted")]
    [DataRow(2, 0, 1, DraftBillingFileReadiness.AwaitingDecisions, DisplayName = "Pending, some accepted")]
    [DataRow(1, 0, 0, DraftBillingFileReadiness.ReadyToCheck, DisplayName = "At least one accepted")]
    [DataRow(1, 5, 0, DraftBillingFileReadiness.ReadyToCheck, DisplayName = "Accepted and rejected")]
    [DataRow(0, 5, 0, DraftBillingFileReadiness.NothingAccepted, DisplayName = "Rejected, the rest No action")]
    [DataRow(0, 0, 0, DraftBillingFileReadiness.AllNoAction, DisplayName = "All No action")]
    public void Readiness_FollowsTheRunWideDecisionCounts(int accepted, int rejected, int pending, DraftBillingFileReadiness expected)
    {
        var viewModel = CreateViewModel(new Dictionary<BillingStatus, int>
        {
            [BillingStatus.Accepted] = accepted,
            [BillingStatus.Rejected] = rejected,
            [BillingStatus.Pending] = pending
        });

        Assert.AreEqual(expected, viewModel.Readiness);
    }

    private static BillingInstructionsViewModel CreateViewModel(Dictionary<BillingStatus, int> statusCounts) => new()
    {
        RunId = 1,
        RunName = "Test Run",
        OrganisationId = null,
        BillingInstructions = [],
        BillingStatuses = [],
        BillingInstructionOptions = [],
        BillingStatusOptions = [],
        BillingInstructionsDefinitionsDetails = new DefinitionsDetailsViewModel("", []),
        BillingStatusDefinitionsDetails = new DefinitionsDetailsViewModel("", []),
        InstructionCounts = new Dictionary<BillingInstruction, int>(),
        StatusCounts = statusCounts,
        OrganisationSelections = new OrganisationSelectionsViewModel(),
        SelectedRows = new List<Organisation>(),
        TablePaginationModel = new PaginationViewModel(),
        ProducerIds = [],
        TotalRecords = 0
    };
}
