using EPR.Calculator.Frontend.Constants;
using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Extensions;
using EPR.Calculator.Frontend.Helpers;
using EPR.Calculator.Frontend.Models;
using EPR.Calculator.Frontend.Services;
using EPR.Calculator.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EPR.Calculator.Frontend.Controllers;

[Route("[controller]")]
public class SetRunClassificationController(
    IEprCalculatorApiService eprCalculatorApiService,
    ILogger<SetRunClassificationController> logger)
    : BaseController
{
    [Route("{runId:int}")]
    [HttpGet]
    public async Task<IActionResult> Index(int runId)
    {
        var run = await eprCalculatorApiService.GetCalculatorRun(runId);

        if (run == null)
            return RedirectToError();

        if (!run.RunStatus.CanChangeClassification)
            return RedirectToRoute(RouteNames.CalculationRunDetails, new { runId });

        var viewModel = await CreateViewModel(run);

        if (viewModel == null)
            return RedirectToError();

        return View(ViewNames.SetRunClassificationIndex, viewModel);
    }

    [Route("Submit")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(SetRunClassificationFormModel model)
    {
        if (!ModelState.IsValid)
        {
            if (ModelState[nameof(model.RunId)] is { ValidationState: ModelValidationState.Invalid })
                return RedirectToError();

            return await Index(model.RunId);
        }

        return RedirectToAction(nameof(Confirm), new { runId = model.RunId, classification = model.ClassifyRunType });
    }

    [Route("{runId:int}/Confirm")]
    [HttpGet]
    public async Task<IActionResult> Confirm(int runId, RunClassification? classification)
    {
        var run = await eprCalculatorApiService.GetCalculatorRun(runId);

        if (run == null)
            return RedirectToError();

        if (await CheckChange(run, classification) is { } redirect)
            return redirect;

        var reset = ClassificationChangeViewModel.GetBillingReset(run, await eprCalculatorApiService.GetState(run));

        return View(ViewNames.SetRunClassificationConfirm, new ClassificationChangeViewModel(run, classification!.Value, reset));
    }

    [Route("{runId:int}/Confirm")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmSubmit(int runId, RunClassification? classification, BillingReset reset)
    {
        var run = await eprCalculatorApiService.GetCalculatorRun(runId);

        if (run == null)
            return RedirectToError();

        if (await CheckChange(run, classification) is { } redirect)
            return redirect;

        var currentReset = ClassificationChangeViewModel.GetBillingReset(run, await eprCalculatorApiService.GetState(run));

        if (currentReset != reset)
            return RedirectToAction(nameof(Confirm), new { runId, classification });

        if (!await SetClassification(runId, classification!.Value))
            return RedirectToError();

        HttpContext.Session.SetObject(SessionConstants.ClassificationChanged, new ClassificationChanged(runId, classification.Value, reset));

        return RedirectToAction(nameof(Changed), new { runId });
    }

    [Route("{runId:int}/Changed")]
    [HttpGet]
    public async Task<IActionResult> Changed(int runId)
    {
        var run = await eprCalculatorApiService.GetCalculatorRun(runId);

        if (run == null)
            return RedirectToError();

        var changed = HttpContext.Session.GetObject<ClassificationChanged>(SessionConstants.ClassificationChanged);

        return View(ViewNames.SetRunClassificationChanged, new ClassificationChangeViewModel(run, run.RunClassification, changed?.ResetFor(run) ?? BillingReset.None));
    }

    private async Task<IActionResult?> CheckChange(CalculatorRunDto run, RunClassification? classification)
    {
        if (!run.RunStatus.CanChangeClassification)
            return RedirectToRoute(RouteNames.CalculationRunDetails, new { runId = run.RunId });

        var classifications = await GetAvailableClassifications(run);

        if (classifications == null)
            return RedirectToError();

        if (classification is not { } to || !GetOptions(run, classifications).Contains(to))
            return RedirectToAction(nameof(Index), new { runId = run.RunId });

        return null;
    }

    private async Task<bool> SetClassification(int runId, RunClassification classification)
    {
        var result = await eprCalculatorApiService.CallApi(
            HttpMethod.Put,
            "v2/calculatorRuns",
            body: new ClassificationDto
            {
                RunId = runId,
                Classification = classification
            });

        if (!result.IsSuccessStatusCode)
            logger.LogError("API did not return successful ({ResultStatusCode})", result.StatusCode);

        return result.IsSuccessStatusCode;
    }

    private Task<RelativeYearClassificationResponseDto?> GetAvailableClassifications(CalculatorRunDto run) =>
        eprCalculatorApiService.Get<RelativeYearClassificationResponseDto>($"v1/calculatorRuns/{run.RunId}/classifications");

    private static List<RunClassification> GetOptions(CalculatorRunDto run, RelativeYearClassificationResponseDto response)
    {
        IEnumerable<RunClassification> unclassified = run.RunClassification is RunClassification.None ? [] : [RunClassification.None];

        return [.. unclassified.Concat(response.Classifications.Where(c => c != run.RunClassification)).Distinct().Order()];
    }

    private async Task<SetRunClassificationViewModel?> CreateViewModel(CalculatorRunDto run)
    {
        var response = await GetAvailableClassifications(run);

        if (response == null)
            return null;

        var importantSection = ImportantRunClassificationHelper.CreateNotificationViewModel(
            response.Classifications,
            response.ClassifiedRuns,
            run.RelativeYear);

        return new SetRunClassificationViewModel
        {
            RunId = run.RunId,
            RunName = run.RunName,
            RunClassification = run.RunClassification,
            RelativeYear = run.RelativeYear,
            CreatedAt = run.CreatedAt,
            CreatedBy = run.CreatedBy,
            RelativeYearClassifications = response,
            Options = GetOptions(run, response),
            ImportantViewModel = importantSection
        };
    }
}
