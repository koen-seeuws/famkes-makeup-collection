using System.Globalization;
using System.Text.RegularExpressions;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;

/// <summary>Reads the texts of a product in an external catalog.</summary>
public static partial class CatalogTexts
{
    /// <summary>Reads e.g. "12M", "12 months", "1 year" or just "12". Empty when it is something else, or can't be right.</summary>
    public static int? ToMonths(string? periodAfterOpening)
    {
        if (periodAfterOpening is null || PeriodPattern().Match(periodAfterOpening) is not { Success: true } match)
            return null;

        var number = int.Parse(match.Groups["number"].ValueSpan, CultureInfo.InvariantCulture);
        var months = match.Groups["years"].Success ? number * 12 : number;
        return months is >= 1 and <= CollectionItemLimits.MaxPeriodAfterOpeningMonths ? months : null;
    }

    /// <summary>Cuts a text off when it is longer than a product can have.</summary>
    public static string? Limit(string? text, int maxLength) =>
        text is null || text.Length <= maxLength ? text : text[..maxLength].TrimEnd();

    /// <summary>The address of a picture. Browsers get to see it, so empty when it is not one on the web, or too long to keep.</summary>
    public static string? PictureUrlOrNull(string? url) =>
        url is { Length: <= CollectionItemLimits.MaxUrlLength } && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            ? url
            : null;

    [GeneratedRegex(@"^\s*(?<number>\d{1,3})(\.0+)?\s*(m|mo|mth|mths|months?|(?<years>y|yr|yrs|years?))?\.?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PeriodPattern();
}
