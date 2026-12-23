namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

/// <summary>The owner's own picture of a product; it goes when its product goes.</summary>
public class ProductPicture : PictureRow
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
