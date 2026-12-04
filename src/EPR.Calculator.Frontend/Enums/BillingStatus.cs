using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace EPR.Calculator.Frontend.Enums
{
    public enum BillingStatus
    {
        [Description("No status")]
        [Display(Description = "The proposed instruction cannot be accepted or rejected.")]
        Noaction = 0,

        [Description("Accepted")]
        [Display(Description = "The proposed instruction has been accepted for this run.")]
        Accepted = 1,

        [Description("Rejected")]
        [Display(Description = "The proposed instruction has been rejected for this run.")]
        Rejected = 2,

        [Description("Pending")]
        [Display(Description = "The proposed instruction has not yet been accepted or rejected.")]
        Pending = 3,
    }
}
