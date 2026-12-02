using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Extensions;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;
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
    ILogger<AcceptRejectConfirmationController> logger)
    : BaseController
{
    [HttpGet("{runId:int}")]
    public async Task<IActionResult> IndexAsync(int runId)
    {
        var organisationCount = ARJourneySessionHelper.GetFromSession(HttpContext.Session).Count;
        if (organisationCount == 0)
            return RedirectToNoSelectionError(runId);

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

        var requestDto = new ProducerBillingInstructionsHttpPutRequestDto
        {
            OrganisationIds = organisationIds,
            Status = nameof(BillingStatus.Rejected),
            ReasonForRejection = reason
        };

        try
        {
            var response = await eprCalculatorApiService.CallApi(
                HttpMethod.Put,
                $"v2/producerBillingInstructions/{runId}",
                body: requestDto);

            response.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error updating producer billing instructions for run {RunId}", runId);
            return RedirectToError();
        }

        var decisionSuccess = ARJourneySessionHelper.CreateDecisionSuccess(HttpContext.Session, BillingStatus.Rejected);
        HttpContext.Session.ClearAllSession();
        HttpContext.Session.SetObject(SessionConstants.BillingDecisionSuccess, decisionSuccess);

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
        if (decisionSuccess == null)
            return RedirectToRoute(RouteNames.BillingInstructionsIndex, new { runId });

        return View(
            ViewNames.RejectionSuccess,
            new RejectionSuccessViewModel { RunId = runId, OrganisationCount = decisionSuccess.Count });
    }

    /// <summary>
    ///     Leaves the success page without the billing instructions page showing the success banner.
    /// </summary>
    [HttpGet("{runId:int}/Done")]
    public IActionResult Done(int runId)
    {
        HttpContext.Session.RemoveKeyIfExists(SessionConstants.BillingDecisionSuccess);
        return RedirectToRoute(RouteNames.BillingInstructionsIndex, new { runId });
    }

    private RedirectToActionResult RedirectToReasonForRejection(int runId) =>
        RedirectToAction(ActionNames.Index, ControllerNames.ReasonForRejectionController, new { runId });
}
