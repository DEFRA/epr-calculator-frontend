using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Mappers;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.ViewModels;

namespace EPR.Calculator.Frontend.UnitTests.Mappers
{
    [TestClass]
    public class BillingInstructionsMapperTests
    {
        private readonly BillingInstructionsMapper _mapper = new();

        [TestMethod]
        [DataRow("Noaction", BillingInstruction.Noaction)]
        [DataRow("Initial", BillingInstruction.Initial)]
        [DataRow("Delta", BillingInstruction.Delta)]
        [DataRow("Rebill", BillingInstruction.Rebill)]
        [DataRow("Cancel", BillingInstruction.Cancel)]
        [DataRow("noaction", BillingInstruction.Noaction)]
        [DataRow("initial", BillingInstruction.Initial)]
        [DataRow("delta", BillingInstruction.Delta)]
        [DataRow("rebill", BillingInstruction.Rebill)]
        [DataRow("cancel", BillingInstruction.Cancel)]
        [DataRow("No Action", BillingInstruction.Noaction)]
        [DataRow("Initial ", BillingInstruction.Initial)]
        [DataRow(" DELTA", BillingInstruction.Delta)]
        [DataRow("Re-bill", BillingInstruction.Rebill)]
        [DataRow("Cancel", BillingInstruction.Cancel)]
        [DataRow("", BillingInstruction.Noaction)]
        [DataRow(null, BillingInstruction.Noaction)]
        [DataRow("unknown", BillingInstruction.Noaction)]
        public void MapBillingInstruction_Handles_All_Values(string input, BillingInstruction expected)
        {
            // Use reflection to call the private method
            var method = typeof(BillingInstructionsMapper).GetMethod("MapBillingInstruction", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var result = (BillingInstruction)method!.Invoke(_mapper, [input])!;
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        [DataRow("Noaction", BillingStatus.Noaction)]
        [DataRow("Accepted", BillingStatus.Accepted)]
        [DataRow("Rejected", BillingStatus.Rejected)]
        [DataRow("Pending", BillingStatus.Pending)]
        [DataRow("noaction", BillingStatus.Noaction)]
        [DataRow("accepted", BillingStatus.Accepted)]
        [DataRow("rejected", BillingStatus.Rejected)]
        [DataRow("pending", BillingStatus.Pending)]
        [DataRow("No Action", BillingStatus.Noaction)]
        [DataRow("Accepted ", BillingStatus.Accepted)]
        [DataRow(" REJECTED", BillingStatus.Rejected)]
        [DataRow("pending", BillingStatus.Pending)]
        [DataRow("no_action", BillingStatus.Noaction)]
        [DataRow("", BillingStatus.Pending)]
        [DataRow(null, BillingStatus.Pending)]
        [DataRow("unknown", BillingStatus.Noaction)]
        public void MapBillingStatus_Handles_All_Values(string input, BillingStatus expected)
        {
            // Use reflection to call the private method
            var method = typeof(BillingInstructionsMapper).GetMethod("MapBillingStatus", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var result = (BillingStatus)method!.Invoke(_mapper, new object[] { input })!;
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void MapToViewModel_Maps_All_Properties_Correctly()
        {
            var billingData = new ProducerBillingInstructionsResponseDto
            {
                CalculatorRunId = 123,
                RunName = "Test Run",
                PageNumber = 2,
                PageSize = 10,
                TotalRecords = 1,
                Records = new List<ProducerBillingInstructionsDto>
                {
                    new ProducerBillingInstructionsDto
                    {
                        ProducerId = 1,
                        ProducerName = "Producer A",
                        SuggestedBillingInstruction = "Initial",
                        SuggestedInvoiceAmount = 100.5m,
                        BillingInstructionAcceptReject = "Accepted"
                    }
                },
                AllProducerIds = [1]
            };
            var request = new BillingInstructionsIndexModel { Page = 2, PageSize = 10 };

            var result = _mapper.MapToViewModel(billingData, request, true, false);

            Assert.IsNotNull(result);
            Assert.AreEqual(123, result.RunId);
            Assert.AreEqual("Test Run", result.RunName);
            Assert.AreEqual(2, result.TablePaginationModel.Page);
            Assert.AreEqual(10, result.TablePaginationModel.PageSize);
            Assert.AreEqual(1, result.TablePaginationModel.Total);
            Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.TablePaginationModel.RouteName);
            Assert.AreEqual(123, result.TablePaginationModel.RouteValues[nameof(BillingInstructionsViewModel.RunId)]);
            Assert.AreEqual(null, result.TablePaginationModel.RouteValues[nameof(BillingInstructionsViewModel.OrganisationId)]);
            CollectionAssert.AreEqual(Array.Empty<BillingStatus>(), (BillingStatus[]?)result.TablePaginationModel.RouteValues[nameof(BillingInstructionsViewModel.BillingStatuses)]);

            var orgs = result.TablePaginationModel.Records as List<Organisation>;
            Assert.IsNotNull(orgs);
            Assert.AreEqual(1, orgs.Count);
            var org = orgs[0];
            Assert.AreEqual(1, org.Id);
            Assert.AreEqual("Producer A", org.OrganisationName);
            Assert.AreEqual(BillingInstruction.Initial, org.BillingInstruction);
            Assert.AreEqual(100.5m, org.InvoiceAmount);
            Assert.AreEqual(BillingStatus.Accepted, org.Status);
        }

        [TestMethod]
        public void MapToViewModel_Maps_All_Properties_OrgId_Search_Correctly()
        {
            var billingData = new ProducerBillingInstructionsResponseDto
            {
                CalculatorRunId = 123,
                RunName = "Test Run",
                PageNumber = 2,
                PageSize = 10,
                TotalRecords = 1,
                Records = new List<ProducerBillingInstructionsDto>
                {
                    new ProducerBillingInstructionsDto
                    {
                        ProducerId = 1,
                        ProducerName = "Producer A",
                        SuggestedBillingInstruction = "Initial",
                        SuggestedInvoiceAmount = 100.5m,
                        BillingInstructionAcceptReject = "Accepted"
                    }
                },
                AllProducerIds = [1]
            };
            var request = new BillingInstructionsIndexModel { Page = 2, PageSize = 10, OrganisationId = 1 };

            var result = _mapper.MapToViewModel(billingData, request, true, false);

            Assert.IsNotNull(result);
            Assert.AreEqual(123, result.RunId);
            Assert.AreEqual("Test Run", result.RunName);
            Assert.AreEqual(2, result.TablePaginationModel.Page);
            Assert.AreEqual(10, result.TablePaginationModel.PageSize);
            Assert.AreEqual(1, result.TablePaginationModel.Total);
            Assert.AreEqual(RouteNames.BillingInstructionsIndex, result.TablePaginationModel.RouteName);
            Assert.AreEqual(123, result.TablePaginationModel.RouteValues["runId"]);
            Assert.AreEqual(1, result.TablePaginationModel.RouteValues[nameof(BillingInstructionsViewModel.OrganisationId)]);
            CollectionAssert.AreEqual(Array.Empty<BillingStatus>(), (BillingStatus[]?)result.TablePaginationModel.RouteValues[nameof(BillingInstructionsViewModel.BillingStatuses)]);

            var orgs = result.TablePaginationModel.Records as List<Organisation>;
            Assert.IsNotNull(orgs);
            Assert.AreEqual(1, orgs.Count);
            var org = orgs[0];
            Assert.AreEqual(1, org.Id);
            Assert.AreEqual("Producer A", org.OrganisationName);
            Assert.AreEqual(BillingInstruction.Initial, org.BillingInstruction);
            Assert.AreEqual(100.5m, org.InvoiceAmount);
            Assert.AreEqual(BillingStatus.Accepted, org.Status);
        }

        [TestMethod]
        public void MapToViewModel_Handles_Empty_Records()
        {
            var billingData = new ProducerBillingInstructionsResponseDto
            {
                CalculatorRunId = 1,
                RunName = "Empty Run",
                PageNumber = 1,
                PageSize = 10,
                TotalRecords = 0,
                Records = new List<ProducerBillingInstructionsDto>()
            };
            var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

            var result = _mapper.MapToViewModel(billingData, request, false, false);

            Assert.IsNotNull(result);
            Assert.AreEqual(0, ((List<Organisation>)result.TablePaginationModel.Records).Count);
        }

        [TestMethod]
        public void MapToViewModel_Handles_Null_And_Empty_Strings()
        {
            var billingData = new ProducerBillingInstructionsResponseDto
            {
                CalculatorRunId = 2,
                RunName = null,
                PageNumber = 1,
                PageSize = 10,
                TotalRecords = 1,
                Records = new List<ProducerBillingInstructionsDto>
                {
                    new ProducerBillingInstructionsDto
                    {
                        ProducerId = 0,
                        ProducerName = null,
                        SuggestedInvoiceAmount = 0,
                        BillingInstructionAcceptReject = null
                    }
                }
            };
            var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

            var result = _mapper.MapToViewModel(billingData, request, false, true);

            Assert.IsNotNull(result);
            Assert.AreEqual(string.Empty, result.RunName);
            var orgs = result.TablePaginationModel.Records as List<Organisation>;
            Assert.IsNotNull(orgs);
            Assert.AreEqual(1, orgs.Count);
            var org = orgs[0];
            Assert.AreEqual(string.Empty, org.OrganisationName);
            Assert.AreEqual(BillingInstruction.Noaction, org.BillingInstruction);
            Assert.AreEqual(BillingStatus.Pending, org.Status);
        }

        [TestMethod]
        public void MapToViewModel_Maps_BillingInstructionsDefinitionsDetails_In_Order()
        {
            var billingData = new ProducerBillingInstructionsResponseDto
            {
                CalculatorRunId = 1,
                RunName = "Test Run",
                PageNumber = 1,
                PageSize = 10,
                TotalRecords = 0,
                Records = new List<ProducerBillingInstructionsDto>()
            };
            var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

            var result = _mapper.MapToViewModel(billingData, request, false, false);

            Assert.AreEqual("What do the billing instructions mean?", result.BillingInstructionsDefinitionsDetails.Summary);
            CollectionAssert.AreEqual(
                new List<DefinitionDetail>
                {
                    new("No Action", "No new bill or change to an existing bill is proposed."),
                    new("Initial", "A first bill for this organisation for the year is proposed."),
                    new("Delta", "An additional bill for an increase in liability is proposed."),
                    new("Rebill", "A new reduced bill to replace the previous bill is proposed."),
                    new("Cancel", "Cancellation of the previous bill is proposed.")
                },
                result.BillingInstructionsDefinitionsDetails.Definitions.ToList());
        }

        [TestMethod]
        public void MapToViewModel_Maps_BillingStatusDefinitionsDetails_In_Order()
        {
            var billingData = new ProducerBillingInstructionsResponseDto
            {
                CalculatorRunId = 1,
                RunName = "Test Run",
                PageNumber = 1,
                PageSize = 10,
                TotalRecords = 0,
                Records = new List<ProducerBillingInstructionsDto>()
            };
            var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

            var result = _mapper.MapToViewModel(billingData, request, false, false);

            Assert.AreEqual("What do these statuses mean?", result.BillingStatusDefinitionsDetails.Summary);
            CollectionAssert.AreEqual(
                new List<DefinitionDetail>
                {
                    new("Accepted", "The proposed instruction has been accepted for this run."),
                    new("Rejected", "The proposed instruction has been rejected for this run."),
                    new("Pending", "The proposed instruction has not yet been accepted or rejected."),
                    new("No Status", "The proposed instruction cannot be accepted or rejected.")
                },
                result.BillingStatusDefinitionsDetails.Definitions.ToList());
        }

        [TestMethod]
        public void MapToViewModel_Maps_FilterOptions_In_Display_Order()
        {
            var billingData = new ProducerBillingInstructionsResponseDto();
            var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

            var result = _mapper.MapToViewModel(billingData, request, false, false);

            CollectionAssert.AreEqual(
                new List<BillingInstruction>
                {
                    BillingInstruction.Noaction,
                    BillingInstruction.Initial,
                    BillingInstruction.Delta,
                    BillingInstruction.Rebill,
                    BillingInstruction.Cancel
                },
                result.BillingInstructionOptions);
            CollectionAssert.AreEqual(
                new List<BillingStatus>
                {
                    BillingStatus.Accepted,
                    BillingStatus.Rejected,
                    BillingStatus.Pending,
                    BillingStatus.Noaction
                },
                result.BillingStatusOptions);
        }

        [TestMethod]
        public void MapToViewModel_Maps_StatusCounts()
        {
            var billingData = new ProducerBillingInstructionsResponseDto
            {
                TotalAcceptedRecords = 1,
                TotalRejectedRecords = 2,
                TotalPendingRecords = 3,
                TotalNoStatusRecords = 4
            };
            var request = new BillingInstructionsIndexModel { Page = 1, PageSize = 10 };

            var result = _mapper.MapToViewModel(billingData, request, false, false);

            CollectionAssert.AreEquivalent(
                new Dictionary<BillingStatus, int>
                {
                    [BillingStatus.Accepted] = 1,
                    [BillingStatus.Rejected] = 2,
                    [BillingStatus.Pending] = 3,
                    [BillingStatus.Noaction] = 4
                },
                result.StatusCounts);
        }
    }
}
