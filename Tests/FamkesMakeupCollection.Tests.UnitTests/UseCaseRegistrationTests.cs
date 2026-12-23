using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Infrastructure.EFC;
using FamkesMakeupCollection.Infrastructure.Identity;
using FamkesMakeupCollection.Infrastructure.InciApi;
using FamkesMakeupCollection.Infrastructure.MakeupApi;
using FamkesMakeupCollection.Infrastructure.OpenBeautyFacts;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Handlers are spread over several projects (see CLAUDE.md), and each project registers its own.</summary>
public class UseCaseRegistrationTests
{
    /// <summary>Every command and query, with the interface of its handler.</summary>
    public static TheoryData<string> UseCases => new(Handlers.Keys);

    private static readonly Dictionary<string, Type> Handlers = typeof(ICommand).Assembly.GetTypes()
        .Where(t => t is { IsClass: true, IsAbstract: false })
        .Select(t => (t.Name, Handler: HandlerOf(t)))
        .Where(useCase => useCase.Handler is not null)
        .ToDictionary(useCase => useCase.Name, useCase => useCase.Handler!);

    [Theory]
    [MemberData(nameof(UseCases))]
    public void Every_command_and_query_has_one_handler(string useCase)
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection()
            .AddMakeupCollectionApplicationServices()
            .AddSqlLitePersistenceServices(configuration)
            .AddInciApiServices(configuration)
            .AddOpenBeautyFactsServices(configuration)
            .AddMakeupApiServices(configuration);
        services.AddAccountServices(options => options.UseSqlite("Data Source=:memory:"));

        services.Where(s => s.ServiceType == Handlers[useCase]).Should().ContainSingle();
    }

    private static Type? HandlerOf(Type useCase)
    {
        if (ArgumentOf(useCase, typeof(IQuery<>)) is { } queryReply)
            return typeof(IQueryHandler<,>).MakeGenericType(useCase, queryReply);
        if (ArgumentOf(useCase, typeof(ICommandInterfaces<>)) is { } commandReply)
            return typeof(ICommandHandler<,>).MakeGenericType(useCase, commandReply);

        return typeof(ICommand).IsAssignableFrom(useCase) ? typeof(ICommandHandler<>).MakeGenericType(useCase) : null;
    }

    private static Type? ArgumentOf(Type useCase, Type definition) =>
        useCase.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == definition)?.GetGenericArguments()[0];
}
