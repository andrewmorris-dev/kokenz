using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Policies;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Kokenz.Web.Platform.Core.Module;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;

namespace Kokenz.Web.Modules.Auth;

public class Module : IModule
{
    public WebApplicationBuilder Build(WebApplicationBuilder builder)
    {
        builder.Services.AddRazorPages();
        builder.Services.AddSeeder<Data.Seeder>(RunMode.SingleRun, Environments.Development);

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthPolicies.RequireProfile, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ProfileRequirement(null)));

            options.AddPolicy(AuthPolicies.ParentProfile, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ProfileRequirement(ProfileType.Parent)));

            options.AddPolicy(AuthPolicies.ProfileTokenExchange, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ProfileTokenExchangeRequirement()));

            options.AddPolicy(AuthPolicies.Admin, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireRole("admin"));

            options.AddPolicy(AuthPolicies.ActiveAccount, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ActiveAccountRequirement()));
        });

        builder.Services.AddSingleton<IAuthorizationHandler, ProfileAuthorizationHandler>();
        builder.Services.AddSingleton<IAuthorizationHandler, ProfileTokenExchangeAuthorizationHandler>();
        builder.Services.AddScoped<IAuthorizationHandler, ActiveAccountAuthorizationHandler>();

        builder.Services.AddScoped<ParentPinService>();
        builder.Services.AddScoped<IPasswordHasher<UserProfile>, PasswordHasher<UserProfile>>();
        return builder;
    }

    public WebApplication Configure(WebApplication app)
    {
        return app;
    }
}
