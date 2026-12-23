namespace FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

/// <summary>The picture storage (a folder on disk, Azure Blob Storage) could not be reached or refused the request.</summary>
/// <remarks>The message is meant for the user: it says what went wrong without technical detail.</remarks>
public sealed class PictureStorageUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
