using Kokenz.Shared.App.Chores;
using Kokenz.Shared.App.Goals;
using Kokenz.Shared.App.Wallet;
using Kokenz.Shared.App.Profiles;
using Kokenz.Web.Client.Services;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Options;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Modules.Gateway.Health;
using Kokenz.Web.Modules.Gateway.Services;
using Kokenz.Web.Platform.Core.Health;
using Kokenz.Web.Platform.Core.Module;
using Kokenz.Web.Platform.Core.Services;
using Duende.IdentityServer;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Kokenz.Web.Modules.Gateway;

public class Module : IModule
{
    public WebApplicationBuilder Build(WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString("kokenz");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'kokenz' is not configured. Ensure the AppHost references the database resource or set ConnectionStrings:kokenz.");
        }

        builder.Services.AddSingleton<NpgsqlDataSource>(_ =>
        {
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
            return dataSourceBuilder.Build();
        });

        builder.Services.AddDbContext<AppDb>((serviceProvider, options) =>
        {
            var dataSource = serviceProvider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
        builder.Services.AddModuleDbInterfaces(typeof(AppDb));
        builder.Services.AddHealthChecks()
            .AddCheck<DbHealthCheck>(
                "db",
                failureStatus: HealthStatus.Unhealthy,
                tags: new[] { HealthTags.Ready, HealthTags.Database });

        builder.Services.AddDbContext<AppDbReadOnly>((serviceProvider, options) =>
        {
            var dataSource = serviceProvider.GetRequiredService<NpgsqlDataSource>();
            options.UseNpgsql(dataSource);
        });
        builder.Services.AddModuleDbInterfaces(typeof(AppDbReadOnly));

        var authOptions = builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
        var relaxPreviewCookies = builder.Configuration.GetValue("Kokenz:Preview:RelaxCookies", false);

        builder.Services.AddOptions<AuthOptions>()
            .Bind(builder.Configuration.GetSection(AuthOptions.SectionName));

        builder.Services.AddSingleton(authOptions.ParentPin);

        var certificate = AuthCertificateLoader.LoadOptional(authOptions.DataProtection);
        if (certificate is null && !IsLocalLikeEnvironment(builder.Environment))
        {
            throw new InvalidOperationException("Auth:DataProtection:CertificateBase64 is required.");
        }

        var keyPath = ResolveKeyPath(builder.Environment);
        Directory.CreateDirectory(keyPath);

        var dataProtectionBuilder = builder.Services.AddDataProtection()
            .PersistKeysToDbContext<AppDb>()
            .SetApplicationName("Kokenz");
        if (certificate is not null)
        {
            dataProtectionBuilder.ProtectKeysWithCertificate(certificate);
        }

        builder.Services.AddIdentity<AppUser, AppRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<AppDb>()
            .AddDefaultTokenProviders();
        builder.Services.AddScoped<SignInManager<AppUser>, AccountAccessSignInManager>();

        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "kokenz.auth";
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
        });

        var authority = authOptions.Authority ?? authOptions.IssuerUri;
        var hasAuthority = !string.IsNullOrWhiteSpace(authority);
        if (!hasAuthority && !IsLocalLikeEnvironment(builder.Environment))
        {
            throw new InvalidOperationException("Auth:Authority or Auth:IssuerUri is required to configure JWT bearer authentication.");
        }

        var authBuilder = builder.Services.AddAuthentication(options =>
            {
                options.DefaultScheme = "Kokenz";
                options.DefaultChallengeScheme = "Kokenz";
            })
            .AddPolicyScheme("Kokenz", displayName: null, policy =>
            {
                policy.ForwardDefaultSelector = context =>
                {
                    var authHeader = context.Request.Headers.Authorization.ToString();
                    if (!string.IsNullOrWhiteSpace(authHeader)
                        && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                        && hasAuthority)
                    {
                        return JwtBearerDefaults.AuthenticationScheme;
                    }

                    return IdentityConstants.ApplicationScheme;
                };
            })
            ;

