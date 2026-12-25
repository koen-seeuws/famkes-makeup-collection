namespace FamkesMakeupCollection.Application.Abstractions.Commands.ChangePassword;

/// <summary>
/// Changes the password of the signed-in user, who has to know the current one. Everywhere else they are signed in, they
/// have to sign in again.
/// </summary>
/// <exception cref="CommandValidationException">E.g. the current password is wrong, or the new one is too short.</exception>
public record ChangePasswordCommand : ICommand
{
    public required string CurrentPassword { get; init; }
    public required string NewPassword { get; init; }
}
