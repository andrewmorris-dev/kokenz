using Bunit;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Components.Profiles;
using Kokenz.Shared.Results;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.WebClient;

public sealed class ProfileIdleLockBoundaryTests : WebClientTestContext
{
    [Fact]
    public async Task DoesNothingDuringPrerender()
    {
        var profileId = Guid.NewGuid();
        var profileService = new FixedProfileService(Result<ProfileListResult>.Success(new ProfileListResult(
            Profiles: new[]
            {
                new ProfileSummary(
                    profileId,
                    "Parent",
                    ProfileType.Parent,
                    IsActive: true,
                    RequiresPin: true,
                    IsPinLocked: false,
                    SyncStatus: SyncStatus.Synced,
                    LastModifiedOn: DateTimeOffset.UtcNow)
            },
            ActiveProfileId: profileId,
            IsFromCache: false)));

        var session = new CapturingSessionService();

        Services.AddScoped<IProfileService>(_ => profileService);
        Services.AddScoped<IProfileSessionService>(_ => session);

        var navigation = Services.GetRequiredService<NavigationManager>();
        var initial = navigation.Uri;

        RenderWithAuth<ProfileIdleLockBoundary>(parameters => parameters
            .Add(p => p.IdleTimeout, TimeSpan.Zero)
            .Add(p => p.CheckInterval, TimeSpan.FromMilliseconds(5))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddMarkupContent(0, "<p>Child</p>")));

        await Task.Delay(50);

        session.LockCalls.ShouldBe(0);
        navigation.Uri.ShouldBe(initial);
    }

    private sealed class FixedProfileService(Result<ProfileListResult> result) : IProfileService
    {
        public event Action? ProfilesChanged;

        public Task<Result<ProfileListResult>> GetProfilesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
            => Task.FromResult(result);

        public Task<Result<CreateProfileResult>> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public void RaiseChanged() => ProfilesChanged?.Invoke();
    }

    private sealed class CapturingSessionService : IProfileSessionService
    {
        public int LockCalls { get; private set; }

        public Task<Result<SelectProfileResult>> SelectProfileAsync(Guid profileId, string? pin = null, CancellationToken cancellationToken = default)
            => Task.FromResult(Result<SelectProfileResult>.Failure(new ResultProblem("Not used.", "Not used.", 500, Code: "not_used")));

        public Task<Result<LockProfileResult>> LockAsync(CancellationToken cancellationToken = default)
        {
            LockCalls++;
            return Task.FromResult(Result<LockProfileResult>.Success(new LockProfileResult()));
        }

        public Task<Result<ParentPinResetRequestedResult>> RequestParentPinResetAsync(string email, CancellationToken cancellationToken = default)
            => Task.FromResult(Result<ParentPinResetRequestedResult>.Failure(new ResultProblem("Not used.", "Not used.", 500, Code: "not_used")));

        public Task<Result<ParentPinResetConfirmedResult>> ConfirmParentPinResetAsync(string email, string token, string newPin, CancellationToken cancellationToken = default)
            => Task.FromResult(Result<ParentPinResetConfirmedResult>.Failure(new ResultProblem("Not used.", "Not used.", 500, Code: "not_used")));
    }
}

public sealed class ProfileIdleLockBoundaryInteractiveTests : WebClientTestContext
{
    protected override bool RendererIsInteractive => true;

    [Fact]
    public async Task LocksAndNavigatesToProfilesAfterIdle()
    {
        var profileId = Guid.NewGuid();
        var profileService = new FixedProfileService(Result<ProfileListResult>.Success(new ProfileListResult(
            Profiles: new[]
            {
                new ProfileSummary(
                    profileId,
                    "Parent",
                    ProfileType.Parent,
                    IsActive: true,
                    RequiresPin: true,
                    IsPinLocked: false,
                    SyncStatus: SyncStatus.Synced,
                    LastModifiedOn: DateTimeOffset.UtcNow)
            },
            ActiveProfileId: profileId,
            IsFromCache: false)));

        var session = new CapturingSessionService();
        Services.AddScoped<IProfileService>(_ => profileService);
        Services.AddScoped<IProfileSessionService>(_ => session);

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/app");

        var cut = RenderWithAuth<ProfileIdleLockBoundary>(parameters => parameters
            .Add(p => p.IdleTimeout, TimeSpan.Zero)
            .Add(p => p.CheckInterval, TimeSpan.FromMilliseconds(10))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddMarkupContent(0, "<p>Child</p>")));

        // The boundary runs a timer loop without rendering; poll for the side effects.
        var timeout = DateTimeOffset.UtcNow.AddSeconds(5);
        while (DateTimeOffset.UtcNow < timeout
               && (session.LockCalls == 0
                   || !navigation.Uri.Contains("/profiles", StringComparison.OrdinalIgnoreCase)))
        {
            await Task.Delay(25);
        }

        session.LockCalls.ShouldBeGreaterThan(0);
        navigation.Uri.ShouldContain("/profiles");
        navigation.Uri.ShouldContain("returnUrl=%2Fapp");
    }

    private sealed class FixedProfileService(Result<ProfileListResult> result) : IProfileService
    {
        public event Action? ProfilesChanged;

        public Task<Result<ProfileListResult>> GetProfilesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
            => Task.FromResult(result);

        public Task<Result<CreateProfileResult>> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class CapturingSessionService : IProfileSessionService
    {
        public int LockCalls { get; private set; }

        public Task<Result<SelectProfileResult>> SelectProfileAsync(Guid profileId, string? pin = null, CancellationToken cancellationToken = default)
            => Task.FromResult(Result<SelectProfileResult>.Failure(new ResultProblem("Not used.", "Not used.", 500, Code: "not_used")));

        public Task<Result<LockProfileResult>> LockAsync(CancellationToken cancellationToken = default)
        {
            LockCalls++;
            return Task.FromResult(Result<LockProfileResult>.Success(new LockProfileResult()));
        }

        public Task<Result<ParentPinResetRequestedResult>> RequestParentPinResetAsync(string email, CancellationToken cancellationToken = default)
            => Task.FromResult(Result<ParentPinResetRequestedResult>.Failure(new ResultProblem("Not used.", "Not used.", 500, Code: "not_used")));

        public Task<Result<ParentPinResetConfirmedResult>> ConfirmParentPinResetAsync(string email, string token, string newPin, CancellationToken cancellationToken = default)
            => Task.FromResult(Result<ParentPinResetConfirmedResult>.Failure(new ResultProblem("Not used.", "Not used.", 500, Code: "not_used")));
    }
}
