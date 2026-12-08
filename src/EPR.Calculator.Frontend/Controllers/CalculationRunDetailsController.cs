using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Services;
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

        var controllerName = CalculationRunDetailsPage.GetControllerName(run);

        return controllerName == null
            ? RedirectToAction(ActionNames.Index, ControllerNames.Dashboard)
            : RedirectToAction(ActionNames.Index, controllerName, new { runId });
    }
}
