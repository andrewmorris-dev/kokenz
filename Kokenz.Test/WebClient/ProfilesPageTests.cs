using Bunit;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Client.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.WebClient;

public sealed class ProfilesPageTests : WebClientTestContext
{
    [Fact]
    public void PinErrorQueryOpensPinDialogWithMessage()
    {
        var profileId = Guid.NewGuid();
        var profiles = new[]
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
        };

        Services.AddScoped<IProfileService>(_ =>
            new FakeProfileService(Result<ProfileListResult>.Success(new ProfileListResult(
                Profiles: profiles,
                ActiveProfileId: null,
                IsFromCache: false))));

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"/profiles?error=pin_invalid&profileId={profileId:D}");

        var cut = RenderWithAuth<Profiles>();

        cut.WaitForAssertion(() =>
        {
            var dialog = cut.Find(".kokenz-overlay-dialog");
            dialog.TextContent.ShouldContain("Enter PIN");
            dialog.TextContent.ShouldContain("incorrect");
        });
    }

    private sealed class FakeProfileService(Result<ProfileListResult> listResult) : IProfileService
    {
        public event Action? ProfilesChanged;

        public Task<Result<ProfileListResult>> GetProfilesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
            => Task.FromResult(listResult);

        public Task<Result<CreateProfileResult>> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public void RaiseChanged() => ProfilesChanged?.Invoke();
    }
}
