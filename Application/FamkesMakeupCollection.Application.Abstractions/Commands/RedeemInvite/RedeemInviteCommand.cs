namespace FamkesMakeupCollection.Application.Abstractions.Commands.RedeemInvite;

/// <summary>
/// Creates an account with an invite link, which can then no longer be used. Unless the invite was emailed to them, people
/// first get an email to confirm their address, as long as sending emails is set up. Needs no signed-in user.
/// </summary>
public record RedeemInviteCommand : ICommandInterfaces<RedeemInviteCommandReply>
{
    public const int MaxNameLength = 100;

    /// <summary>How long the link to confirm the email address works.</summary>
    public static readonly TimeSpan ConfirmWithin = TimeSpan.FromDays(1);

    /// <summary>
    /// How long it takes before signing up again sends another one to the same address, e.g. after a double click. Another
    /// address gets one right away: it corrects the first.
    /// </summary>
    public static readonly TimeSpan ConfirmationInterval = TimeSpan.FromMinutes(1);

    public required string FirstName { get; init; }
    public required string LastName { get; init; }

    /// <summary>Signs the user in; must be unique.</summary>
    public required string Email { get; init; }

    public required string Token { get; init; }
    public required string Password { get; init; }
}

/// <summary>What became of it, or why nothing did (e.g. the email is already taken).</summary>
public record RedeemInviteCommandReply
{
    /// <summary>The created account's id. Empty when they first have to confirm their email address.</summary>
    public string? UserId { get; init; }

    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool Succeeded => Errors.Count == 0;
}
