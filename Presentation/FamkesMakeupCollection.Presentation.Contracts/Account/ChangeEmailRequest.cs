namespace FamkesMakeupCollection.Presentation.Contracts.Account;

/// <summary>Another email address to sign in with, once it is confirmed with the link that is sent to it.</summary>
public record ChangeEmailRequest
{
    public const int MaxEmailLength = 256;

    /// <summary>How long the link to confirm it works.</summary>
    public static readonly TimeSpan ConfirmWithin = TimeSpan.FromDays(1);

    public required string Email { get; init; }

    /// <summary>The current password.</summary>
    public required string Password { get; init; }
}
