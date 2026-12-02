using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace EPR.Calculator.Frontend.Controllers;

public class BaseController : Controller
{
    protected RedirectToActionResult RedirectToError()
    {
        return RedirectToAction("Index", "StandardError");
    }

    protected RedirectToRouteResult RedirectToBillingInstructions(int runId)
    {
        return RedirectToRoute(RouteNames.BillingInstructionsIndex, new { runId });
    }

    protected RedirectToRouteResult RedirectToNoSelectionError(int runId)
    {
        HttpContext.Session.SetBooleanFlag(SessionConstants.NoSelectionError, true);
        return RedirectToBillingInstructions(runId);
    }
}
