using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace EPR.Calculator.Frontend.Enums
{
    public enum BillingInstruction
    {
        [Description("No Action")]
        [Display(Description = "No new bill or change to an existing bill is proposed.")]
        Noaction = 0,

        [Description("Initial")]
        [Display(Description = "A first bill for this organisation for the year is proposed.")]
        Initial = 1,

        [Description("Delta")]
        [Display(Description = "An additional bill for an increase in liability is proposed.")]
        Delta = 2,

        [Description("Rebill")]
        [Display(Description = "A new reduced bill to replace the previous bill is proposed.")]
        Rebill = 3,

        [Description("Cancel")]
        [Display(Description = "Cancellation of the previous bill is proposed.")]
        Cancel = 4,
    }
}
