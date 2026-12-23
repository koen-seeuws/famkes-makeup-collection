namespace FamkesMakeupCollection.Infrastructure.OpenBeautyFacts;

/// <summary>Open Beauty Facts access (https://world.openbeautyfacts.org). It is free and open: there is no account or key.</summary>
public sealed class OpenBeautyFactsOptions
{
    public const string SectionName = "OpenBeautyFacts";

    public Uri BaseUrl { get; set; } = new("https://world.openbeautyfacts.org/");

    /// <summary>Open Beauty Facts wants every app to say which one it is, and blocks the ones that don't.</summary>
    public string UserAgent { get; set; } = "MakeupCollectionApp/1.0";

    /// <summary>The most products to choose from.</summary>
    public int SearchLimit { get; set; } = 20;

    /// <summary>How long a search may take. Mostly it is quick, but now and then it takes more than 15 seconds.</summary>
    public TimeSpan SearchTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How long looking up a barcode may take: shorter, as the answer of INCI API waits for it.</summary>
    public TimeSpan LookupTimeout { get; set; } = TimeSpan.FromSeconds(10);
}
