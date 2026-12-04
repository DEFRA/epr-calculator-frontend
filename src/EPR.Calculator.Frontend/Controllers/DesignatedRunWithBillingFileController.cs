using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EPR.Calculator.Frontend.Controllers;

[Route("[controller]")]
public class DesignatedRunWithBillingFileController(
    IEprCalculatorApiService eprCalculatorApiService,
    ILogger<DesignatedRunWithBillingFileController> logger)
    : BaseController
{
    [Route("{runId:int}")]
    public async Task<IActionResult> Index(int runId)
    {
        var viewModel = await CreateViewModel(runId);

        if (viewModel == null)
        {
            logger.LogError("No run details found for runId: {runId}", runId);
            return RedirectToError();
        }

        if (viewModel.Run.BillingRunStatus == BillingRunStatus.None)
            return RedirectToAction(ActionNames.Index, ControllerNames.ClassifyRunConfirmation, new { runId });

        if (viewModel.Run.BillingFile?.IsShared == true)
            return RedirectToAction(ActionNames.Index, CommonUtil.GetControllerName(typeof(CompletedRunController)), new { runId });

        return View(ViewNames.CalculationRunOverviewIndex, viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Submit(int runId)
    {
        if (!ModelState.IsValid)
            return RedirectToAction("Index", new { runId });

        return RedirectToAction("Index", "SendBillingFile", new { runId });
    }

    [HttpGet]
    public async Task<IActionResult> GenerateDraftBillingFile(int runId)
    {
        var result = await TryGenerateDraftBillingFile(runId);

        if (result)
            return RedirectToRoute(new { controller = ControllerNames.CalculationRunOverview, action = "Index",   runId });

        throw new InvalidOperationException($"Failed to generate draft billing file for calculation run {runId}.");
    }

    private async Task<bool> TryGenerateDraftBillingFile(int runId)
    {
        var responseDto = await eprCalculatorApiService.CallApi(
            HttpMethod.Put,
            $"v1/producerBillingInstructionsAccept/{runId}");

        if (!responseDto.IsSuccessStatusCode)
        {
            logger.LogError("Billing instructions acceptance failed for RunId {runId}. StatusCode: {StatusCode}, Reason: {ReasonPhrase}", runId,
             responseDto.StatusCode, responseDto.ReasonPhrase);
            return false;
        }

        return true;
    }

    private async Task<CalculatorRunOverviewViewModel?> CreateViewModel(int runId)
    {
        var runDto = await eprCalculatorApiService.GetCalculatorRun(runId);

        if (runDto == null)
            return null;

        return new CalculatorRunOverviewViewModel
        {
            Run = runDto
        };
    }
}
