using System;
using Kokenz.Shared.App.Profiles;

namespace Kokenz.Web.Client.State.Profiles;

/// <summary>
/// Global UX state (scoped) for the currently active profile. This is used for cross-cutting UI
/// (header/footer/layout) and must not perform any I/O. A layout-level component should hydrate it.
/// </summary>
public sealed class ActiveProfileState
{
    public event Action? Changed;

    public ProfileSummary? Profile { get; private set; }

    public void Set(ProfileSummary? profile)
    {
        if (Equals(Profile, profile))
        {
            return;
        }

        Profile = profile;
        Changed?.Invoke();
    }

    public void Clear()
        => Set(null);
}

