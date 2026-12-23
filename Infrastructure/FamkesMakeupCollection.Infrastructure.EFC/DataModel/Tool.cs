using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

public class Tool : CollectionItem
{
    public required string Name { get; set; }
    public ToolType Type { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? Colour { get; set; }
    public ItemCondition Condition { get; set; }

    public List<ToolPicture> Pictures { get; set; } = [];
}
