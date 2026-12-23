using System.Net;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>The server rejected the request's input; <see cref="Errors"/> has one user-facing message per problem.</summary>
/// <remarks>An <see cref="ArgumentException"/>, so pages can treat it like any other invalid input.</remarks>
public sealed class ApiValidationException(IReadOnlyList<string> errors) : ArgumentException(string.Join(" ", errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}

/// <summary>
/// The server, or something it depends on (INCI API or the picture storage), could not be reached; the message says so for
/// the user.
/// </summary>
public sealed class ServiceUnavailableException(string message, Exception? innerException = null) : Exception(message, innerException);

/// <summary>The API replied with an error that is not one of the use cases' own (e.g. 500 Internal Server Error).</summary>
public sealed class ApiException(string message, HttpStatusCode statusCode) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
