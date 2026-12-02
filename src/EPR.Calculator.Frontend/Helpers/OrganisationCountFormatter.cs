using System.Globalization;

namespace EPR.Calculator.Frontend.Helpers;

public static class OrganisationCountFormatter
{
    /// <summary>
    /// Describes a number of organisations for display, e.g. "1 organisation" or "3,705 organisations".
    /// </summary>
    public static string Describe(int count) => count == 1
        ? "1 organisation"
        : $"{count.ToString("N0", CultureInfo.GetCultureInfo("en-GB"))} organisations";
}
