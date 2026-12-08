using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace EPR.Calculator.Frontend.Enums
{
    public enum BillingStatus
    {
        [Description("No status")]
        [Display(Description = "The proposed instruction cannot be accepted or rejected.", Order = 4)]
        Noaction = 0,

        [Description("Accepted")]
        [Display(Description = "The proposed instruction has been accepted for this run.", Order = 1)]
        Accepted = 1,

        [Description("Rejected")]
        [Display(Description = "The proposed instruction has been rejected for this run.", Order = 2)]
        Rejected = 2,

        [Description("Pending")]
        [Display(Description = "The proposed instruction has not yet been accepted or rejected.", Order = 3)]
        Pending = 3,
    }
}
