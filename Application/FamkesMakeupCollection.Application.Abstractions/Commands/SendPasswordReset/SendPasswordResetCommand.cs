namespace FamkesMakeupCollection.Application.Abstractions.Commands.SendPasswordReset;

/// <summary>
/// Emails somebody who forgot their password a link to choose a new one. Does nothing when nobody has an account with
/// the email address, or when they were sent a link just before. Needs no signed-in user.
/// </summary>
public record SendPasswordResetCommand : ICommand
{
    /// <summary>How long the link works.</summary>
    public static readonly TimeSpan ValidFor = TimeSpan.FromHours(1);

    /// <summary>How long it takes before the same person is sent another link, so nobody can flood their inbox.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    public required string Email { get; init; }
}
