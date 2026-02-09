using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Client.State.Profiles;
using Microsoft.AspNetCore.Components;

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

    private readonly List<ProfileSummary> _profiles = [];
    private Guid? _activeProfileId;
    private bool _isLoading = true;
    private string? _errorMessage;
    private string? _selectionErrorMessage;

    private bool _isPinDrawerOpen;
    private ProfileSummary? _pinProfile;
    private string _pin = string.Empty;
    private string? _pinErrorMessage;

    private string? _pendingErrorCode;
    private Guid? _pendingErrorProfileId;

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
        ProfileService.ProfilesChanged -= HandleProfilesChanged;
    }

    private async Task LoadProfilesAsync(bool forceRefresh = false)
    {
        _isLoading = true;
        _errorMessage = null;
        _selectionErrorMessage = null;
        await InvokeAsync(StateHasChanged);

        var result = await ProfileService.GetProfilesAsync(forceRefresh);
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
            ActiveProfile.Set(active);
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
