namespace FamkesMakeupCollection.Infrastructure.InciApi;

/// <summary>INCI API access: the key of an account (https://inciapi.com).</summary>
public sealed class InciApiOptions
{
    public const string SectionName = "InciApi";

    public string? ApiKey { get; set; }

    public Uri BaseUrl { get; set; } = new("https://inciapi.com/v1/");

    /// <summary>
    /// How long a product that was found is kept before asking INCI API again. It hardly changes, and every lookup
    /// counts towards a monthly limit.
    /// </summary>
    public TimeSpan ProductCacheDuration { get; set; } = TimeSpan.FromDays(30);

    /// <summary>How long a barcode is remembered as unknown: only briefly, as INCI API can get to know it.</summary>
    public TimeSpan UnknownBarcodeCacheDuration { get; set; } = TimeSpan.FromMinutes(10);

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
