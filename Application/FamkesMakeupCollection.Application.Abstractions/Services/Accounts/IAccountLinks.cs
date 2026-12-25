namespace FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

/// <summary>The full addresses of the pages that somebody opens from outside the app, e.g. from an email.</summary>
public interface IAccountLinks
{
    /// <summary>The page to create an account with an invite.</summary>
    string ToRegister(string inviteToken);

    /// <summary>The page to confirm an email address.</summary>
    string ToConfirmEmail(string token);

    /// <summary>The page to confirm the new email address of an account.</summary>
    string ToConfirmEmailChange(string token);

    /// <summary>The page to put the old email address of an account back.</summary>
    string ToUndoEmailChange(string token);

    /// <summary>The page to choose a new password.</summary>
    string ToResetPassword(string userId, string token);
}
