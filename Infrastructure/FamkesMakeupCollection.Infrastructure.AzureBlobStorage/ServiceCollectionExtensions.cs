using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Infrastructure.AzureBlobStorage;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Keeps pictures in Azure Blob Storage, configured from the "PictureStorage:AzureBlobStorage" section
    /// (ConnectionString, kept in user-secrets or environment variables, and ContainerName).
    /// </summary>
    public static IServiceCollection AddAzureBlobPictureStorage(this IServiceCollection services, IConfiguration configuration)
    {
        const string connectionStringSetting =
            $"{AzureBlobStorageOptions.SectionName}:{nameof(AzureBlobStorageOptions.ConnectionString)}";

        services.AddOptions<AzureBlobStorageOptions>()
            .Bind(configuration.GetSection(AzureBlobStorageOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                $"Pictures are kept in Azure Blob Storage, but '{connectionStringSetting}' is missing.")
            .Validate(options => string.IsNullOrWhiteSpace(options.ConnectionString) || IsConnectionString(options.ConnectionString),
                $"'{connectionStringSetting}' is not the connection string of an Azure storage account.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ContainerName),
                $"'{AzureBlobStorageOptions.SectionName}:{nameof(AzureBlobStorageOptions.ContainerName)}' cannot be empty.")
            .ValidateOnStart();

        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<AzureBlobStorageOptions>>().Value;
            return new BlobContainerClient(options.ConnectionString, options.ContainerName, CreateClientOptions());
        });
        services.AddSingleton<IPictureStorageService, AzureBlobPictureStorageService>();

        return services;
    }

    /// <summary>Someone is waiting for the picture: give up sooner than the SDK's defaults (minutes) do.</summary>
    private static BlobClientOptions CreateClientOptions() => new()
    {
        Retry = { MaxRetries = 2, NetworkTimeout = TimeSpan.FromSeconds(30) }
    };

    private static bool IsConnectionString(string value)
    {
        try
        {
            _ = new BlobServiceClient(value);
            return true;
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            return false;
        }
    }
}
