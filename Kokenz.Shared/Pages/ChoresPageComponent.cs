using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Kokenz.Shared.App.Chores;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Shared.Services;
using Microsoft.AspNetCore.Components;

namespace Kokenz.Shared.Pages;

public abstract class ChoresPageComponent : ComponentBase
{
    [Inject] protected IProfileService ProfileService { get; set; } = null!;
    [Inject] protected IChoreService ChoreService { get; set; } = null!;
    [Inject] protected INotificationService Notifications { get; set; } = null!;

    protected bool _isLoading = true;
    protected ProfileSummary? _activeProfile;
    protected int _pendingCount;

    protected readonly List<ChoreOccurrenceModel> _occurrences = [];
    protected readonly HashSet<Guid> _busyOccurrenceIds = [];

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        // Avoid JS/local storage during prerender.
        if (RendererInfo?.IsInteractive != true)
        {
            return;
        }

        await LoadAsync();
    }

    protected async Task LoadAsync()
    {
        _isLoading = true;
        await InvokeAsync(StateHasChanged);

        var profilesResult = await ProfileService.GetProfilesAsync();
        if (!profilesResult.TryGetValueOrNotify(Notifications, "Failed to load profiles.", out var list, out _))
        {
            _isLoading = false;
            return;
        }

        _activeProfile = list.ActiveProfileId is { } id
            ? list.Profiles.FirstOrDefault(profile => profile.Id == id)
            : null;

        _occurrences.Clear();
        _pendingCount = 0;

        if (_activeProfile?.Type == ProfileType.Parent)
        {
            var pendingResult = await ChoreService.GetPendingOccurrences(take: 50);
            if (pendingResult.TryGetValue(out var pending))
            {
                _pendingCount = pending.Occurrences.Count;
            }
        }
        else if (_activeProfile?.Type == ProfileType.Child)
        {
            var result = await ChoreService.GetMyOccurrences(take: 100);
            if (result.TryGetValueOrNotify(Notifications, "Failed to load chores.", out var model, out _))
            {
                _occurrences.AddRange(model.Occurrences.OrderBy(x => x.DueAtUtc));
            }
        }

        _isLoading = false;
        await InvokeAsync(StateHasChanged);
    }

    protected bool CanComplete(ChoreOccurrenceModel occurrence)
    {
        if (!string.Equals(occurrence.Status, "pending", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        return now >= occurrence.OpensAtUtc && now <= occurrence.ClosesAtUtc;
    }

    protected async Task CompleteAsync(ChoreOccurrenceModel occurrence)
    {
        if (_busyOccurrenceIds.Contains(occurrence.OccurrenceId))
        {
            return;
        }

        _busyOccurrenceIds.Add(occurrence.OccurrenceId);
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await ChoreService.CompleteOccurrence(occurrence.OccurrenceId);
            if (!result.TryGetValueOrNotify(Notifications, "Failed to complete chore.", out var updated, out _))
            {
                return;
            }

            var index = _occurrences.FindIndex(candidate => candidate.OccurrenceId == updated.OccurrenceId);
            if (index >= 0)
            {
                _occurrences[index] = updated;
            }

            var message = updated.Status.Equals("pending_approval", StringComparison.OrdinalIgnoreCase)
                ? "Completed. Waiting for parent approval."
                : "Completed.";

            Notifications.ShowSuccess(message);
        }
        finally
        {
            _busyOccurrenceIds.Remove(occurrence.OccurrenceId);
            await InvokeAsync(StateHasChanged);
        }
    }

    protected static string FormatLocal(DateTimeOffset utc)
        => utc.ToLocalTime().ToString("ddd MMM d, h:mm tt");

    protected static string StatusBadgeClass(string status)
        => status.ToLowerInvariant() switch
        {
            "pending" => "bg-primary text-white",
            "pending_approval" => "bg-warning text-dark",
            "approved" => "bg-success text-white",
            "rejected" => "bg-danger text-white",
            "missed" => "bg-secondary text-white",
            _ => "bg-secondary text-white"
        };
}
