using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EPR.Calculator.Frontend.Controllers;

[Route("[controller]")]
public class ReasonForRejectionController(IEprCalculatorApiService eprCalculatorApiService)
    : BaseController
{
    [HttpGet("{runId:int}")]
    public async Task<IActionResult> Index(int runId)
    {
        // The reason is kept so it is still there when the user comes back from the confirmation page.
        return await ShowReasonPage(runId, HttpContext.Session.GetString(SessionConstants.RejectionReason));
    }

    [HttpPost("{runId:int}")]
    [ActionName("Index")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IndexPost(int runId, ReasonForRejectionFormModel model)
    {
        if (!ModelState.IsValid)
            return await ShowReasonPage(runId, model.Reason);

        HttpContext.Session.SetString(SessionConstants.RejectionReason, model.Reason!);
        return RedirectToAction(ActionNames.Index, ControllerNames.AcceptRejectConfirmationController, new { runId });
    }

    private async Task<IActionResult> ShowReasonPage(int runId, string? reason)
    {
        // No error here: an empty selection usually means the rejection was already confirmed and the user went back.
        var organisationCount = ARJourneySessionHelper.GetFromSession(HttpContext.Session).Count;
        if (organisationCount == 0)
            return RedirectToBillingInstructions(runId);

        var run = await eprCalculatorApiService.GetCalculatorRun(runId);
        if (run == null)
            return RedirectToError();

        return View(ViewNames.ReasonForRejectionIndex, RejectionViewModel.Create(run, organisationCount, reason));
    }
}
