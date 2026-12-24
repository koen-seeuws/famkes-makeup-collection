namespace FamkesMakeupCollection.Infrastructure.Resend;

/// <summary>Resend API access: an API key from https://resend.com/api-keys, and a sender on a domain that is verified there.</summary>
public sealed class ResendOptions
{
    public const string SectionName = "Resend";

    /// <summary>A key with only "Sending access" is enough.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Who the emails come from, e.g. <c>Famke's Makeup Collection &lt;makeup@example.com&gt;</c>.</summary>
    public string? From { get; set; }

    public string ApiBaseUrl { get; set; } = "https://api.resend.com";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(From);
}
