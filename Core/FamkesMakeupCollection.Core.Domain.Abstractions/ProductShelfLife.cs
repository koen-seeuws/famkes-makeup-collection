namespace FamkesMakeupCollection.Core.Domain.Abstractions;

/// <summary>How long a product keeps.</summary>
public static class ProductShelfLife
{
    /// <summary>
    /// The day a product is best used by: its expiry date, or the end of its period after opening when that comes first.
    /// Empty when neither is known.
    /// </summary>
    public static DateOnly? UseBy(DateOnly? openedOn, int? periodAfterOpeningMonths, DateOnly? expiresOn)
    {
        var afterOpening = openedOn is { } day && periodAfterOpeningMonths is { } months ? AddMonths(day, months) : (DateOnly?)null;

        return afterOpening < expiresOn ? afterOpening : expiresOn ?? afterOpening;
    }

    /// <summary>
    /// The last day a product can have been opened on: today, or tomorrow, because it is already that day somewhere in the world.
    /// </summary>
    public static DateOnly LatestOpeningDay => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

    /// <summary>The calendar ends at some point, however unlikely that day is.</summary>
    private static DateOnly AddMonths(DateOnly day, int months) =>
        day <= DateOnly.MaxValue.AddMonths(-months) ? day.AddMonths(months) : DateOnly.MaxValue;
}
