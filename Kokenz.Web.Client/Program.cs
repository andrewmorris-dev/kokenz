using Kokenz.Shared.App.Chores;
using Kokenz.Shared.App.Goals;
using Kokenz.Shared.App.Wallet;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.App.Profiles.Stores;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Kokenz.Shared.Offline;
using Kokenz.Shared.Services;
using Kokenz.Web.Client.Services;
using Kokenz.Web.Client.State.Profiles;
using Kokenz.Web.Client.Stores;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();
builder.Services.AddTelerikBlazor();

// Add device-specific services used by the Kokenz.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddSingleton<IUiLayoutResolver, UiLayoutResolver>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<CreateProfileDialogState>();
builder.Services.AddScoped<ActiveProfileState>();
builder.Services.AddScoped<IAppAuthService, WebClientAppAuthService>();
builder.Services.AddScoped<IAccessTokenProvider, NullAccessTokenProvider>();
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<IHomePageService, HomePageService>();
builder.Services.AddScoped<IPricingPageService, PricingPageService>();
builder.Services.AddScoped<ISignupCheckoutService, SignupCheckoutClient>();
builder.Services.AddScoped<IndexedDbOfflineStore>();
builder.Services.AddScoped<IProfileStore>(sp => sp.GetRequiredService<IndexedDbOfflineStore>());
builder.Services.AddScoped<IOfflineCommandStore>(sp => sp.GetRequiredService<IndexedDbOfflineStore>());
builder.Services.AddGoalClientServices();
builder.Services.AddWalletClientServices();
builder.Services.AddChoreClientServices();
builder.Services.AddProfileClientServices();

await builder.Build().RunAsync();
