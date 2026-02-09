using System;
using Kokenz.Shared.App.Profiles;

namespace Kokenz.Web.Client.State.Profiles;

/// <summary>
/// Global UX state (scoped) for creating a profile. This is intentionally not page-scoped so it can
/// be triggered from layout surfaces (header/footer) and from multiple pages.
/// </summary>
public sealed class CreateProfileDialogState
{
    public event Action? Changed;

    public bool IsOpen { get; private set; }
    public bool IsSubmitting { get; private set; }
    public string DraftName { get; private set; } = string.Empty;
    public ProfileType DraftType { get; private set; } = ProfileType.Child;
    public string? ErrorMessage { get; private set; }

    public void Open(ProfileType? defaultType = null)
    {
        // Only reset draft on the transition from closed -> open. If already open, preserve user input.
        if (!IsOpen)
        {
            DraftName = string.Empty;
            DraftType = defaultType ?? ProfileType.Child;
        }

        IsOpen = true;
        IsSubmitting = false;
        ErrorMessage = null;
        Changed?.Invoke();
    }

    public void Close()
    {
        if (IsSubmitting)
        {
            return;
        }

        IsOpen = false;
        ErrorMessage = null;
        Changed?.Invoke();
    }

    public void SetDraftName(string? name)
    {
        name ??= string.Empty;
        if (string.Equals(DraftName, name, StringComparison.Ordinal))
        {
            return;
        }

        DraftName = name;
        Changed?.Invoke();
    }

    public void SetDraftType(ProfileType type)
    {
        if (DraftType == type)
        {
            return;
        }

        DraftType = type;
        Changed?.Invoke();
    }

    public void BeginSubmit()
    {
        if (IsSubmitting)
        {
            return;
        }

        IsSubmitting = true;
        ErrorMessage = null;
        Changed?.Invoke();
    }

    public void EndSubmit()
    {
        if (!IsSubmitting)
        {
            return;
        }

        IsSubmitting = false;
        Changed?.Invoke();
    }

    public void SetError(string? message)
    {
        if (string.Equals(ErrorMessage, message, StringComparison.Ordinal))
        {
            return;
        }

        ErrorMessage = message;
        Changed?.Invoke();
    }
}
