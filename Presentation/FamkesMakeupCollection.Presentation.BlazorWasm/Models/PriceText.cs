using System.Globalization;
using System.Text.RegularExpressions;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>
/// Prices the way people type them, whatever the culture: "22,95", "22.95", "€ 5", "1.250,50" and "1,250.50".
/// </summary>
public static partial class PriceText
{
    /// <returns>Whether the text can be read. When there is no text, there is no price either.</returns>
    public static bool TryParse(string? text, out decimal? price)
    {
        price = null;
        var amount = SpacesAndCurrencySymbols().Replace(text ?? string.Empty, string.Empty);
        if (amount.Length == 0)
            return true;

        if (Amount().Match(amount) is not { Success: true } match)
            return false;

        var whole = match.Groups["whole"].Value.Replace(".", "").Replace(",", "");
        if (!decimal.TryParse($"0{whole}.{match.Groups["cents"].Value}0", NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            return false;

        price = value;
        return true;
    }

    /// <summary>With two decimals, in the app's culture (see "Culture" in appsettings.json).</summary>
    public static string Format(decimal? price) => price?.ToString("F2", CultureInfo.CurrentCulture) ?? string.Empty;

    [GeneratedRegex(@"[\s\p{Sc}]")]
    private static partial Regex SpacesAndCurrencySymbols();

    // The last separator is the decimal one, unless exactly three digits follow it: "1.250" is one thousand two hundred fifty.
    [GeneratedRegex(@"^(?=.*[0-9])(?<whole>[1-9][0-9]{0,2}(?<thousands>[.,])[0-9]{3}(\k<thousands>[0-9]{3})*|[0-9]*)((?!\k<thousands>)[.,](?<cents>[0-9]{0,2}))?$",
        RegexOptions.ExplicitCapture)]
    private static partial Regex Amount();
}
