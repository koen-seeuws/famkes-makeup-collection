using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;
using Resend;

namespace FamkesMakeupCollection.Infrastructure.Resend;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers sending emails with Resend, configured from the "Resend" section (ApiKey, kept in user-secrets or
    /// environment variables, and From).
    /// </summary>
    public static IServiceCollection AddResendServices(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(ResendOptions.SectionName);
        services.Configure<ResendOptions>(section);

        services.AddResend(client =>
            {
                var options = section.Get<ResendOptions>() ?? new ResendOptions();
                client.ApiToken = options.ApiKey ?? string.Empty;
                client.ApiUrl = options.ApiBaseUrl;
            })
            .ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(10));

        services.AddTransient<IEmailService, ResendEmailService>();

        return services;
    }
}
