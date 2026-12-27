using FamkesMakeupCollection.Application.Abstractions.Commands.AddFinish;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameFinish;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyFinishes;
using FamkesMakeupCollection.Presentation.Contracts.Finishes;

namespace FamkesMakeupCollection.Presentation.Server.Api.Mapping;

/// <summary>Turns finish requests into commands, and finishes into responses.</summary>
internal static class FinishMappings
{
    public static AddFinishCommand ToCommand(this AddFinishRequest request) => new() { Name = request.Name };

    public static RenameFinishCommand ToCommand(this RenameFinishRequest request, Guid finishKey) => new()
    {
        FinishKey = finishKey,
        Name = request.Name
    };

    public static GetMyFinishesResponse ToResponse(this GetMyFinishesQueryReply finish) => new()
    {
        Key = finish.Key,
        Name = finish.Name,
        ProductCount = finish.ProductCount
    };
}
