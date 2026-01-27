using Microsoft.Extensions.Logging;
using Kokenz.Shared.Services;
using Kokenz.Services;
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

        // Add device-specific services used by the Kokenz.Shared project
        builder.Services.AddSingleton<IFormFactor, FormFactor>();
        builder.Services.AddSingleton<IUiLayoutResolver, UiLayoutResolver>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        builder.Services.AddTelerikBlazor();

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
