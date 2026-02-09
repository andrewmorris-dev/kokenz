using System.Security.Claims;
using Bunit;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Shared.Services;
using Kokenz.Test.Helpers;
using Kokenz.Web.Client.State.Profiles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.WebClient;

public abstract class WebClientTestContext : BunitContext
{
    private bool _rendererInfoInitialized;

    protected virtual bool RendererIsInteractive => false;

    protected WebClientTestContext()
    {
        Services.AddAuthorizationCore();
        Services.AddScoped<AuthenticationStateProvider, TestAuthStateProvider>();
        Services.AddSingleton<IAuthorizationService, TestAuthorizationService>();
        Services.AddSingleton<IFormFactor, TestFormFactor>();
        Services.AddSingleton<INotificationService, NoopNotificationService>();
        Services.AddScoped<CreateProfileDialogState>();
        Services.AddScoped<ActiveProfileState>();
        Services.AddScoped<IProfileService, StubProfileService>();
        Services.AddScoped<IProfileSessionService, StubProfileSessionService>();
    }

    protected IRenderedComponent<TComponent> RenderWithAuth<TComponent>(
        Action<ComponentParameterCollectionBuilder<TComponent>>? parameters = null)
        where TComponent : IComponent
    {
        if (!_rendererInfoInitialized)
        {
            // Components under test can check RendererInfo (e.g. to avoid I/O during prerender).
            // bUnit requires it to be explicitly set.
            Renderer.SetRendererInfo(new RendererInfo("Test", isInteractive: RendererIsInteractive));
            _rendererInfoInitialized = true;
        }

        var wrapper = Render<CascadingAuthenticationState>(builder =>
        {
            if (parameters is null)
            {
                builder.AddChildContent<TComponent>();
            }
            else
            {
                builder.AddChildContent(parameters);
            }
        });

        return wrapper.FindComponent<TComponent>();
    }

    private sealed class TestAuthStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var identity = new ClaimsIdentity();
            var principal = new ClaimsPrincipal(identity);
            return Task.FromResult(new AuthenticationState(principal));
        }
    }

    private sealed class TestAuthorizationService : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            IEnumerable<IAuthorizationRequirement> requirements)
            => Task.FromResult(user.Identity?.IsAuthenticated == true
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            string policyName)
            => Task.FromResult(user.Identity?.IsAuthenticated == true
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());
    }

    private sealed class TestFormFactor : IFormFactor
    {
        public string GetFormFactor() => "Web";

        public string GetPlatform() => "Test";
    }

    private sealed class StubProfileService : IProfileService
    {
        public event Action? ProfilesChanged;

        public Task<Result<ProfileListResult>> GetProfilesAsync(
            bool forceRefresh = false,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result<ProfileListResult>.Success(new ProfileListResult(
                Profiles: Array.Empty<ProfileSummary>(),
                ActiveProfileId: null,
                IsFromCache: false)));

        public Task<Result<CreateProfileResult>> CreateProfileAsync(
            CreateProfileRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result<CreateProfileResult>.Success(new CreateProfileResult(
                ProfileId: Guid.NewGuid(),
                Created: true,
                IsPending: false,
                Error: null)));
    }

    private sealed class StubProfileSessionService : IProfileSessionService
    {
        public Task<Result<SelectProfileResult>> SelectProfileAsync(
            Guid profileId,
            string? pin = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result<SelectProfileResult>.Success(new SelectProfileResult(
                ProfileId: profileId,
                ProfileType: ProfileType.Parent,
                DeviceSessionToken: "test-device-session",
                ParentVerifiedUntilUtc: DateTimeOffset.UtcNow.AddMinutes(30))));

        public Task<Result<LockProfileResult>> LockAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(Result<LockProfileResult>.Success(new LockProfileResult()));

        public Task<Result<ParentPinResetRequestedResult>> RequestParentPinResetAsync(
            string email,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result<ParentPinResetRequestedResult>.Success(new ParentPinResetRequestedResult()));

        public Task<Result<ParentPinResetConfirmedResult>> ConfirmParentPinResetAsync(
            string email,
            string token,
            string newPin,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result<ParentPinResetConfirmedResult>.Success(new ParentPinResetConfirmedResult(Guid.NewGuid())));
    }
}
