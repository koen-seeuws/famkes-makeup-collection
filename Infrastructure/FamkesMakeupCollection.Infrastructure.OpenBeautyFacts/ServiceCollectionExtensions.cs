using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchCatalogProducts;
using FamkesMakeupCollection.Infrastructure.OpenBeautyFacts.QueryHandlers.SearchCatalogProducts;

namespace FamkesMakeupCollection.Infrastructure.OpenBeautyFacts;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers searching products on Open Beauty Facts by name or barcode. Works without any configuration; the
    /// "OpenBeautyFacts" section can change how it is asked.
    /// </summary>
    public static IServiceCollection AddOpenBeautyFactsServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OpenBeautyFactsOptions>(configuration.GetSection(OpenBeautyFactsOptions.SectionName));

        // The client has its own time limits; see OpenBeautyFactsOptions.
        services.AddHttpClient<OpenBeautyFactsClient>(client => client.Timeout = Timeout.InfiniteTimeSpan);

        services.AddScoped<IQueryHandler<SearchCatalogProductsQuery, IReadOnlyList<SearchCatalogProductsQueryReply>>, SearchCatalogProductsQueryHandler>();

        return services;
    }
}
