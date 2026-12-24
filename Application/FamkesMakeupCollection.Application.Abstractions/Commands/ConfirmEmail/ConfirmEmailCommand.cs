namespace FamkesMakeupCollection.Application.Abstractions.Commands.ConfirmEmail;

/// <summary>
/// Creates the account of somebody who signed up, with the link that was emailed to confirm their email address. Needs no
/// signed-in user.
/// </summary>
public record ConfirmEmailCommand : ICommandInterfaces<ConfirmEmailCommandReply>
{
    public required string Token { get; init; }
}

/// <summary>Why no account was created (e.g. the link has expired); no errors when it was.</summary>
public record ConfirmEmailCommandReply
{
    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool Succeeded => Errors.Count == 0;
}
