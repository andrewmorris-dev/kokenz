using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Microsoft.AspNetCore.Components;

namespace Kokenz.Shared.Pages;

public abstract class ProfilesPageComponent : ComponentBase, IDisposable
{
    protected static readonly string[] DefaultAvatarPool =
    [
        "_content/Kokenz.Shared/img/assets/avatars/avatar-purple-mask.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-blue-laugh.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-green-love.png"
    ];

    [Inject] protected IProfileService ProfileService { get; set; } = null!;

    protected readonly List<ProfileSummary> _profiles = [];
    protected bool _isLoading = true;
    protected bool _showCreateForm;
    protected bool _isSubmitting;
    protected string _newProfileName = string.Empty;
    protected ProfileType _newProfileType = ProfileType.Child;
    protected string? _errorMessage;
    protected string? _statusMessage;

    protected bool HasProfiles => _profiles.Count > 0;

    protected virtual string[] AvatarPool => DefaultAvatarPool;

    private bool _disposed;

    protected override async Task OnInitializedAsync()
    {
        ProfileService.ProfilesChanged += HandleProfilesChanged;
        await LoadProfilesAsync();
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        if (disposing)
        {
            ProfileService.ProfilesChanged -= HandleProfilesChanged;
        }

        _disposed = true;
    }

    protected async Task LoadProfilesAsync(bool forceRefresh = false)
    {
        _isLoading = true;
        _errorMessage = null;
        await InvokeAsync(StateHasChanged);

        var result = await ProfileService.GetProfilesAsync(forceRefresh);
        if (!result.TryGetValueOrError("Failed to load profiles.", out var list, out var error))
        {
            _errorMessage = error;
        }
        else
        {
            _profiles.Clear();
            _profiles.AddRange(list.Profiles);
        }

        _isLoading = false;
        await InvokeAsync(StateHasChanged);
    }

    protected async Task CreateProfileAsync()
    {
        _errorMessage = null;
        _statusMessage = null;

        if (string.IsNullOrWhiteSpace(_newProfileName))
        {
            _errorMessage = "Profile name is required.";
            return;
        }

        _isSubmitting = true;
        await InvokeAsync(StateHasChanged);

        var result = await ProfileService.CreateProfileAsync(new CreateProfileRequest(_newProfileName, _newProfileType));
        if (!result.TryGetValueOrError("Profile creation failed.", out var created, out var error))
        {
            _errorMessage = error;
        }
        else
        {
            _statusMessage = created.IsPending
                ? "Profile saved locally and will sync when online."
                : "Profile created.";
            _newProfileName = string.Empty;
            _showCreateForm = false;
            await LoadProfilesAsync();
        }

        _isSubmitting = false;
        await InvokeAsync(StateHasChanged);
    }

    protected void ToggleCreateForm()
    {
        _showCreateForm = !_showCreateForm;
    }

    protected void HandleProfilesChanged()
    {
        _ = InvokeAsync(() => LoadProfilesAsync());
    }

    protected string ResolveAvatar(ProfileSummary profile)
    {
        if (AvatarPool.Length == 0)
        {
            return DefaultAvatarPool[0];
        }

        var hash = profile.Id.GetHashCode();
        if (hash == int.MinValue)
        {
            hash = 0;
        }

        var index = Math.Abs(hash) % AvatarPool.Length;
        return AvatarPool[index];
    }
}
