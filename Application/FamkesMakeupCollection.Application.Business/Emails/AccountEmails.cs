using System.Globalization;
using System.Net;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;

namespace FamkesMakeupCollection.Application.Business.Emails;

/// <summary>What the emails about accounts say.</summary>
internal static class AccountEmails
{
    private const string AppName = "Famke's Makeup Collection";

    /// <param name="invitedBy">Who sends the invite, if they have an account.</param>
    public static EmailDto Invite(string to, AccountDto? invitedBy, string link, DateTime expiresAt) => Create(to,
        subject: $"Your invite to {AppName}",
        heading: "You're invited",
        paragraphs:
        [
            invitedBy is null
                ? $"You're invited to create an account on {AppName}."
                : $"{invitedBy.DisplayName} invites you to create an account on {AppName}.",
            $"The link below works once, until {expiresAt.ToString("d MMMM yyyy 'at' HH:mm", CultureInfo.InvariantCulture)} (UTC)."
        ],
        button: "Create your account", link,
        footer: "Didn't expect this invite? Then you can ignore this email.");

    /// <remarks>Goes to whatever address somebody filled in, so it repeats nothing else that they filled in.</remarks>
    public static EmailDto ConfirmEmail(string to, string link, TimeSpan validFor) => Create(to,
        subject: $"Confirm your email address for {AppName}",
        heading: "Confirm your email address",
        paragraphs:
        [
            $"Somebody signed up for {AppName} with this email address. Was it you? Then confirm it, and your account is ready.",
            $"The link below works once, for {validFor.TotalHours:0} hours."
        ],
        button: "Confirm email address", link,
        footer: "Wasn't this you? Then you can ignore this email: no account is created.");

    /// <inheritdoc cref="ConfirmEmail" path="/remarks"/>
    public static EmailDto ConfirmEmailChange(string to, string link, TimeSpan validFor) => Create(to,
        subject: $"Confirm your new email address for {AppName}",
        heading: "Confirm your new email address",
        paragraphs:
        [
            $"Somebody wants to use this email address for their account on {AppName}. Was it you? Then confirm it, and you "
            + "sign in with it from then on.",
            $"The link below works once, for {validFor.TotalHours:0} hours. If you have to sign in first, still do that with "
            + "your old email address."
        ],
        button: "Confirm email address", link,
        footer: "Wasn't this you? Then you can ignore this email: nothing changes.");

    /// <remarks>
    /// Goes to the old address, which may be somebody else's: people also change it to correct a typo. So it says neither
    /// whose account it is, nor the new address.
    /// </remarks>
    /// <param name="undoLink">Puts the old address back. Empty when that address was never confirmed.</param>
    public static EmailDto EmailChanged(string to, string? undoLink, TimeSpan undoWithin) => Create(to,
        subject: $"Your email address for {AppName} was changed",
        heading: "Your email address was changed",
        paragraphs:
        [
            $"The account on {AppName} with this email address now has another one. From now on you sign in with the new "
            + "email address, and emails about the account go there.",
            undoLink is null
                ? $"Wasn't this you? Then somebody else knows your password. Tell an administrator of {AppName} right away, "
                  + "and choose a new password everywhere else you use the same one."
                : "Wasn't this you? Then somebody else knows your password. With the link below you get your account back: you "
                  + "put this email address back, and choose a new password. It works once, for "
                  + $"{undoWithin.TotalDays:0} days. Also choose a new password everywhere else you use the same one."
        ],
        button: undoLink is null ? null : "Get your account back", undoLink,
        footer: "Was this you? Then you can ignore this email.");

    public static EmailDto PasswordReset(AccountDto account, string link, TimeSpan validFor) => Create(account.Email,
        subject: $"Choose a new password for {AppName}",
        heading: "Choose a new password",
        paragraphs:
        [
            $"Hi {account.DisplayName},",
            $"Somebody asked for a new password for your account on {AppName}. "
            + $"The link below works once, for {validFor.TotalMinutes:0} minutes."
        ],
        button: "Choose a new password", link,
        footer: "Wasn't this you? Then you can ignore this email: your password stays the same.");

    /// <param name="button">What the link is for. Empty in an email without a link.</param>
    private static EmailDto Create(string to, string subject, string heading, string[] paragraphs, string? button, string? link,
        string footer) => new()
    {
        To = to,
        Subject = subject,
        Text = string.Join("\n\n", link is null ? [.. paragraphs, footer] : [.. paragraphs, $"{button}: {link}", footer]),
        Html = Html(heading, paragraphs, button, link, footer)
    };

    /// <summary>Tables and inline styles, as email programs know little else.</summary>
    private static string Html(string heading, string[] paragraphs, string? button, string? link, string footer)
    {
        // Names are whatever people filled in.
        static string Encode(string text) => WebUtility.HtmlEncode(text);

        var body = string.Join("\n", paragraphs.Select(p => $"""<p style="margin:0 0 16px">{Encode(p)}</p>"""));
        var action = link is null || button is null ? "" : $"""
            <p style="margin:24px 0"><a href="{Encode(link)}" style="display:inline-block;padding:12px 24px;background:#B83B73;color:#FFFFFF;font-weight:bold;text-decoration:none;border-radius:14px">{Encode(button)}</a></p>
            <p style="margin:0 0 16px;font-size:13px;color:#80566A">Does the button not work? Copy this address to your browser:<br><a href="{Encode(link)}" style="color:#B83B73;word-break:break-all">{Encode(link)}</a></p>
            """;
        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <body style="margin:0;padding:0;background:#FFF5F8">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#FFF5F8">
            <tr><td align="center" style="padding:32px 16px">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:480px;background:#FFFFFF;border-top:4px solid #B83B73;border-radius:14px">
            <tr><td style="padding:32px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:16px;line-height:1.5;color:#4A1F35">
            <p style="margin:0 0 24px;font-weight:bold;color:#B83B73">{Encode(AppName)}</p>
            <h1 style="margin:0 0 16px;font-size:22px">{Encode(heading)}</h1>
            {body}
            {action}
            <p style="margin:0;font-size:13px;color:#80566A">{Encode(footer)}</p>
            </td></tr>
            </table>
            </td></tr>
            </table>
            </body>
            </html>
            """;
    }
}
