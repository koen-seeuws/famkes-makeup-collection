namespace FamkesMakeupCollection.Infrastructure.MakeupApi;

/// <summary>Makeup API access (https://makeup-api.herokuapp.com). It is free and open: there is no account or key.</summary>
public sealed class MakeupApiOptions
{
    public const string SectionName = "MakeupApi";

    public Uri BaseUrl { get; set; } = new("https://makeup-api.herokuapp.com/");

    /// <summary>The most products to choose from.</summary>
    public int SearchLimit { get; set; } = 20;

    /// <summary>How long getting all products may take: mostly 6 to 8 seconds, and longer when Makeup API was asleep.</summary>
    public TimeSpan DownloadTimeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>How long the products are kept before getting them again. They hardly ever change.</summary>
    public TimeSpan ProductsCacheDuration { get; set; } = TimeSpan.FromDays(7);
}
