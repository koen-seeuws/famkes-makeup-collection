namespace FamkesMakeupCollection.Application.Abstractions.Commands.ResetPassword;

/// <summary>
/// Changes a forgotten password with the link from the email, which can then no longer be used. Needs no signed-in user.
/// </summary>
public record ResetPasswordCommand : ICommandInterfaces<ResetPasswordCommandReply>
{
    public required string UserId { get; init; }
    public required string Token { get; init; }
    public required string Password { get; init; }
}

/// <summary>Why the password was not changed (e.g. it is too short); no errors when it was.</summary>
public record ResetPasswordCommandReply
{
    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool Succeeded => Errors.Count == 0;
}
