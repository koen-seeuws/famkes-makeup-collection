using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;

namespace FamkesMakeupCollection.Infrastructure.InciApi;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers looking up products by their barcode on INCI API and suggesting new ones, configured from the "InciApi"
    /// section (ApiKey, kept in user-secrets or environment variables).
    /// </summary>
    public static IServiceCollection AddInciApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<InciApiOptions>(configuration.GetSection(InciApiOptions.SectionName));

        // Someone is waiting for the answer.
        services.AddHttpClient<InciApiClient>(client => client.Timeout = TimeSpan.FromSeconds(10));

        // Transient, like the typed HttpClient it uses, so nothing long-lived pins one handler.
        services.AddTransient<IProductCatalogService, InciApiCatalogService>();

        // Lookups are cached in memory; see InciApiOptions.
        services.AddMemoryCache();

        services.AddQueryHandlers();

        return services;
    }

    private static void AddQueryHandlers(this IServiceCollection services)
    {
        var registrations = typeof(ServiceCollectionExtensions).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IQueryHandler<,>))
                .Select(i => (Service: i, Implementation: t)));

        foreach (var (service, implementation) in registrations)
            services.AddScoped(service, implementation);
    }
}
