namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <summary>What became of an account whose email address had to change.</summary>
/// <param name="Before">The account with its old email address. Empty when it still has the same one.</param>
/// <param name="UndoToken">
/// The secret for the link to put the old email address back with. It is not stored and cannot be retrieved later. Empty
/// when nobody ever confirmed that address: it may be a typo, and the link would give the account to somebody else.
/// </param>
/// <param name="Errors">Why it was not changed (e.g. the link has expired).</param>
public record EmailChangedResultDto(AccountDto? Before, string? UndoToken, IReadOnlyList<string> Errors)
{
    public static EmailChangedResultDto Changed(AccountDto before, string? undoToken) => new(before, undoToken, []);
    public static EmailChangedResultDto Unchanged() => new(null, null, []);
    public static EmailChangedResultDto Failure(params string[] errors) => new(null, null, errors);
}
