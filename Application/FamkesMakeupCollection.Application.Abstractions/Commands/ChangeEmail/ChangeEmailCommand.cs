namespace FamkesMakeupCollection.Application.Abstractions.Commands.ChangeEmail;

/// <summary>
/// Emails the signed-in user a link to confirm their new email address. Until they do, they keep signing in with the old
/// one. Asking again replaces the earlier link, e.g. to correct a typo.
/// </summary>
/// <exception cref="CommandValidationException">E.g. the password is wrong, or somebody else has that address.</exception>
/// <exception cref="InvalidOperationException">Sending emails is not set up, so nobody can confirm anything.</exception>
public record ChangeEmailCommand : ICommand
{
    public const int MaxEmailLength = 256;

    /// <summary>How long the link to confirm the new email address works.</summary>
    public static readonly TimeSpan ConfirmWithin = TimeSpan.FromDays(1);

    /// <summary>
    /// How long it takes before asking again sends another link to the same address, e.g. after a double click. Another
    /// address gets one right away: it corrects the first.
    /// </summary>
    public static readonly TimeSpan ConfirmationInterval = TimeSpan.FromMinutes(1);

    public required string Email { get; init; }

    /// <summary>The current password: whoever has the email address of an account can choose a new password for it.</summary>
    public required string Password { get; init; }
}
