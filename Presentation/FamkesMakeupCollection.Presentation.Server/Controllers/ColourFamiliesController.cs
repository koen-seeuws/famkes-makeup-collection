using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyColourFamilies;
using FamkesMakeupCollection.Presentation.Contracts.ColourFamilies;
using FamkesMakeupCollection.Presentation.Server.Api.Mapping;

namespace FamkesMakeupCollection.Presentation.Server.Controllers;

/// <summary>The colour families of products. Users only change their own, and can read those of a collection that is shared with them.</summary>
[ApiController]
[Authorize]
[Route("api/colour-families")]
public sealed class ColourFamiliesController : ControllerBase
{
    private readonly IUseCaseDispatcher _dispatcher;

    public ColourFamiliesController(IUseCaseDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    /// <summary>The colour families in the user's own collection, or in one that is shared with them (<c>?collection=</c>).</summary>
    [HttpGet]
    public async Task<IReadOnlyList<GetMyColourFamiliesResponse>> GetMyColourFamilies([FromQuery(Name = "collection")] string? collectionKey,
        CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new GetMyColourFamiliesQuery { CollectionKey = collectionKey }, cancellationToken)).Select(colourFamily => colourFamily.ToResponse()).ToList();

    [HttpPost]
    public async Task<IActionResult> AddColourFamily(AddColourFamilyRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(), cancellationToken);
        return NoContent();
    }

    [HttpPut("{key:guid}")]
    public async Task<IActionResult> RenameColourFamily(Guid key, RenameColourFamilyRequest request, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(request.ToCommand(key), cancellationToken);
        return NoContent();
    }

    /// <summary>Deletes a colour family, and takes it off the products that have it.</summary>
    [HttpDelete("{key:guid}")]
    public async Task<IActionResult> DeleteColourFamily(Guid key, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(new DeleteColourFamilyCommand { ColourFamilyKey = key }, cancellationToken);
        return NoContent();
    }
}
