using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor;
using MudBlazor.Services;
using FamkesMakeupCollection.Presentation.BlazorWasm.Security;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// The API is served by the same host as the app, which also holds the login cookie the browser sends along.
builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
    // The longest any request may take; the API services keep the others shorter.
    Timeout = ApiServiceBase.UploadTimeout
});
builder.Services.AddApiServices();

// Who is signed in, asked once from the API when the app starts.
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<AuthenticationStateProvider, ApiAuthenticationStateProvider>();

builder.Services.AddMudServices(options =>
{
    options.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.TopCenter;
    options.SnackbarConfiguration.MaximumOpacity = 100;
});

await builder.Build().RunAsync();
