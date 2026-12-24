namespace FamkesMakeupCollection.Presentation.Contracts.Invites;

/// <summary>A new invite link to create an account.</summary>
public record CreateInviteRequest
{
    public const int MaxNoteLength = 200;
    public const int MaxEmailLength = 256;
    public static readonly TimeSpan MaxValidity = TimeSpan.FromDays(90);

    /// <summary>Who the invite is for, to recognise it in the list.</summary>
    public string? Note { get; init; }
    /// <summary>Where to email the link to; nowhere when empty.</summary>
    public string? Email { get; init; }
    /// <summary>How long the link works.</summary>
    public required TimeSpan ValidFor { get; init; }
}
