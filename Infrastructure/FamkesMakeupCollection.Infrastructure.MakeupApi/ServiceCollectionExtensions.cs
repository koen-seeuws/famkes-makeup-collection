using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;
using FamkesMakeupCollection.Infrastructure.MakeupApi.QueryHandlers.SearchMakeupApiProducts;

namespace FamkesMakeupCollection.Infrastructure.MakeupApi;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers searching products on Makeup API by name. Works without any configuration; the "MakeupApi" section can
    /// change how it is asked.
    /// </summary>
    public static IServiceCollection AddMakeupApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MakeupApiOptions>(configuration.GetSection(MakeupApiOptions.SectionName));

        // The client has its own time limit; see MakeupApiOptions.
        services.AddHttpClient<MakeupApiClient>(client => client.Timeout = Timeout.InfiniteTimeSpan);

        // The products are cached in memory; see MakeupApiOptions.
        services.AddMemoryCache();

        services.AddScoped<IQueryHandler<SearchMakeupApiProductsQuery, IReadOnlyList<SearchMakeupApiProductsQueryReply>>, SearchMakeupApiProductsQueryHandler>();

        return services;
    }
}
