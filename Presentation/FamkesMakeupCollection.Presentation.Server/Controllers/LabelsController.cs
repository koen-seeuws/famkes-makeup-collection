using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteLabel;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyLabels;
using FamkesMakeupCollection.Presentation.Contracts.Labels;
using FamkesMakeupCollection.Presentation.Server.Api.Mapping;

namespace FamkesMakeupCollection.Presentation.Server.Controllers;

/// <summary>The labels to mark products with. Users only change their own, and can read those of a collection that is shared with them.</summary>
[ApiController]
[Authorize]
[Route("api/labels")]
public sealed class LabelsController : ControllerBase
{
    private readonly IUseCaseDispatcher _dispatcher;

    public LabelsController(IUseCaseDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    /// <summary>The labels in the user's own collection, or in one that is shared with them (<c>?collection=</c>).</summary>
    [HttpGet]
    public async Task<IReadOnlyList<GetMyLabelsResponse>> GetMyLabels([FromQuery(Name = "collection")] string? collectionKey,
        CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new GetMyLabelsQuery { CollectionKey = collectionKey }, cancellationToken)).Select(label => label.ToResponse()).ToList();

    [HttpPost]
    public async Task<IActionResult> AddLabel(AddLabelRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(), cancellationToken);
        return NoContent();
    }

    [HttpPut("{key:guid}")]
    public async Task<IActionResult> RenameLabel(Guid key, RenameLabelRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(key), cancellationToken);
        return NoContent();
    }

    /// <summary>Deletes a label, and takes it off the products that have it.</summary>
    [HttpDelete("{key:guid}")]
    public async Task<IActionResult> DeleteLabel(Guid key, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(new DeleteLabelCommand { LabelKey = key }, cancellationToken);
        return NoContent();
    }
}
