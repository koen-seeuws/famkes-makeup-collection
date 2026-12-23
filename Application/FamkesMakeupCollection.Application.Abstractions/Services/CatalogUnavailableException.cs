namespace FamkesMakeupCollection.Application.Abstractions.Services;

/// <summary>
/// The external product catalog (INCI API) could not be reached, is not configured, or refused the request.
/// </summary>
/// <remarks>The message is meant for the user: it says what went wrong without technical detail.</remarks>
public sealed class CatalogUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
