using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Extensions;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EPR.Calculator.Frontend.Controllers;

/// <summary>
///     Confirms the rejection of the selected billing instructions, then shows that it succeeded.
/// </summary>
[Route("[controller]")]
public class AcceptRejectConfirmationController(
    IEprCalculatorApiService eprCalculatorApiService,
    IBillingDecisionService billingDecisionService,
    ILogger<AcceptRejectConfirmationController> logger)
    : BaseController
{
    [HttpGet("{runId:int}")]
    public async Task<IActionResult> IndexAsync(int runId)
    {
        // No error here: an empty selection usually means the rejection was already confirmed and the user went back.
        var organisationCount = ARJourneySessionHelper.GetFromSession(HttpContext.Session).Count;
        if (organisationCount == 0)
            return RedirectToBillingInstructions(runId);

        var reason = HttpContext.Session.GetString(SessionConstants.RejectionReason);
        if (reason == null)
            return RedirectToReasonForRejection(runId);

        var run = await eprCalculatorApiService.GetCalculatorRun(runId);
        if (run == null)
        {
            logger.LogInformation("Calculator run {RunId} was not found; redirecting to error page", runId);
            return RedirectToError();
        }

        return View(ViewNames.AcceptRejectConfirmationIndex, RejectionViewModel.Create(run, organisationCount, reason));
    }

    [HttpPost("{runId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int runId)
    {
        var organisationIds = ARJourneySessionHelper.GetFromSession(HttpContext.Session);
        if (organisationIds.Count == 0)
            return RedirectToNoSelectionError(runId);

        var reason = HttpContext.Session.GetString(SessionConstants.RejectionReason);
        if (reason == null)
            return RedirectToReasonForRejection(runId);

        if (!await billingDecisionService.SaveAsync(runId, organisationIds, BillingStatus.Rejected, reason))
            return RedirectToError();

        ARJourneySessionHelper.RecordDecisionSuccess(HttpContext.Session, runId, BillingStatus.Rejected);
        return RedirectToAction(nameof(Success), new { runId });
    }

    /// <summary>
    ///     Shows the rejection succeeded. The success details stay in session so the
    ///     billing instructions page can show its banner when the user continues reviewing.
    /// </summary>
    [HttpGet("{runId:int}/Success")]
    public IActionResult Success(int runId)
    {
        var decisionSuccess = HttpContext.Session.GetObject<BillingDecisionSuccessViewModel>(SessionConstants.BillingDecisionSuccess);
        if (decisionSuccess?.RunId != runId)
            return RedirectToBillingInstructions(runId);

        return View(
            ViewNames.RejectionSuccess,
            new RejectionSuccessViewModel { RunId = runId, OrganisationCount = decisionSuccess.Count });
    }

    /// <summary>
    ///     Leaves the success page without the billing instructions page showing the success banner.
    /// </summary>
    [HttpGet("{runId:int}/" + ActionNames.Done)]
    public IActionResult Done(int runId)
    {
        HttpContext.Session.RemoveKeyIfExists(SessionConstants.BillingDecisionSuccess);
        return RedirectToAction(ActionNames.Index, ControllerNames.CalculationRunOverview, new { runId });
    }

    private RedirectToActionResult RedirectToReasonForRejection(int runId) =>
        RedirectToAction(ActionNames.Index, ControllerNames.ReasonForRejectionController, new { runId });
}
