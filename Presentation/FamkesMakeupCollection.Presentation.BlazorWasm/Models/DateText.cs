using System.Globalization;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>
/// Dates the way people type them, in the order of the app's culture (see "Culture" in appsettings.json): "15/03/2026",
/// "15-3-26" and "15032026".
/// </summary>
public static class DateText
{
    /// <returns>Whether the text can be read. When there is no text, there is no date either.</returns>
    public static bool TryParse(string? text, out DateTime? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(text))
            return true;

        var typed = string.Join('/', text.Split([' ', '/', '-', '.'], StringSplitOptions.RemoveEmptyEntries));
        if (!DateTime.TryParseExact(typed, Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
            return false;

        date = value;
        return true;
    }

    public static string Format(DateTime? date) => date?.ToString("d", CultureInfo.CurrentCulture) ?? string.Empty;

    /// <summary>What to type, e.g. "dd/mm/yyyy".</summary>
    public static string Example => CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern.ToLowerInvariant();

    private static string[] Formats => CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern.StartsWith('M')
        ? ["M/d/yyyy", "M/d/yy", "MMddyyyy", "MMddyy", "yyyy/M/d"]
        : ["d/M/yyyy", "d/M/yy", "ddMMyyyy", "ddMMyy", "yyyy/M/d"];
}
