namespace FamkesMakeupCollection.Application.Abstractions.Services.Emails;

/// <summary>An email to one person, with the same contents as text and as HTML.</summary>
public record EmailDto
{
    /// <summary>The email address to send it to.</summary>
    public required string To { get; init; }

    public required string Subject { get; init; }
    public required string Text { get; init; }
    public required string Html { get; init; }
}
