namespace FamkesMakeupCollection.Application.Abstractions.Services.Emails;

/// <summary>An email could not be sent: sending emails is not set up, or the email service refused it or could not be reached.</summary>
/// <remarks>The message is meant for administrators: it says what went wrong, and which setting to check.</remarks>
public sealed class EmailUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
