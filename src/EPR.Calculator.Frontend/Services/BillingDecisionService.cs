using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.Services;

public interface IBillingDecisionService
{
    /// <summary>
    ///     Saves a billing decision for the given organisations in a calculation run.
    /// </summary>
    /// <returns><see langword="true" /> if the decision was saved; otherwise <see langword="false" />.</returns>
    Task<bool> SaveAsync(int runId, IEnumerable<int> organisationIds, BillingStatus status, string? reasonForRejection);
}

public class BillingDecisionService(
    IEprCalculatorApiService eprCalculatorApiService,
    ILogger<BillingDecisionService> logger)
    : IBillingDecisionService
{
    public async Task<bool> SaveAsync(int runId, IEnumerable<int> organisationIds, BillingStatus status, string? reasonForRejection)
    {
        var request = new ProducerBillingInstructionsHttpPutRequestDto
        {
            OrganisationIds = organisationIds,
            Status = status.ToString(),
            ReasonForRejection = reasonForRejection
        };

        try
        {
            var response = await eprCalculatorApiService.CallApi(
                HttpMethod.Put,
                $"v2/producerBillingInstructions/{runId}",
                body: request);

            response.EnsureSuccessStatusCode();
            return true;
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error updating producer billing instructions for run {RunId}", runId);
            return false;
        }
    }
}
