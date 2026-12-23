using FamkesMakeupCollection.Application.Abstractions.Commands.AddLabel;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameLabel;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyLabels;
using FamkesMakeupCollection.Presentation.Contracts.Labels;

namespace FamkesMakeupCollection.Presentation.Server.Api.Mapping;

/// <summary>Turns label requests into commands, and labels into responses.</summary>
internal static class LabelMappings
{
    public static AddLabelCommand ToCommand(this AddLabelRequest request) => new() { Name = request.Name };

    public static RenameLabelCommand ToCommand(this RenameLabelRequest request, Guid labelKey) => new()
    {
        LabelKey = labelKey,
        Name = request.Name
    };

    public static GetMyLabelsResponse ToResponse(this GetMyLabelsQueryReply label) => new()
    {
        Key = label.Key,
        Name = label.Name,
        ProductCount = label.ProductCount
    };
}
