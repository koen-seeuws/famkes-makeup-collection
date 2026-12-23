using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Infrastructure.PictureDownload;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers downloading pictures from URLs on the public internet.</summary>
    public static IServiceCollection AddPictureDownload(this IServiceCollection services)
    {
        services.AddHttpClient<IPictureDownloadService, HttpPictureDownloadService>(client =>
            {
                // Some websites refuse requests that don't say what they come from.
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; PictureDownload/1.0)");

                // Websites that can choose shouldn't send a newer format, like AVIF.
                client.DefaultRequestHeaders.Accept.ParseAdd("image/jpeg");
                client.DefaultRequestHeaders.Accept.ParseAdd("image/png");
                client.DefaultRequestHeaders.Accept.ParseAdd("image/webp");
                client.DefaultRequestHeaders.Accept.ParseAdd("*/*;q=0.1");
            })
            // Those log whole URLs.
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                ConnectCallback = PublicInternet.ConnectAsync,
                // A proxy would do the connecting itself, unchecked.
                UseProxy = false,
                UseCookies = false,
                MaxAutomaticRedirections = 5
            });

        return services;
    }
}
