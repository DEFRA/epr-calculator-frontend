using EPR.Calculator.Frontend.Enums;
using EPR.Calculator.Frontend.Models;

namespace EPR.Calculator.Frontend.ViewModels;

public record ClassificationChangeViewModel(CalculatorRunDto Run, RunClassification To, BillingReset Reset)
{
    public static BillingReset GetBillingReset(CalculatorRunDto run, RunDetailsPageState? state) =>
        run.RunClassification is not (RunClassification.Initial or RunClassification.Recalculation)
            ? BillingReset.None
            : state switch
            {
                RunDetailsPageState.ShareBillingFile => BillingReset.DraftBillingFile,
                RunDetailsPageState.AcceptOrRejectInProgress
                    or RunDetailsPageState.AcceptOrRejectNothingToBill
                    or RunDetailsPageState.AcceptOrRejectAllNoAction
                    or RunDetailsPageState.AcceptOrRejectNothingToBillAfterDraft
                    or RunDetailsPageState.GenerateBillingFile
                    or RunDetailsPageState.GenerateBillingFileDraftOutOfDate
                    or RunDetailsPageState.BillingFileGenerationFailed => BillingReset.BillingDecisions,
                _ => BillingReset.None
            };

    public static string Label(RunClassification classification) =>
        classification is RunClassification.None ? "Unclassified" : classification.ToString();
}

public record ClassificationChanged(int RunId, RunClassification To, BillingReset Reset)
{
    public BillingReset? ResetFor(CalculatorRunDto run) =>
        run.RunId == RunId && run.RunClassification == To ? Reset : null;
}
