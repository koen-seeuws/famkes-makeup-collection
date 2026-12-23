namespace FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

/// <summary>There is no picture that can be added at the URL someone gave.</summary>
/// <remarks>The message is meant for the user: it says what went wrong without technical detail.</remarks>
public sealed class PictureDownloadException(string message, Exception? innerException = null)
    : Exception(message, innerException);
