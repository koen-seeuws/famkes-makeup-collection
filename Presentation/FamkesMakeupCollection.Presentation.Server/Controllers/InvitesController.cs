using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamkesMakeupCollection.Application.Abstractions.Commands.RevokeInvite;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetInvites;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Infrastructure.Identity;
using FamkesMakeupCollection.Presentation.Contracts.Invites;
using FamkesMakeupCollection.Presentation.Server.Api.Mapping;

namespace FamkesMakeupCollection.Presentation.Server.Controllers;

/// <summary>Invite links to create an account; administrators only.</summary>
[ApiController]
[Authorize(Roles = AccountRoles.Admin)]
[Route("api/invites")]
public sealed class InvitesController : ControllerBase
{
    private readonly IUseCaseDispatcher _dispatcher;

    public InvitesController(IUseCaseDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [HttpGet]
    public async Task<IReadOnlyList<GetInvitesResponse>> GetInvites(CancellationToken cancellationToken) =>
        (await _dispatcher.QueryAsync(new GetInvitesQuery(), cancellationToken)).Select(invite => invite.ToResponse()).ToList();

    [HttpPost]
    public async Task<CreateInviteResponse> CreateInvite(CreateInviteRequest request, CancellationToken cancellationToken) =>
        (await _dispatcher.SendAsync(request.ToCommand(), cancellationToken)).ToResponse();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> RevokeInvite(int id, CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync(new RevokeInviteCommand { Id = id }, cancellationToken);
        return NoContent();
    }
}
