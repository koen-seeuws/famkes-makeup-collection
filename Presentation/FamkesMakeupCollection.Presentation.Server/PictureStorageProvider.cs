namespace FamkesMakeupCollection.Presentation.Server;

/// <summary>Where the owners' own pictures are kept: the app setting "PictureStorage:Provider".</summary>
public enum PictureStorageProvider
{
    /// <summary>A folder on disk ("PictureStorage:Disk:Path").</summary>
    Disk,

    /// <summary>An Azure storage account ("PictureStorage:AzureBlobStorage:ConnectionString").</summary>
    AzureBlobStorage
}
