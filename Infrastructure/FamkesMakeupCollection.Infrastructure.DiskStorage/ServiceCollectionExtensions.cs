using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Infrastructure.DiskStorage;

public static class ServiceCollectionExtensions
{
    /// <summary>Keeps pictures in a folder on disk, configured from the "PictureStorage:Disk" section (Path).</summary>
    public static IServiceCollection AddDiskPictureStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DiskStorageOptions>()
            .Bind(configuration.GetSection(DiskStorageOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Path),
                $"Pictures are kept on disk, but '{DiskStorageOptions.SectionName}:{nameof(DiskStorageOptions.Path)}' is missing.")
            .ValidateOnStart();

        services.AddSingleton<IPictureStorageService, DiskPictureStorageService>();

        return services;
    }
}
