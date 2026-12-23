using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Services;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Presentation.Server.Api;

/// <summary>
/// Turns the exceptions the use cases throw into problem details, one status code per kind of exception, so the
/// browser app can throw the same exception again and show its (user-facing) message.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>400 with an <c>errors</c> list: <see cref="CommandValidationException"/>.</item>
/// <item>400: <see cref="ArgumentException"/>, invalid input caught by the domain.</item>
/// <item>400: <see cref="PictureDownloadException"/>, there is no usable picture at the URL.</item>
/// <item>403: <see cref="UnauthorizedAccessException"/>.</item>
/// <item>404: <see cref="KeyNotFoundException"/>, the item does not exist (anymore).</item>
/// <item>409: <see cref="InvalidOperationException"/>, not possible in the item's current state.</item>
/// <item>503: <see cref="CatalogUnavailableException"/>, a product catalog could not be reached or refused the request.</item>
/// <item>503: <see cref="PictureStorageUnavailableException"/>, the picture storage could not be reached.</item>
/// </list>
/// </remarks>
public sealed class ApiExceptionFilter : IExceptionFilter
{
    private readonly ILogger<ApiExceptionFilter> _logger;

    public ApiExceptionFilter(ILogger<ApiExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        var (status, title) = context.Exception switch
        {
            CommandValidationException => (StatusCodes.Status400BadRequest, "The input is not valid."),
            ArgumentException => (StatusCodes.Status400BadRequest, "The input is not valid."),
            PictureDownloadException => (StatusCodes.Status400BadRequest, "The picture could not be downloaded."),
            UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "Not allowed."),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Not found."),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Not possible right now."),
            CatalogUnavailableException => (StatusCodes.Status503ServiceUnavailable, "The product catalog is unavailable."),
            PictureStorageUnavailableException => (StatusCodes.Status503ServiceUnavailable, "The picture storage is unavailable."),
            _ => (0, null)
        };
        if (title is null)
            return; // ASP.NET Core logs the ones that aren't handled here.

        Log(context, status);

        var problem = new ProblemDetails { Status = status, Title = title, Detail = MessageOf(context.Exception) };
        if (context.Exception is CommandValidationException validation)
            problem.Extensions["errors"] = validation.Errors;

        context.Result = new ObjectResult(problem) { StatusCode = status };
        context.ExceptionHandled = true;
    }

    /// <summary>
    /// The exception's message, without the name of the parameter that .NET adds to it, as in "... (Parameter 'name')":
    /// that means nothing to the user.
    /// </summary>
    private static string MessageOf(Exception exception) =>
        exception is ArgumentException { ParamName: { } name }
        && exception.Message.IndexOf($" (Parameter '{name}')", StringComparison.Ordinal) is >= 0 and var end
            ? exception.Message[..end]
            : exception.Message;

    /// <summary>Logs the exception, as ASP.NET Core doesn't when it is handled and the reply only has its message.</summary>
    private void Log(ExceptionContext context, int status)
    {
        // Mistakes in what the user filled in need no stack trace. The others can be a bug as well: .NET and EF Core also
        // throw e.g. InvalidOperationException.
        var isMistake = context.Exception is CommandValidationException or PictureDownloadException;

        // The route instead of the URL, which can hold what the user typed.
        _logger.Log(isMistake ? LogLevel.Information : LogLevel.Warning, isMistake ? null : context.Exception,
            "{Method} {Route} of user {UserId} was refused with a {StatusCode}: {Reason}",
            context.HttpContext.Request.Method, context.ActionDescriptor.AttributeRouteInfo?.Template,
            context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), status, context.Exception.Message);
    }
}
