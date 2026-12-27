namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers one service per API controller of the server, and which collection they are about.</summary>
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddScoped<OpenCollection>();
        services.AddScoped<AccountApiService>();
        services.AddScoped<ProductsApiService>();
        services.AddScoped<ToolsApiService>();
        services.AddScoped<ColourFamiliesApiService>();
        services.AddScoped<LabelsApiService>();
        services.AddScoped<FinishesApiService>();
        services.AddScoped<PicturesApiService>();
        services.AddScoped<FormSavingService>();
        services.AddScoped<CollectionApiService>();
        services.AddScoped<InvitesApiService>();
        services.AddScoped<UsersApiService>();
        return services;
    }
}
