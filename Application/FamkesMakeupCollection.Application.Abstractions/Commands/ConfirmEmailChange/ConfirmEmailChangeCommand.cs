namespace FamkesMakeupCollection.Application.Abstractions.Commands.ConfirmEmailChange;

/// <summary>
/// Changes the email address of the signed-in user, with the link that was emailed to the new one. Only they can use the
/// link: with a typo it ends up with somebody else, who could take over the account with it.
/// </summary>
public record ConfirmEmailChangeCommand : ICommandInterfaces<ConfirmEmailChangeCommandReply>
{
    public required string Token { get; init; }
}

/// <summary>Why the email address was not changed (e.g. the link has expired); no errors when it was.</summary>
public record ConfirmEmailChangeCommandReply
{
    public IReadOnlyList<string> Errors { get; init; } = [];

    public bool Succeeded => Errors.Count == 0;
}
