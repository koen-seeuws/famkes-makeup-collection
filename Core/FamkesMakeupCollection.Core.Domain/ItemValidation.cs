using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Core.Domain.Abstractions.CollectionItemLimits;

namespace FamkesMakeupCollection.Core.Domain;

/// <summary>Validates and normalises an item before it changes.</summary>
internal static class ItemValidation
{
    public static Product Validated(Product product)
    {
        var owned = product.Status == CollectionStatus.Owned;
        var normalised = product with
        {
            Name = Required(product.Name, "name", MaxNameLength),
            Brand = Required(product.Brand, "brand", MaxShortTextLength),
            Type = Optional(product.Type, "type", MaxShortTextLength),
            Line = Optional(product.Line, "line", MaxShortTextLength),
            Shade = Optional(product.Shade, "shade", MaxShortTextLength),
            Edition = Optional(product.Edition, "edition", MaxShortTextLength),
            Size = Optional(product.Size, "size", MaxShortTextLength),
            Labels = Names(product.Labels, "labels", MaxLabels),
            Barcode = string.IsNullOrWhiteSpace(product.Barcode) ? null : Barcode.Parse(product.Barcode).Value,
            Notes = Optional(product.Notes, "notes", MaxNotesLength),
            ThumbnailUrl = OptionalUrl(product.ThumbnailUrl, "thumbnailUrl"),
            // An item on the wishlist has not been bought yet, so it can't be opened or go off either.
            PurchaseOrigin = owned ? product.PurchaseOrigin : null,
            UsageStatus = owned ? product.UsageStatus : null,
            ExpiresOn = owned ? product.ExpiresOn : null,
            OpenedOn = owned && product.UsageStatus is (UsageStatus.InUse or UsageStatus.Finished or UsageStatus.Decluttered)
                ? product.OpenedOn
                : null
        };

        EnsureDefined(normalised.Category, "category");
        if (normalised.Finish is { } finish)
            EnsureDefined(finish, "finish");
        if (normalised.UsageStatus is { } usageStatus)
            EnsureDefined(usageStatus, "usageStatus");
        if (normalised.PeriodAfterOpeningMonths is < 1 or > MaxPeriodAfterOpeningMonths)
            throw new ArgumentOutOfRangeException("periodAfterOpeningMonths", normalised.PeriodAfterOpeningMonths,
                $"The period after opening must be between 1 and {MaxPeriodAfterOpeningMonths} months.");
        if (normalised.OpenedOn > ProductShelfLife.LatestOpeningDay)
            throw new ArgumentOutOfRangeException("openedOn", normalised.OpenedOn, "A product cannot have been opened in the future.");
        EnsureValidCommon(normalised.Status, normalised.Quantity, normalised.PurchasePrice, normalised.PurchaseOrigin);

        return normalised;
    }

    public static Tool Validated(Tool tool)
    {
        var normalised = tool with
        {
            Name = Required(tool.Name, "name", MaxNameLength),
            Brand = Optional(tool.Brand, "brand", MaxShortTextLength),
            Model = Optional(tool.Model, "model", MaxShortTextLength),
            Colour = Optional(tool.Colour, "colour", MaxShortTextLength),
            Notes = Optional(tool.Notes, "notes", MaxNotesLength),
            ThumbnailUrl = OptionalUrl(tool.ThumbnailUrl, "thumbnailUrl"),
            // An item on the wishlist has not been bought yet.
            PurchaseOrigin = tool.Status == CollectionStatus.Owned ? tool.PurchaseOrigin : null
        };

        EnsureDefined(normalised.Type, "type");
        EnsureDefined(normalised.Condition, "condition");
        EnsureValidCommon(normalised.Status, normalised.Quantity, normalised.PurchasePrice, normalised.PurchaseOrigin);

        return normalised;
    }

    public static void EnsureValidPrice(decimal? price, string paramName)
    {
        if (price < 0)
            throw new ArgumentOutOfRangeException(paramName, price, "A price cannot be negative.");
        if (price > MaxPrice)
            throw new ArgumentOutOfRangeException(paramName, price, $"A price cannot be higher than {MaxPrice}.");
    }

    private static void EnsureValidCommon(CollectionStatus status, int quantity, decimal? purchasePrice, PurchaseOrigin? purchaseOrigin)
    {
        EnsureDefined(status, nameof(status));
        if (quantity is < 1 or > MaxQuantity)
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, $"The quantity must be between 1 and {MaxQuantity}.");
        EnsureValidPrice(purchasePrice, nameof(purchasePrice));
        if (purchaseOrigin is { } origin)
            EnsureDefined(origin, nameof(purchaseOrigin));
    }

    private static void EnsureDefined<TEnum>(TEnum value, string name) where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(name, value, $"Unknown {name}.");
    }

    private static string Required(string value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required.", name);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"{name} cannot be longer than {maxLength} characters.", name);
        // PostgreSQL cannot store it.
        if (trimmed.Contains('\0'))
            throw new ArgumentException($"{name} contains a character that cannot be stored.", name);

        return trimmed;
    }

    private static string? Optional(string? value, string name, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : Required(value, name, maxLength);

    /// <summary>A list of names (labels) trimmed, without blanks or duplicates (ignoring case), in their original order.</summary>
    private static IReadOnlyList<string> Names(IReadOnlyList<string>? values, string name, int maxCount)
    {
        var normalised = (values ?? [])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => Required(value, name, MaxShortTextLength))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalised.Count > maxCount)
            throw new ArgumentException($"A product cannot have more than {maxCount} {name}.", name);

        return normalised;
    }

    /// <summary>An optional absolute http(s) URL, e.g. of a thumbnail image.</summary>
    private static string? OptionalUrl(string? value, string name)
    {
        var url = Optional(value, name, MaxUrlLength);

        if (url is not null && !(Uri.TryCreate(url, UriKind.Absolute, out var uri)
                                 && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
            throw new ArgumentException($"{name} must be an absolute http(s) URL.", name);

        return url;
    }
}
