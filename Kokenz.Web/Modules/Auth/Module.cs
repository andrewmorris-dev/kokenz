using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Modules.Auth.Policies;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Kokenz.Web.Platform.Core.Module;
using Microsoft.AspNetCore.Authentication;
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
            options.AddPolicy(AuthPolicyNames.RequireProfile, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ProfileRequirement(null)));

            options.AddPolicy(IdentityPolicyNames.ParentProfile, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ProfileRequirement(ProfileType.Parent)));

            options.AddPolicy(IdentityPolicyNames.Admin, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireRole("admin"));

            options.AddPolicy(IdentityPolicyNames.ActiveAccount, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ActiveAccountRequirement()));
        });

        builder.Services.AddScoped<IAuthorizationHandler, ProfileAuthorizationHandler>();
        builder.Services.AddScoped<IAuthorizationHandler, ActiveAccountAuthorizationHandler>();

        builder.Services.AddScoped<ParentPinService>();
        builder.Services.AddScoped<IPasswordHasher<Profile>, PasswordHasher<Profile>>();
        builder.Services.AddScoped<IActiveProfileContextResolver, ActiveProfileContextResolver>();
        return builder;
    }

    public WebApplication Configure(WebApplication app)
    {
        return app;
    }
}

