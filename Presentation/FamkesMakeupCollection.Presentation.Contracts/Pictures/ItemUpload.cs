namespace FamkesMakeupCollection.Presentation.Contracts.Pictures;

/// <summary>
/// How a product or tool is sent to be saved, so its new pictures can go along: as multipart/form-data, with
/// the item's details as JSON in one part and every picture as a file in another.
/// </summary>
public static class ItemUpload
{
    /// <summary>The name of the part with the item's details.</summary>
    public const string ItemPart = "item";

    /// <summary>The name of every part with a new picture: a JPEG, PNG or WebP.</summary>
    public const string PicturesPart = "pictures";

    /// <summary>
    /// The most all new pictures together can be: 80 MB. Far more than an item's pictures need, as the browser app makes
    /// them smaller first, and little enough for Cloudflare, which stops requests of more than 100 MB.
    /// </summary>
    public const int MaxPicturesBytes = 80 * 1024 * 1024;

    /// <summary>The largest request that is accepted: the pictures, and room for the item's details.</summary>
    public const int MaxRequestBytes = MaxPicturesBytes + 1024 * 1024;
}
