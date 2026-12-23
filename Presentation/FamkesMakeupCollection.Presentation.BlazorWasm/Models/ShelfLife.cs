namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>How long a product still keeps.</summary>
public static class ShelfLife
{
    /// <summary>A product is one to use soon from this many days before it is past its best, like on the dashboard.</summary>
    public const int SoonDays = 60;

    /// <summary>
    /// The day a product is best used by, the way the domain works it out: its expiry date, or the end of its period after
    /// opening when that comes first. Empty when neither is known.
    /// </summary>
    public static DateOnly? UseBy(DateOnly? openedOn, int? periodAfterOpeningMonths, DateOnly? expiresOn)
    {
        var afterOpening = openedOn is { } day && periodAfterOpeningMonths is { } months ? AddMonths(day, months) : (DateOnly?)null;

        return afterOpening < expiresOn ? afterOpening : expiresOn ?? afterOpening;
    }

    /// <summary>Whether a product with this usage status has been opened, and so can have an opening date.</summary>
    public static bool HasBeenOpened(this UsageStatus? status) =>
        status is UsageStatus.InUse or UsageStatus.Finished or UsageStatus.Decluttered;

    /// <summary>Whether a product with this usage status is no longer used, so it doesn't matter any more how long it keeps.</summary>
    public static bool IsDone(this UsageStatus? status) => status is UsageStatus.Finished or UsageStatus.Decluttered;

    /// <summary>The day to use an owned product by. Empty when unknown, or when that doesn't matter (any more).</summary>
    public static DateOnly? RelevantUseBy(this GetMyProductsResponse product) =>
        product.Status == CollectionStatus.Owned && !product.UsageStatus.IsDone() ? product.UseBy : null;

    public static bool IsPast(DateOnly useBy) => useBy < Today;

    /// <summary>Whether the day comes soon, or has already passed.</summary>
    public static bool IsSoonOrPast(DateOnly useBy) => useBy <= Today.AddDays(SoonDays);

    /// <summary>The calendar ends at some point, however unlikely that day is.</summary>
    private static DateOnly AddMonths(DateOnly day, int months) =>
        day <= DateOnly.MaxValue.AddMonths(-months) ? day.AddMonths(months) : DateOnly.MaxValue;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
}
