namespace FamkesMakeupCollection.Application.Abstractions.Commands.CreateInvite;

/// <summary>Creates a single-use invite link to create an account, and can email it (administrators only).</summary>
public record CreateInviteCommand : ICommandInterfaces<CreateInviteCommandReply>
{
    public const int MaxNoteLength = 200;
    public const int MaxEmailLength = 256;
    public static readonly TimeSpan MaxValidity = TimeSpan.FromDays(90);

    /// <summary>Who the invite is meant for, as a reminder.</summary>
    public string? Note { get; init; }

    /// <summary>Where to email the link to. Without it, the administrator sends the link themselves.</summary>
    public string? Email { get; init; }

    public required TimeSpan ValidFor { get; init; }
}

/// <summary>The new invite.</summary>
public record CreateInviteCommandReply
{
    /// <summary>The secret for the invite link; it is not stored and cannot be retrieved later.</summary>
    public required string Token { get; init; }

    public required DateTime ExpiresAt { get; init; }

    /// <summary>Why the invite could not be emailed. The link works all the same, so it can still be sent another way.</summary>
    public string? EmailError { get; init; }
}
