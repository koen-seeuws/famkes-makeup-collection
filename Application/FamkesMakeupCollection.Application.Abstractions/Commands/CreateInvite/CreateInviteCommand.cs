namespace FamkesMakeupCollection.Application.Abstractions.Commands.CreateInvite;

/// <summary>Creates a single-use invite link to create an account (administrators only).</summary>
public record CreateInviteCommand : ICommandInterfaces<CreateInviteCommandReply>
{
    public const int MaxNoteLength = 200;
    public static readonly TimeSpan MaxValidity = TimeSpan.FromDays(90);

    /// <summary>Who the invite is meant for, as a reminder.</summary>
    public string? Note { get; init; }

    public required TimeSpan ValidFor { get; init; }
}

/// <summary>The new invite.</summary>
public record CreateInviteCommandReply
{
    /// <summary>The secret for the invite link; it is not stored and cannot be retrieved later.</summary>
    public required string Token { get; init; }

    public required DateTime ExpiresAt { get; init; }
}
