namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <summary>What became of somebody who wants another email address.</summary>
/// <param name="ConfirmationToken">
/// The secret for the link to confirm the new email address with. It is not stored and cannot be retrieved later.
/// </param>
/// <param name="Errors">Why there is none (e.g. the password is wrong).</param>
public record EmailChangeResultDto(string? ConfirmationToken, IReadOnlyList<string> Errors)
{
    public static EmailChangeResultDto MustConfirm(string confirmationToken) => new(confirmationToken, []);
    public static EmailChangeResultDto Failure(params string[] errors) => new(null, errors);
}
