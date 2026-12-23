namespace FamkesMakeupCollection.Infrastructure.AzureBlobStorage;

/// <summary>The Azure storage account and container the owners' own pictures are kept in.</summary>
public sealed class AzureBlobStorageOptions
{
    public const string SectionName = "PictureStorage:AzureBlobStorage";

    /// <summary>The storage account's connection string, from "Access keys" in the Azure portal.</summary>
    public string? ConnectionString { get; set; }

    /// <summary>The container, created (private) when it does not exist yet.</summary>
    public string ContainerName { get; set; } = "pictures";
}
