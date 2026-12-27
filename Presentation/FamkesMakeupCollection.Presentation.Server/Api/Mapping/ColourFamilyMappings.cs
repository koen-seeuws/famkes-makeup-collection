using FamkesMakeupCollection.Application.Abstractions.Commands.AddColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyColourFamilies;
using FamkesMakeupCollection.Presentation.Contracts.ColourFamilies;

namespace FamkesMakeupCollection.Presentation.Server.Api.Mapping;

/// <summary>Turns colour family requests into commands, and colour families into responses.</summary>
internal static class ColourFamilyMappings
{
    public static AddColourFamilyCommand ToCommand(this AddColourFamilyRequest request) => new() { Name = request.Name };

    public static RenameColourFamilyCommand ToCommand(this RenameColourFamilyRequest request, Guid labelKey) => new()
    {
        ColourFamilyKey = labelKey,
        Name = request.Name
    };

    public static GetMyColourFamiliesResponse ToResponse(this GetMyColourFamiliesQueryReply colourFamily) => new()
    {
        Key = colourFamily.Key,
        Name = colourFamily.Name,
        ProductCount = colourFamily.ProductCount
    };
}
