using System.Globalization;
using System.Text.RegularExpressions;
using FamkesMakeupCollection.Application.Abstractions.Queries.FindProductByBarcode;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.InciApi;

/// <summary>Turns a product of INCI API into what this app knows about products.</summary>
internal static partial class InciApiProducts
{
    /// <summary>Empty when INCI API knows the barcode, but not what the product is called.</summary>
    public static FindProductByBarcodeQueryReply? ToReply(Barcode barcode, InciApiProduct product)
    {
        if (product.Name is not { } name)
            return null;

        return new FindProductByBarcodeQueryReply
        {
            // As asked for: INCI API can write it with another number of leading zeros.
            Barcode = barcode.Value,
            Name = Limit(name, CollectionItemLimits.MaxNameLength)!,
            Brand = Limit(product.Brand, CollectionItemLimits.MaxShortTextLength),
            Category = InciApiCategories.CategoryOf(product.Category, product.Vertical),
            Type = Limit(InciApiCategories.TypeOf(product.Category), CollectionItemLimits.MaxShortTextLength),
            Labels = ToLabels(product.Labels, product.Spf),
            PeriodAfterOpeningMonths = ToMonths(product.PeriodAfterOpening)
        };
    }

    /// <summary>The labels with the sun protection factor as the last one, and no more than a product can have.</summary>
    internal static IReadOnlyList<string> ToLabels(IReadOnlyList<string> labels, string? spf)
    {
        var spfLabel = ToSpfLabel(spf);

        return labels
            .Where(label => label.Length <= CollectionItemLimits.MaxShortTextLength && !IsSame(label, spfLabel))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(CollectionItemLimits.MaxLabels - (spfLabel is null ? 0 : 1))
            .Concat(spfLabel is null ? [] : [spfLabel])
            .ToList();
    }

    /// <summary>Reads e.g. "12M", "12 months", "1 year" or just "12". Empty when it is something else, or can't be right.</summary>
    internal static int? ToMonths(string? periodAfterOpening)
    {
        if (periodAfterOpening is null || PeriodPattern().Match(periodAfterOpening) is not { Success: true } match)
            return null;

        var number = int.Parse(match.Groups["number"].ValueSpan, CultureInfo.InvariantCulture);
        var months = match.Groups["years"].Success ? number * 12 : number;
        return months is >= 1 and <= CollectionItemLimits.MaxPeriodAfterOpeningMonths ? months : null;
    }

    /// <summary>Reads e.g. "30", "SPF30" or "50+". Empty when there is none.</summary>
    private static string? ToSpfLabel(string? spf)
    {
        if (spf is null || SpfPattern().Match(spf) is not { Success: true } match)
            return null;

        var factor = int.Parse(match.Groups["factor"].ValueSpan, CultureInfo.InvariantCulture);
        return factor > 0 ? $"SPF {factor}{match.Groups["plus"].Value}" : null;
    }

    private static bool IsSame(string label, string? spfLabel) =>
        string.Equals(label.Replace(" ", ""), spfLabel?.Replace(" ", ""), StringComparison.OrdinalIgnoreCase);

    private static string? Limit(string? text, int maxLength) =>
        text is null || text.Length <= maxLength ? text : text[..maxLength].TrimEnd();

    [GeneratedRegex(@"^\s*(?<number>\d{1,3})(\.0+)?\s*(m|mo|mth|mths|months?|(?<years>y|yr|yrs|years?))?\.?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PeriodPattern();

    [GeneratedRegex(@"^\s*(spf)?\s*(?<factor>\d{1,3})(\.0+)?\s*(?<plus>\+)?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SpfPattern();
}
