using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Kokenz.Shared.Services;
using Kokenz.Web.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();
builder.Services.AddTelerikBlazor();

// Add device-specific services used by the Kokenz.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddSingleton<IUiLayoutResolver, UiLayoutResolver>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAppAuthService, WebClientAppAuthService>();
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<IGoalService, GoalService>();
builder.Services.AddScoped<IHomePageService, HomePageService>();
builder.Services.AddScoped<IPricingPageService, PricingPageService>();
builder.Services.AddScoped<ISignupCheckoutService, SignupCheckoutClient>();

await builder.Build().RunAsync();
