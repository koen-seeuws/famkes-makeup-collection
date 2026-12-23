using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.LeaveCollection;
using FamkesMakeupCollection.Application.Abstractions.Commands.StopSharingCollection;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetCollectionMembers;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollections;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollectionSummary;
using FamkesMakeupCollection.Presentation.Contracts.Collection;
using FamkesMakeupCollection.Presentation.Server.Api.Mapping;

namespace FamkesMakeupCollection.Presentation.Server.Controllers;

/// <summary>The signed-in user's collection as a whole: figures for the dashboard, and who it is shared with.</summary>
[ApiController]
[Authorize]
[Route("api/collection")]
public sealed class CollectionController : ControllerBase
{
    private readonly IUseCaseDispatcher _dispatcher;

    public CollectionController(IUseCaseDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    /// <summary>Figures about the user's own collection, or one that is shared with them (<c>?collection=</c>).</summary>
    [HttpGet("summary")]
    public async Task<GetMyCollectionSummaryResponse> GetMyCollectionSummary([FromQuery(Name = "collection")] string? collectionKey,
        CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new GetMyCollectionSummaryQuery { CollectionKey = collectionKey }, cancellationToken)).ToResponse();

    /// <summary>Who the user shares their collection with.</summary>
    [HttpGet("members")]
    public async Task<IReadOnlyList<GetCollectionMembersResponse>> GetCollectionMembers(CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new GetCollectionMembersQuery(), cancellationToken)).Select(member => member.ToResponse()).ToList();

    [HttpPost("members")]
    public async Task<IActionResult> ShareCollection(ShareCollectionRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(), cancellationToken);
        return NoContent();
    }

    [HttpPut("members/{userId}")]
    public async Task<IActionResult> ChangeMemberRole(string userId, ChangeMemberRoleRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(userId), cancellationToken);
        return NoContent();
    }

    [HttpDelete("members/{userId}")]
    public async Task<IActionResult> StopSharingCollection(string userId, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(new StopSharingCollectionCommand { UserId = userId }, cancellationToken);
        return NoContent();
    }

    /// <summary>The collections the user can open: their own first, then the ones that are shared with them.</summary>
    [HttpGet("/api/collections")]
    public async Task<IReadOnlyList<GetMyCollectionsResponse>> GetMyCollections(CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new GetMyCollectionsQuery(), cancellationToken)).Select(collection => collection.ToResponse()).ToList();

    /// <summary>Gives up the user's access to a collection that is shared with them.</summary>
    [HttpPost("/api/collections/{collectionKey}/leave")]
    public async Task<IActionResult> LeaveCollection(string collectionKey, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(new LeaveCollectionCommand { CollectionKey = collectionKey }, cancellationToken);
        return NoContent();
    }
}
