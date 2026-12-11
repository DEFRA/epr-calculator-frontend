using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EPR.Calculator.Frontend.Controllers;

public class CalculationRunDetailsController(IEprCalculatorApiService eprCalculatorApiService) : BaseController
{
    [HttpGet("CalculationRunDetails/{runId:int}", Name = RouteNames.CalculationRunDetails)]
    public async Task<IActionResult> Index(int runId)
    {
        var run = await eprCalculatorApiService.GetCalculatorRun(runId);

        if (run == null)
            return RedirectToError();

        if (run.CalculationRunStatus is CalculationRunStatus.Errored)
            return View(ViewNames.CalculationRunDetailsFailed, run);

        var decisions = HasBillingDecisions(run) ? await eprCalculatorApiService.GetBillingDecisions(runId) : null;

        if (CalculationRunStateHelper.GetState(run, decisions) is { } state)
            return View(new CalculationRunDetailsViewModel { Run = run, State = state });

        // Failed billing and runs with nothing to bill still use the old pages.
        var controllerName = CalculationRunDetailsPage.GetControllerName(run);

        return controllerName == null
            ? RedirectToAction(ActionNames.Index, ControllerNames.Dashboard)
            : RedirectToAction(ActionNames.Index, controllerName, new { runId });
    }

    private static bool HasBillingDecisions(CalculatorRunDto run) =>
        run is
        {
            CalculationRunStatus: CalculationRunStatus.Completed,
            RunClassification: RunClassification.Initial or RunClassification.Recalculation,
            BillingRunStatus: not (BillingRunStatus.Started or BillingRunStatus.Errored)
        }
        && run.BillingFile?.IsShared != true;
}
