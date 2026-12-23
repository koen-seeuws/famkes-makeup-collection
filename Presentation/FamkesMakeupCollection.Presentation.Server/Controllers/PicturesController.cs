using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.DownloadPicture;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyPicture;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Pictures;
using FamkesMakeupCollection.Presentation.Server.Api.Mapping;
using Domain = FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Presentation.Server.Controllers;

/// <summary>
/// Shows the pictures an owner took of a product or tool. They are added and deleted by saving the item.
/// </summary>
[ApiController]
[Authorize]
[Route("api/pictures/{itemType}/{itemKey:guid}")]
public sealed class PicturesController : ControllerBase
{
    private readonly IUseCaseDispatcher _dispatcher;

    public PicturesController(IUseCaseDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    /// <summary>The image itself; 404 Not Found when the user has no such picture.</summary>
    [HttpGet("{pictureKey:guid}")]
    [Produces("image/jpeg", "image/png", "image/webp")]
    public async Task<IActionResult> GetMyPicture(CollectionItemType itemType, Guid itemKey, Guid pictureKey,
        CancellationToken cancellationToken)
    {
        var picture = await _dispatcher.QueryAsync(new GetMyPictureQuery
        {
            ItemType = itemType.Map<Domain.CollectionItemType>(),
            ItemKey = itemKey,
            PictureKey = pictureKey
        }, cancellationToken);
        if (picture is null)
            return NotFound();

        // A picture never changes: another one gets another key. Only the browser of somebody who may see it keeps it.
        Response.Headers[HeaderNames.CacheControl] = "private, max-age=31536000, immutable";
        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        return File(picture.Content, picture.ContentType);
    }

    /// <summary>
    /// The picture at a public URL, for the browser to add like one from the user's device: other websites rarely let the
    /// browser read their pictures itself.
    /// </summary>
    /// <remarks>A POST, so URLs (which can hold secrets) stay out of logs and other websites can't have it called.</remarks>
    [HttpPost("/api/pictures/download")]
    [Produces("image/jpeg", "image/png", "image/webp")]
    public async Task<IActionResult> DownloadPicture(DownloadPictureRequest request, CancellationToken cancellationToken)
    {
        var picture = await _dispatcher.QueryAsync(new DownloadPictureQuery { Url = request.Url }, cancellationToken);

        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        return File(picture.Content, picture.ContentType);
    }
}
