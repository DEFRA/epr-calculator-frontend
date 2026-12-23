using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Extensions;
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

        var changed = HttpContext.Session.GetObject<ClassificationChanged>(SessionConstants.ClassificationChanged);
        if (changed?.RunId == runId)
            HttpContext.Session.Remove(SessionConstants.ClassificationChanged);

        return await eprCalculatorApiService.GetState(run) is { } state
            ? View(new CalculationRunDetailsViewModel { Run = run, State = state, ClassificationChanged = changed?.RunId == runId ? changed.Reset : null })
            : RedirectToAction(ActionNames.Index, ControllerNames.Dashboard);
    }
}
