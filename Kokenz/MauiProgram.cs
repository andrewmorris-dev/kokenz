using System;
using System.IO;
using System.Net.Http;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;
using Kokenz.Offline;
using Kokenz.Shared.Offline;
using Kokenz.Shared.Services;
using Kokenz.Services;
using Kokenz.Shared.App.Chores;
using Kokenz.Shared.App.Goals;
using Kokenz.Shared.App.Wallet;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.App.Profiles.Stores;
using Telerik.Blazor.Services;

namespace Kokenz;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => { fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"); });

        builder.AddServiceDefaults();
        ApplyAuthorityOverride(builder.Configuration);

        // Add device-specific services used by the Kokenz.Shared project
        builder.Services.AddSingleton<IFormFactor, FormFactor>();
        builder.Services.AddSingleton<IUiLayoutResolver, UiLayoutResolver>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        builder.Services.AddTelerikBlazor();
        builder.Services.AddAuthorizationCore();
        builder.Services.AddSingleton<IAppAuthorityResolver, AspireAppAuthorityResolver>();
        builder.Services.AddScoped<IAppAuthService, MauiAppAuthService>();
        builder.Services.AddScoped<IAccessTokenProvider>(sp => (IAccessTokenProvider)sp.GetRequiredService<IAppAuthService>());
        builder.Services.AddScoped<AppAuthenticationStateProvider>();
        builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<AppAuthenticationStateProvider>());

        builder.Services.AddSingleton<IDeviceSessionTokenStore, MauiDeviceSessionTokenStore>();
        builder.Services.AddTransient<DeviceSessionHeaderHandler>();

        builder.Services.AddHttpClient("KokenzApi", (sp, client) =>
            {
                var authority = sp.GetRequiredService<IAppAuthorityResolver>().ResolveAuthority();
                if (string.IsNullOrWhiteSpace(authority))
                {
                    throw new InvalidOperationException("Auth authority is required to configure API access.");
                }

                client.BaseAddress = new Uri(authority);
            })
            .AddHttpMessageHandler<DeviceSessionHeaderHandler>();

        builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("KokenzApi"));

        builder.Services.AddDbContext<OfflineDbContext>(options =>
        {
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "kokenz.offline.db");
            options.UseSqlite($"Data Source={dbPath}");
        });
        builder.Services.AddScoped<SqliteOfflineStore>();
        builder.Services.AddScoped<IProfileStore>(sp => sp.GetRequiredService<SqliteOfflineStore>());
        builder.Services.AddScoped<IOfflineCommandStore>(sp => sp.GetRequiredService<SqliteOfflineStore>());
        builder.Services.AddGoalClientServices();
        builder.Services.AddWalletClientServices();
        builder.Services.AddChoreClientServices();
        builder.Services.AddProfileClientServices();

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static void ApplyAuthorityOverride(IConfiguration configuration)
    {
        var authority = AspireAppAuthorityResolver.ResolveAuthority(configuration);
        if (string.IsNullOrWhiteSpace(authority))
        {
            return;
        }

        System.Diagnostics.Debug.WriteLine($"[Kokenz] Resolved authority: {authority}");

        configuration["Auth:Authority"] = authority;
    }
}
