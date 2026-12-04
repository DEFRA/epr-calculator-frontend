using Humanizer;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace EPR.Calculator.Frontend.Helpers
{
    public static class HtmlHelperExtensions
    {
        public static bool HasErrorFor(this ViewDataDictionary viewData, string propertyName)
        {
            return viewData.ModelState[propertyName]?.Errors.Any() == true;
        }

        // EnumExtension.GetDisplayName converts [Description] text to Title Case
        // (the ToTitleCase call in its DescriptionAttribute branch), but the designs
        // need Sentence case. This helper corrects the casing at the point of display
        // rather than changing GetDisplayName, to avoid unforeseen knock-on effects in
        // areas outside the scope of ECV-1058.
        public static string? SentenceCase(this IHtmlHelper html, string? text)
            => text?.Transform(To.LowerCase, To.SentenceCase);
    }
}