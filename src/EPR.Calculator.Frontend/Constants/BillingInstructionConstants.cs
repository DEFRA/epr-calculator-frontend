namespace EPR.Calculator.Frontend.Constants
{
    /// <summary>
    /// Contains constant values used throughout the Billing Instructions module.
    /// </summary>
    public static class BillingInstructionConstants
    {
        /// <summary>
        /// The key used to store or retrieve the calculation run ID from route data, query strings, or other data structures.
        /// </summary>
        public const string AmendBillingInstructions = "Amend billing instructions";

        public const string AmendBillingInstructionText = "Review or change the billing instructions before sharing the billing file.";

        public const string DraftBillingFile = "Draft billing file";

        public const string DraftBillingFileGenerating = "Draft billing file generating";

        public const string GenerateNewDraftBillingFile = "Generate new draft billing file";

        public const string GenerateFileMessage = "This can take up to 15 minutes.";

        public const string BillingFileOutofDateBanner = "The billing instructions have changed, so the draft billing file is now out of date. You must first {0} before it can be shared with the FSS.";

        public const string GenerateBillingFile = "generate a new draft billing file";

        public const string NoSuggestedBillingInstructionPlaceholder = "-";

        public const string DecisionsIntro = "Your billing decisions will be saved and you must give a reason if you reject.";

        public const string AllNoActionIntro = "All billing instructions are No action. There are no decisions to accept or reject.";

        public const string GenerateDraftBillingFileHeading = "Generate draft billing file";

        public const string AwaitingDecisionsBody = "You can generate a draft billing file when all actionable instructions have a decision and at least one is accepted.";

        public const string ReadyToCheckBody = "All actionable instructions have a decision and at least one is accepted. Check the decisions against your agreed list before generating the draft billing file.";

        public const string NothingToBillHeading = "You do not need to generate a draft billing file";

        public const string NothingAcceptedBody = "No billing instructions have been accepted for this run, so there is nothing to bill or share with the Financial Services Supplier (FSS). You can review your decisions, change the classification or delete the run from calculation details.";

        public const string AllNoActionBody = "No billing instructions have been accepted for this run, so there is nothing to bill or share with the Financial Services Supplier (FSS). You can change the classification or delete the run from calculation details.";
    }
}
