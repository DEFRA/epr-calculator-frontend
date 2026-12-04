using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web;
using Newtonsoft.Json;

namespace EPR.Calculator.Frontend.Controllers;

public class DraftBillingFileController(
    IEprCalculatorApiService eprCalculatorApiService,
    ILogger<DraftBillingFileController> logger)
    : BaseController
{
    [HttpGet("CheckBillingDecisions/{runId:int}", Name = RouteNames.DraftBillingFileCheck)]
    public async Task<IActionResult> Check([FromRoute] int runId, [FromQuery] DraftBillingFileJourneyModel journey)
    {
        var (run, decisions) = await GetRunAndDecisions(runId);

        return RedirectIfCannotGenerate(run, decisions, journey.GetBillingInstructionsRouteValues(runId))
               ?? View(new CheckBillingDecisionsViewModel
               {
                   Run = run,
                   Decisions = decisions,
                   Journey = journey
               });
    }

    [HttpPost("CheckBillingDecisions/{runId:int}", Name = RouteNames.DraftBillingFileGenerate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate([FromRoute] int runId, [FromQuery] DraftBillingFileJourneyModel journey)
    {
        try
        {
            var (run, decisions) = await GetRunAndDecisions(runId);
            var redirect = RedirectIfCannotGenerate(run, decisions, journey.GetBillingInstructionsRouteValues(runId));

            if (redirect is not null)
                return redirect;

            var response = await eprCalculatorApiService.CallApi(HttpMethod.Put, $"v1/producerBillingInstructionsAccept/{runId}");
            response.EnsureSuccessStatusCode();

            return RedirectToRoute(run.BillingFile is null ? RouteNames.DraftBillingFileGenerating : RouteNames.DraftBillingFileUpdating, new { runId });
        }
        catch (Exception ex) when (ex is not MicrosoftIdentityWebChallengeUserException)
        {
            logger.LogError(ex, "Failed to start generating the draft billing file for run {RunId}", runId);
            return RedirectToRoute(RouteNames.DraftBillingFileError, journey.GetRouteValues(runId));
        }
    }

    [HttpGet("DraftBillingFileError/{runId:int}", Name = RouteNames.DraftBillingFileError)]
    public IActionResult Error([FromRoute] int runId, [FromQuery] DraftBillingFileJourneyModel journey) =>
        View(new DraftBillingFileErrorViewModel { RunId = runId, Journey = journey });

    [HttpGet("DraftBillingFileGenerating/{runId:int}", Name = RouteNames.DraftBillingFileGenerating)]
    public Task<IActionResult> Generating([FromRoute] int runId) => GeneratingView(runId, isUpdate: false);

    [HttpGet("DraftBillingFileUpdating/{runId:int}", Name = RouteNames.DraftBillingFileUpdating)]
    public Task<IActionResult> Updating([FromRoute] int runId) => GeneratingView(runId, isUpdate: true);

    private async Task<IActionResult> GeneratingView(int runId, bool isUpdate)
    {
        var (run, decisions) = await GetRunAndDecisions(runId);

        return View(nameof(Generating), new DraftBillingFileGeneratingViewModel { Run = run, Decisions = decisions, IsUpdate = isUpdate });
    }

    private IActionResult? RedirectIfCannotGenerate(
        CalculatorRunDto run,
        BillingDecisionsViewModel decisions,
        RouteValueDictionary billingInstructionsRouteValues) => run switch
    {
        { RunClassification: not (RunClassification.Initial or RunClassification.Recalculation) } =>
            RedirectToError(),
        { BillingFile.IsShared: true } or { BillingFile.IsLatest: true } or { BillingRunStatus: BillingRunStatus.Started } =>
            RedirectToAction(ActionNames.Index, ControllerNames.CalculationRunOverview, new { runId = run.RunId }),
        _ when decisions.Pending > 0 || decisions.Accepted == 0 =>
            RedirectToRoute(RouteNames.BillingInstructionsIndex, billingInstructionsRouteValues),
        _ => null
    };

    private async Task<(CalculatorRunDto Run, BillingDecisionsViewModel Decisions)> GetRunAndDecisions(int runId)
    {
        var run = await eprCalculatorApiService.GetCalculatorRun(runId)
                  ?? throw new InvalidOperationException($"No run details found for run {runId}.");

        // The totals are for the whole run whatever the page and filters, so one record is enough.
        var response = await eprCalculatorApiService.CallApi(
            HttpMethod.Post,
            $"v1/producerBillingInstructions/{runId}",
            body: new ProducerBillingInstructionsRequestDto { SearchQuery = new(), PageNumber = 1, PageSize = 1 });
        response.EnsureSuccessStatusCode();

        var billingData = JsonConvert.DeserializeObject<ProducerBillingInstructionsResponseDto>(await response.Content.ReadAsStringAsync())!;

        return (run, BillingDecisionsViewModel.From(billingData));
    }
}
