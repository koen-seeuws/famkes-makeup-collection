using System.Globalization;
using System.Text.RegularExpressions;
using FamkesMakeupCollection.Application.Abstractions.Queries.FindProductByBarcode;
using FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;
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
            Name = CatalogTexts.Limit(name, CollectionItemLimits.MaxNameLength)!,
            Brand = CatalogTexts.Limit(product.Brand, CollectionItemLimits.MaxShortTextLength),
            Category = CatalogCategories.CategoryOf(product.Category, product.Vertical),
            Type = CatalogTexts.Limit(CatalogCategories.TypeOf(product.Category), CollectionItemLimits.MaxShortTextLength),
            Labels = ToLabels(product.Labels, product.Spf),
            PeriodAfterOpeningMonths = CatalogTexts.ToMonths(product.PeriodAfterOpening),
            ThumbnailUrl = product.ImageUrls.Select(CatalogTexts.PictureUrlOrNull).FirstOrDefault(url => url is not null)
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

    [GeneratedRegex(@"^\s*(spf)?\s*(?<factor>\d{1,3})(\.0+)?\s*(?<plus>\+)?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SpfPattern();
}
