namespace FamkesMakeupCollection.Core.Domain.Abstractions;

/// <summary>
/// The bounds of a product's or tool's details. The domain enforces them; the application validates incoming commands
/// against the same values so they fail early with a friendly message.
/// </summary>
public static class CollectionItemLimits
{
    public const int MaxNameLength = 200;
    public const int MaxShortTextLength = 100;
    public const int MaxNotesLength = 2000;
    public const int MaxUrlLength = 500;

    /// <summary>The most labels, such as "Vegan", a product can have.</summary>
    public const int MaxLabels = 15;

    /// <summary>The most identical products (e.g. a backup of a favourite) or tools one entry can count.</summary>
    public const int MaxQuantity = 99;

    /// <summary>The longest a product can be used after opening: 5 years.</summary>
    public const int MaxPeriodAfterOpeningMonths = 60;

    /// <summary>The highest purchase price: one million.</summary>
    public const int MaxPrice = 1_000_000;

    /// <summary>The most pictures of their own someone can add to one item.</summary>
    public const int MaxPictures = 20;

    /// <summary>The largest picture that can be added: 10 MB.</summary>
    public const int MaxPictureBytes = 10 * 1024 * 1024;
}
