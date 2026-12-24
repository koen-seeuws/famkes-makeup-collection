using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.SendPasswordReset;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

namespace FamkesMakeupCollection.Infrastructure.Identity;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers cookie sign-in with ASP.NET Core Identity (accounts by invitation only), stored with the given
    /// database provider.
    /// </summary>
    public static IServiceCollection AddAccountServices(this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureDatabase)
    {
        services.AddDbContext<AccountsDbContext>(configureDatabase);

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies();

        services.AddIdentityCore<AppUser>(options =>
            {
                // Accounts sign in with their email address, which is also stored as the user name; any
                // character an email address may contain is fine.
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters = string.Empty;

                // Length over composition rules (NIST SP 800-63B).
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AccountsDbContext>()
            .AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>()
            .AddSignInManager()
            // Makes the tokens to choose a new password.
            .AddTokenProvider<DataProtectorTokenProvider<AppUser>>(TokenOptions.DefaultProvider);

        services.Configure<DataProtectionTokenProviderOptions>(options =>
            options.TokenLifespan = SendPasswordResetCommand.ValidFor);

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "FamkesMakeupCollection.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;
            options.LoginPath = AccountPaths.Login;
            options.AccessDeniedPath = "/";
        });

        // Keep the keys that protect the login cookie in the database, so restarts don't sign everybody out.
        services.AddDataProtection()
            .SetApplicationName("FamkesMakeupCollection")
            .PersistKeysToDbContext<AccountsDbContext>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IAccountService, AccountService>();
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
