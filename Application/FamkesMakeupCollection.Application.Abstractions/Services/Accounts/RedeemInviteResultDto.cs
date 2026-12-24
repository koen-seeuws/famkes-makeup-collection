namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <summary>What became of somebody who signed up with an invite.</summary>
/// <param name="UserId">The created account's id.</param>
/// <param name="ConfirmationToken">
/// The secret for the link to confirm the email address with, when that has to happen before there is an account. It is not
/// stored and cannot be retrieved later.
/// </param>
/// <param name="Errors">Why neither happened (e.g. the email is already taken).</param>
public record RedeemInviteResultDto(string? UserId, string? ConfirmationToken, IReadOnlyList<string> Errors)
{
    public static RedeemInviteResultDto Success(string userId) => new(userId, null, []);
    public static RedeemInviteResultDto MustConfirm(string confirmationToken) => new(null, confirmationToken, []);
    public static RedeemInviteResultDto Failure(params string[] errors) => new(null, null, errors);
}
