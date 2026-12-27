using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteFinish;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyFinishes;
using FamkesMakeupCollection.Presentation.Contracts.Finishes;
using FamkesMakeupCollection.Presentation.Server.Api.Mapping;

namespace FamkesMakeupCollection.Presentation.Server.Controllers;

/// <summary>The finishes products can have. Users only change their own, and can read those of a collection that is shared with them.</summary>
[ApiController]
[Authorize]
[Route("api/finishes")]
public sealed class FinishesController : ControllerBase
{
    private readonly IUseCaseDispatcher _dispatcher;

    public FinishesController(IUseCaseDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    /// <summary>The finishes in the user's own collection, or in one that is shared with them (<c>?collection=</c>).</summary>
    [HttpGet]
    public async Task<IReadOnlyList<GetMyFinishesResponse>> GetMyFinishes([FromQuery(Name = "collection")] string? collectionKey,
        CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new GetMyFinishesQuery { CollectionKey = collectionKey }, cancellationToken)).Select(finish => finish.ToResponse()).ToList();

    [HttpPost]
    public async Task<IActionResult> AddFinish(AddFinishRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(), cancellationToken);
        return NoContent();
    }

    [HttpPut("{key:guid}")]
    public async Task<IActionResult> RenameFinish(Guid key, RenameFinishRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(key), cancellationToken);
        return NoContent();
    }

    /// <summary>Deletes a finish, and takes it off the products that have it.</summary>
    [HttpDelete("{key:guid}")]
    public async Task<IActionResult> DeleteFinish(Guid key, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(new DeleteFinishCommand { FinishKey = key }, cancellationToken);
        return NoContent();
    }
}
