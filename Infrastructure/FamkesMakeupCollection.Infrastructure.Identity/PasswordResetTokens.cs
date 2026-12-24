using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace FamkesMakeupCollection.Infrastructure.Identity;

/// <summary>Writes Identity's tokens to choose a new password in a way that fits in a link, and back.</summary>
/// <remarks>Identity checks them itself: they expire, and stop working once the password has changed.</remarks>
internal static class PasswordResetTokens
{
    public static string ToLink(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    /// <summary>Empty for something that was never a token, which Identity then refuses.</summary>
    public static string FromLink(string token)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return string.Empty;
        }
    }
}
