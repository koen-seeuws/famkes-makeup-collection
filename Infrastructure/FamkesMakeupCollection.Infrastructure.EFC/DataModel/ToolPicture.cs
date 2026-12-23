namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

/// <summary>The owner's own picture of a tool; it goes when its tool goes.</summary>
public class ToolPicture : PictureRow
{
    public int ToolId { get; set; }
    public Tool Tool { get; set; } = null!;
}
