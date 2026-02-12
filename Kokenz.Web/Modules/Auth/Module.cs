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

/// <summary>
/// Auth module registration for services, policies, and seed data.
/// </summary>
public class Module : IModule
{
    /// <summary>
    /// Registers Auth module services with the host application.
    /// </summary>
    public WebApplicationBuilder Build(WebApplicationBuilder builder)
    {
        builder.Services.AddRazorPages();
        builder.Services.AddSeeder<Data.Seeder>(RunMode.SingleRun, Environments.Development, "Preview");

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthPolicyNames.RequireProfile, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ProfileRequirement(null)));

            options.AddPolicy(IdentityPolicyNames.ParentProfile, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ProfileRequirement(ProfileType.Parent)));

            options.AddPolicy(IdentityPolicyNames.ChildProfile, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new ProfileRequirement(ProfileType.Child)));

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

    /// <summary>
    /// Configures the host application pipeline for the Auth module.
    /// </summary>
    public WebApplication Configure(WebApplication app)
    {
        return app;
    }
}
