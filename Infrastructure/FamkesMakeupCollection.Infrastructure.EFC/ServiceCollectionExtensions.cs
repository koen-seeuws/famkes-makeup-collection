using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Infrastructure.EFC.Access;
using FamkesMakeupCollection.Infrastructure.EFC.Repositories;

namespace FamkesMakeupCollection.Infrastructure.EFC;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSqlLitePersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<MakeupCollectionDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("Database")));

        services.AddRepositories();
        services.AddQueryHandlers();

        return services;
    }

    public static IServiceCollection AddPostgresPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<MakeupCollectionDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Database")));

        services.AddRepositories();
        services.AddQueryHandlers();

        return services;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IRepository<MakeupCollection, string>, MakeupCollectionRepository>();
        services.AddScoped<IRepository<Product, Guid>, ProductRepository>();
        services.AddScoped<IRepository<Tool, Guid>, ToolRepository>();
        services.AddScoped<IUnitOfWork, EntityFrameworkCoreUnitOfWork>();
        services.AddScoped<ReadableCollections>();

        return services;
    }

    private static IServiceCollection AddQueryHandlers(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        var registrations = typeof(ServiceCollectionExtensions).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IQueryHandler<,>))
                .Select(i => (Service: i, Implementation: t)));

        foreach (var (service, implementation) in registrations)
            services.AddScoped(service, implementation);

        return services;
    }
}
