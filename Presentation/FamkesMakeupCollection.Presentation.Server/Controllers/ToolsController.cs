using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteTool;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyTools;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Presentation.Contracts.Tools;
using FamkesMakeupCollection.Presentation.Contracts.Pictures;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Server.Api;
using FamkesMakeupCollection.Presentation.Server.Api.Mapping;

namespace FamkesMakeupCollection.Presentation.Server.Controllers;

/// <summary>The tools (brushes, sponges, mirrors...) in the signed-in user's collection and wishlist, or in one that is shared with them (<c>?collection=</c>).</summary>
[ApiController]
[Authorize]
[Route("api/tools")]
public sealed class ToolsController : ControllerBase
{
    private readonly IUseCaseDispatcher _dispatcher;

    public ToolsController(IUseCaseDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [HttpGet]
    public async Task<IReadOnlyList<GetMyToolsResponse>> GetMyTools([FromQuery(Name = "collection")] string? collectionKey,
        CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new GetMyToolsQuery { CollectionKey = collectionKey }, cancellationToken)).Select(tool => tool.ToResponse()).ToList();

    /// <summary>Adds a tool, with its pictures.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ItemUpload.MaxRequestBytes)]
    public async Task<AddItemResponse> AddTool([FromJsonPart(ItemUpload.ItemPart)] AddToolRequest request,
        [FromForm(Name = ItemUpload.PicturesPart)] List<IFormFile>? pictures, [FromQuery(Name = "collection")] string? collectionKey,
        CancellationToken cancellationToken)
    {
        var added = await _dispatcher.SendAsync(request.ToCommand(collectionKey, await pictures.ReadAllAsync(cancellationToken)), cancellationToken);
        return new AddItemResponse { Key = added.Key };
    }

    /// <summary>Changes a tool and its pictures.</summary>
    [HttpPut("{key:guid}")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ItemUpload.MaxRequestBytes)]
    public async Task<IActionResult> UpdateTool(Guid key, [FromJsonPart(ItemUpload.ItemPart)] UpdateToolRequest request,
        [FromForm(Name = ItemUpload.PicturesPart)] List<IFormFile>? pictures, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(key, await pictures.ReadAllAsync(cancellationToken)), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{key:guid}")]
    public async Task<IActionResult> DeleteTool(Guid key, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(new DeleteToolCommand { Key = key }, cancellationToken);
        return NoContent();
    }

    [HttpPost("{key:guid}/acquire")]
    public async Task<IActionResult> AcquireTool(Guid key, AcquireItemRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToAcquireToolCommand(key), cancellationToken);
        return NoContent();
    }
}
