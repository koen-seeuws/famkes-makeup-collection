namespace FamkesMakeupCollection.Application.Abstractions.Commands.UndoEmailChange;

/// <summary>
/// Puts the old email address of an account back, with the link that was emailed to it. Whoever changed it knows the
/// password, so this takes a new one as well. Needs no signed-in user: they can't sign in any more.
/// </summary>
public record UndoEmailChangeCommand : ICommandInterfaces<UndoEmailChangeCommandReply>
{
    public static readonly TimeSpan ValidFor = TimeSpan.FromDays(7);

    public required string Token { get; init; }

    /// <summary>The new password.</summary>
    public required string Password { get; init; }
}

/// <summary>Why the email address was not put back (e.g. the password is too short); no errors when it was.</summary>
public record UndoEmailChangeCommandReply
{
    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool Succeeded => Errors.Count == 0;
}
