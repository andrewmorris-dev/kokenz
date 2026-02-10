using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Client.State.Profiles;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Threading;

namespace Kokenz.Web.Client.Pages;

public partial class Profiles : IDisposable
{
    private static readonly string[] DefaultAvatarPool =
    [
        "_content/Kokenz.Shared/img/assets/avatars/avatar-purple-mask.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-blue-laugh.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-green-love.png"
    ];

    private static readonly string[] WebAvatarPool =
    [
        "_content/Kokenz.Shared/img/assets/avatars/avatar-blue-cheer.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-purple-idea.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-green-bubbles.png",
        "_content/Kokenz.Shared/img/assets/avatars/avatar-blue-jump.png"
    ];

    [Inject] private IProfileService ProfileService { get; set; } = null!;
    [Inject] private ActiveProfileState ActiveProfile { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    private readonly List<ProfileSummary> _profiles = [];
    private Guid? _activeProfileId;
    private bool _isLoading = true;
    private string? _errorMessage;
    private string? _selectionErrorMessage;

    private Guid? _autoSelectProfileId;
    private bool _autoSelectSubmitted;
    private IJSObjectReference? _formsModule;
    private int _loadVersion;

    private bool _isPinDrawerOpen;
    private ProfileSummary? _pinProfile;
    private string _pin = string.Empty;
    private string? _pinErrorMessage;

    private string? _pendingErrorCode;
    private Guid? _pendingErrorProfileId;
    private bool _disposed;

    private bool HasProfiles => _profiles.Count > 0;

    [SupplyParameterFromQuery(Name = "returnUrl")]
    public string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery(Name = "error")]
    public string? ErrorCode { get; set; }

    [SupplyParameterFromQuery(Name = "profileId")]
    public Guid? ErrorProfileId { get; set; }

    protected override async Task OnInitializedAsync()
    {
        ProfileService.ProfilesChanged += HandleProfilesChanged;
        await LoadProfilesAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (RendererInfo?.IsInteractive != true)
        {
            return;
        }

        if (_activeProfileId.HasValue)
        {
            return;
        }

        if (_autoSelectProfileId is null || _autoSelectSubmitted)
        {
            return;
        }

        _autoSelectSubmitted = true;

        try
        {
            // This uses a tiny JS helper to submit a hidden HTML form (POST) to the gateway so the server can set the
            // HttpOnly device-session cookie. Blazor cannot do a POST navigation via NavigationManager.
            _formsModule ??= await JS.InvokeAsync<IJSObjectReference>("import", "/js/forms.js");
            await _formsModule.InvokeVoidAsync("submitFormById", "auto-profile-select-form");
        }
        catch
        {
            // If JS interop fails, fall back to the manual selection UI.
            _autoSelectProfileId = null;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected override void OnParametersSet()
    {
        _pendingErrorCode = string.IsNullOrWhiteSpace(ErrorCode) ? null : ErrorCode;
        _pendingErrorProfileId = ErrorProfileId;

        // If we already have profiles loaded, apply selection errors immediately.
        if (!_isLoading)
        {
            ApplySelectionErrorIfAny();
        }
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
            _ = _formsModule?.DisposeAsync();
        }

        _disposed = true;
    }

    private async Task LoadProfilesAsync(bool forceRefresh = false)
    {
        var loadVersion = Interlocked.Increment(ref _loadVersion);

        _isLoading = true;
        _errorMessage = null;
        _selectionErrorMessage = null;
        _autoSelectProfileId = null;
        _autoSelectSubmitted = false;
        await InvokeAsync(StateHasChanged);

        var result = await ProfileService.GetProfilesAsync(forceRefresh);

        // Ignore stale results when overlapping refreshes complete out of order (e.g., ProfilesChanged fired while
        // another load is still in-flight).
        if (loadVersion != _loadVersion)
        {
            return;
        }

        if (!result.TryGetValueOrError("Failed to load profiles.", out var list, out var error))
        {
            _errorMessage = error;
            ActiveProfile.Clear();
        }
        else
        {
            _profiles.Clear();
            _profiles.AddRange(list.Profiles);
            _activeProfileId = list.ActiveProfileId;

            var active = _activeProfileId.HasValue
                ? _profiles.FirstOrDefault(profile => profile.Id == _activeProfileId.Value)
                : null;

            // Be defensive: the cached active profile id can be stale (e.g., after logout/sign-in) and not match
            // any profile in the current list. Treat that as "no selection" so the auto-select path can run.
            if (active is null)
            {
                _activeProfileId = null;
            }

            ActiveProfile.Set(active);

            // If there is exactly one profile and none is selected yet, auto-select it (no PIN) and
            // redirect through the cookie-based POST endpoint.
            // Only do this when we are acting as a "gate" page (i.e., a returnUrl was supplied). If the user
            // navigates to /profiles intentionally (no returnUrl) we should not auto-redirect them away.
            if (!_activeProfileId.HasValue
                && _profiles.Count == 1
                && !string.IsNullOrWhiteSpace(ReturnUrl))
            {
                var only = _profiles[0];
                var canSelect = only.IsActive
                                && only.SyncStatus == SyncStatus.Synced
                                && !only.RequiresPin
                                && !only.IsPinLocked;

                if (canSelect)
                {
                    _autoSelectProfileId = only.Id;
                }
            }
        }

        _isLoading = false;
        ApplySelectionErrorIfAny();
        await InvokeAsync(StateHasChanged);
    }

    private void HandleProfilesChanged()
    {
        _ = InvokeAsync(() => LoadProfilesAsync());
    }

    private void OpenPinDrawer(ProfileSummary profile)
    {
        _selectionErrorMessage = null;
        _pinProfile = profile;
        _pin = string.Empty;
        _pinErrorMessage = null;
        _isPinDrawerOpen = true;
    }

    private void ClosePinDrawer()
    {
        _isPinDrawerOpen = false;
        _pinErrorMessage = null;
        _pin = string.Empty;
        _pinProfile = null;
    }

    private void HandlePinChanged(string value)
    {
        _pin = value ?? string.Empty;
    }

    private void ApplySelectionErrorIfAny()
    {
        if (string.IsNullOrWhiteSpace(_pendingErrorCode))
        {
            return;
        }

        var code = _pendingErrorCode!;
        var message = ProfileSelectionErrors.ToUserMessage(code);

        var pinRelated = ProfileSelectionErrors.IsPinRelated(code);
        if (pinRelated && _pendingErrorProfileId is { } profileId)
        {
            var profile = _profiles.FirstOrDefault(candidate => candidate.Id == profileId);
            if (profile is not null)
            {
                _pinProfile = profile;
                _pin = string.Empty;
                _pinErrorMessage = message;
                _isPinDrawerOpen = true;
            }
            else
            {
                _selectionErrorMessage = message;
            }
        }
        else
        {
            _selectionErrorMessage = message;
        }

        // Only apply once per navigation.
        _pendingErrorCode = null;
        _pendingErrorProfileId = null;
    }

    private static string ResolveAvatar(ProfileSummary profile)
    {
        var pool = WebAvatarPool.Length == 0 ? DefaultAvatarPool : WebAvatarPool;

        var hash = profile.Id.GetHashCode();
        if (hash == int.MinValue)
        {
            hash = 0;
        }

        var index = Math.Abs(hash) % pool.Length;
        return pool[index];
    }
}
