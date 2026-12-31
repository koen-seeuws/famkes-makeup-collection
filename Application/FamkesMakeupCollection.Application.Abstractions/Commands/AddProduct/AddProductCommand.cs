using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;

public record AddProductCommand : ICommandInterfaces<AddProductCommandReply>
{
    /// <summary>The collection to add it to: one that is shared with the user as an editor. Empty for their own.</summary>
    public string? CollectionKey { get; init; }

    /// <summary>What it is called, e.g. "Matte Velvet Lipstick".</summary>
    public required string Name { get; init; }

    /// <summary>Who makes it. Products are grouped by it.</summary>
    public required string Brand { get; init; }

    /// <summary>What part of a routine it is for.</summary>
    public required ProductCategory Category { get; init; }

    /// <summary>What it is within its category, e.g. "Lipstick" or "Mascara". Empty when unknown.</summary>
    public string? Type { get; init; }

    /// <summary>The range of the brand it belongs to. Empty when unknown.</summary>
    public string? Line { get; init; }

    /// <summary>The colour family of its collection that it belongs to. Empty when unknown; one that no longer exists is left out.</summary>
    public Guid? ColourFamilyKey { get; init; }

    /// <summary>The colour, by name or number, e.g. "04 Rosewood". Empty when it has none.</summary>
    public string? Shade { get; init; }

    /// <summary>The finish of its collection that tells how it looks once it is on. Empty when unknown; one that no longer exists is left out.</summary>
    public Guid? FinishKey { get; init; }

    /// <summary>The limited edition or collaboration, e.g. "Holiday 2026". Empty for the regular range.</summary>
    public string? Edition { get; init; }

    /// <summary>How much is in it, as printed on it, e.g. "3.5 g" or "30 ml". Empty when unknown.</summary>
    public string? Size { get; init; }

    /// <summary>The labels of its collection that it is marked with, in no particular order. Ones that no longer exist are left out.</summary>
    public IReadOnlyList<Guid> LabelKeys { get; init; } = [];

    /// <summary>The digits of its EAN or UPC barcode. Empty when unknown.</summary>
    public string? Barcode { get; init; }

    /// <summary>How many of this exact product there are, backups included. At least one.</summary>
    public int Quantity { get; init; } = 1;

    public CollectionStatus Status { get; init; }

    /// <summary>How far it is through its life. Empty when not tracked, and for wishlist items.</summary>
    public UsageStatus? UsageStatus { get; init; }

    /// <summary>When it was opened. Only kept for a product that has been opened; empty when unknown.</summary>
    public DateOnly? OpenedOn { get; init; }

    /// <summary>How many months it keeps once opened: the number in the open jar symbol. Empty when unknown.</summary>
    public int? PeriodAfterOpeningMonths { get; init; }

    /// <summary>The expiry date printed on it. Empty when there is none, and for wishlist items.</summary>
    public DateOnly? ExpiresOn { get; init; }

    public DateOnly? PurchaseDate { get; init; }

    /// <summary>What all of them together normally cost in the shop, whatever was paid.</summary>
    public decimal? RetailPrice { get; init; }

    /// <summary>What was paid for all of them together.</summary>
    public decimal? PurchasePrice { get; init; }

    /// <summary>Bought new, got as a gift or secondhand. Empty when unknown, and for wishlist items.</summary>
    public PurchaseOrigin? PurchaseOrigin { get; init; }

    public string? Notes { get; init; }

    /// <summary>Absolute http(s) URL of a picture shown on the item's card.</summary>
    public string? ThumbnailUrl { get; init; }

    /// <summary>
    /// The owner's own pictures of the item, in the order they are added: JPEG, PNG or WebP images of at most
    /// <see cref="CollectionItemLimits.MaxPictureBytes"/> each.
    /// </summary>
    public IReadOnlyList<byte[]> Pictures { get; init; } = [];

    /// <summary>
    /// The position in <see cref="Pictures"/>, counted from 0, of the one that represents the item. Empty when that is the
    /// one at <see cref="ThumbnailUrl"/>.
    /// </summary>
    public int? ThumbnailPictureIndex { get; init; }
}

/// <summary>The new product.</summary>
public record AddProductCommandReply
{
    public required Guid Key { get; init; }
}