        if (hasAuthority)
        {
            authBuilder.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Authority = authority;
                options.Audience = authOptions.ApiScope;
                options.RequireHttpsMetadata = !IsLocalLikeEnvironment(builder.Environment);
            });
        }

        var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
        var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
        if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
        {
            authBuilder.AddGoogle(options =>
            {
                options.ClientId = googleClientId;
                options.ClientSecret = googleClientSecret;
                options.SignInScheme = IdentityConstants.ExternalScheme;
            });
        }

        builder.Services.AddIdentityServer(options =>
            {
                options.EmitStaticAudienceClaim = true;
                options.UserInteraction.LoginUrl = "/Account/Login";
                options.UserInteraction.LogoutUrl = "/Account/Logout";

                if (!string.IsNullOrWhiteSpace(authOptions.IssuerUri))
                {
                    options.IssuerUri = authOptions.IssuerUri;
                }

                if (!string.IsNullOrWhiteSpace(authOptions.LicenseKey))
                {
                    options.LicenseKey = authOptions.LicenseKey;
                }

                options.KeyManagement.Enabled = true;
                options.KeyManagement.DataProtectKeys = true;
                options.KeyManagement.KeyPath = keyPath;

                if (relaxPreviewCookies)
                {
                    // idsrv.session is owned by IdentityServer's AuthenticationOptions and defaults to SameSite=None.
                    options.Authentication.CookieSameSiteMode = SameSiteMode.Lax;
                    options.Authentication.CheckSessionCookieSameSiteMode = SameSiteMode.Lax;
                }
            })
            .AddAspNetIdentity<AppUser>()
            .AddKeyManagement()
            .AddInMemoryIdentityResources(IdentityServerConfig.IdentityResources)
            .AddInMemoryApiScopes(IdentityServerConfig.GetApiScopes(authOptions))
            .AddInMemoryClients(IdentityServerConfig.GetClients(authOptions))
            .AddOperationalStore(options =>
            {
                options.DefaultSchema = "auth";
                options.ConfigureDbContext = storeBuilder =>
                    storeBuilder.UseNpgsql(connectionString, npgsql =>
                    {
                        npgsql.MigrationsHistoryTable("__DuendePersistedGrantHistory", "auth");
                        npgsql.MigrationsAssembly(typeof(AppDb).Assembly.FullName);
                    });

                options.EnableTokenCleanup = true;
                options.TokenCleanupInterval = 3600;
            });
        if (relaxPreviewCookies)
        {
            // Preview deployments run behind a TLS terminator (e.g., tailscale serve). PostConfigure
            // ensures these values win even if Identity/IdentityServer register later option updates.
            builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, ApplyPreviewCookieRelaxation);
            builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityServerConstants.DefaultCookieAuthenticationScheme, ApplyPreviewCookieRelaxation);
            builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityServerConstants.ExternalCookieAuthenticationScheme, ApplyPreviewCookieRelaxation);
            builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ExternalScheme, ApplyPreviewCookieRelaxation);
            builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.TwoFactorRememberMeScheme, ApplyPreviewCookieRelaxation);
            builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.TwoFactorUserIdScheme, ApplyPreviewCookieRelaxation);
        }

        // Ensure Gateway endpoints always return a Result envelope for auth failures (401/403).
        builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, Infrastructure.GatewayAuthorizationMiddlewareResultHandler>();

        builder.Services.AddScoped<Kokenz.Shared.App.Goals.IGoalService, GoalService>();
        builder.Services.AddScoped<IWalletService, WalletService>();
        builder.Services.AddScoped<IChoreService, ChoreService>();
        builder.Services.AddScoped<IProfileService, ServerProfileService>();
        builder.Services.AddScoped<IProfileSessionService, ServerProfileSessionService>();
        builder.Services.AddScoped<PricingCatalogService>();
        builder.Services.AddScoped<IHomePageService, HomePageService>();
        builder.Services.AddScoped<IPricingPageService, PricingPageService>();
        builder.Services.AddScoped<IForgotPasswordPageService, ForgotPasswordPageService>();
        builder.Services.AddScoped<IManageEmailPageService, ManageEmailPageService>();
        builder.Services.AddScoped<IResendEmailConfirmationPageService, ResendEmailConfirmationPageService>();
        builder.Services.AddScoped<ISignupCheckoutService, SignupCheckoutService>();
        builder.Services.AddScoped<IBaseUrlResolver, BaseUrlResolver>();

        return builder;
    }

    private static void ApplyPreviewCookieRelaxation(CookieAuthenticationOptions options)
    {
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    }

    public WebApplication Configure(WebApplication app)
    {
        LogKeyManagementSettings(app);
        return app;
    }

    private static string ResolveKeyPath(IHostEnvironment environment)
    {
        var home = Environment.GetEnvironmentVariable("HOME");
        if (string.IsNullOrWhiteSpace(home))
        {
            home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        if (string.IsNullOrWhiteSpace(home))
        {
            home = environment.ContentRootPath;
        }

        return Path.Combine(home, "idsrv-keys");
    }

    private static void LogKeyManagementSettings(WebApplication app)
    {
        var keyPath = ResolveKeyPath(app.Environment);
        if (app.Logger.IsEnabled(LogLevel.Information))
        {
            app.Logger.LogInformation("IdentityServer key management path: {KeyPath}", keyPath);
        }

        var authOptions = app.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
        if (IsLocalLikeEnvironment(app.Environment)
            && string.IsNullOrWhiteSpace(authOptions.DataProtection.CertificateBase64)
            && app.Logger.IsEnabled(LogLevel.Warning))
        {
            app.Logger.LogWarning(
                "Auth data protection certificate not configured. Data protection keys are not protected in local-like environments.");
        }
    }

    private static bool IsLocalLikeEnvironment(IHostEnvironment environment)
        => environment.IsDevelopment()
           || environment.IsEnvironment("Testing")
           || environment.IsEnvironment("Preview");
}
