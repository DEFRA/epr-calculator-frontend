using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace EPR.Calculator.Frontend.Controllers;

public class DraftBillingFileController(IEprCalculatorApiService eprCalculatorApiService) : BaseController
{
    [HttpGet("CheckBillingDecisions/{runId:int}", Name = RouteNames.DraftBillingFileCheck)]
    public async Task<IActionResult> Check([FromRoute] int runId, [FromQuery] BillingInstructionsIndexModel request)
    {
        var (run, decisions) = await GetRunAndDecisions(runId);
        var billingInstructionsRouteValues = new RouteValueDictionary
        {
            ["runId"] = runId,
            [nameof(request.OrganisationId)] = request.OrganisationId,
            [nameof(request.BillingInstructions)] = request.BillingInstructions.ToArray(),
            [nameof(request.BillingStatuses)] = request.BillingStatuses.ToArray(),
            ["page"] = request.Page,
            ["pageSize"] = request.PageSize
        };

        return RedirectIfCannotGenerate(run, decisions, billingInstructionsRouteValues)
               ?? View(new CheckBillingDecisionsViewModel
               {
                   Run = run,
                   Decisions = decisions,
                   BillingInstructionsRouteValues = billingInstructionsRouteValues
               });
    }

    [HttpPost("CheckBillingDecisions/{runId:int}", Name = RouteNames.DraftBillingFileGenerate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate([FromRoute] int runId)
    {
        var (run, decisions) = await GetRunAndDecisions(runId);
        var redirect = RedirectIfCannotGenerate(run, decisions, new RouteValueDictionary { ["runId"] = runId });

        if (redirect is not null)
            return redirect;

        var response = await eprCalculatorApiService.CallApi(HttpMethod.Put, $"v1/producerBillingInstructionsAccept/{runId}");
        response.EnsureSuccessStatusCode();

        return RedirectToRoute(RouteNames.DraftBillingFileGenerating, new { runId });
    }

    [HttpGet("DraftBillingFileGenerating/{runId:int}", Name = RouteNames.DraftBillingFileGenerating)]
    public async Task<IActionResult> Generating([FromRoute] int runId)
    {
        var (run, decisions) = await GetRunAndDecisions(runId);

        return View(new DraftBillingFileGeneratingViewModel { Run = run, Decisions = decisions });
    }

    private IActionResult? RedirectIfCannotGenerate(
        CalculatorRunDto run,
        BillingDecisionsViewModel decisions,
        RouteValueDictionary billingInstructionsRouteValues) => run switch
    {
        { RunClassification: not (RunClassification.Initial or RunClassification.Recalculation) } =>
            RedirectToError(),
        { BillingFile.IsShared: true } or { BillingRunStatus: BillingRunStatus.Started } =>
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
