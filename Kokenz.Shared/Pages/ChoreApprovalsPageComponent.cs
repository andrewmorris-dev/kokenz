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

public abstract class ChoreApprovalsPageComponent : ComponentBase
{
    [Inject] protected IProfileService ProfileService { get; set; } = null!;
    [Inject] protected IChoreService ChoreService { get; set; } = null!;
    [Inject] protected INotificationService Notifications { get; set; } = null!;

    protected bool _isLoading = true;
    protected ProfileSummary? _activeProfile;
    protected readonly Dictionary<Guid, string> _profileNames = new();

    protected readonly List<OccurrenceRow> _occurrences = [];
    protected readonly HashSet<Guid> _busyOccurrenceIds = [];

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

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

        _profileNames.Clear();
        foreach (var profile in list.Profiles)
        {
            _profileNames[profile.Id] = profile.Name;
        }

        await RefreshAsync();

        _isLoading = false;
        await InvokeAsync(StateHasChanged);
    }

    protected async Task RefreshAsync()
    {
        _occurrences.Clear();

        if (_activeProfile?.Type != ProfileType.Parent)
        {
            return;
        }

        var result = await ChoreService.GetPendingOccurrences(take: 100);
        if (!result.TryGetValueOrNotify(Notifications, "Failed to load approvals.", out var model, out _))
        {
            return;
        }

        _occurrences.AddRange(model.Occurrences
            .Select(o => new OccurrenceRow(o))
            .OrderBy(o => o.CompletedOnUtc ?? o.DueAtUtc));
    }

    protected async Task ApproveAsync(OccurrenceRow occurrence)
    {
        if (_busyOccurrenceIds.Contains(occurrence.OccurrenceId))
        {
            return;
        }

        _busyOccurrenceIds.Add(occurrence.OccurrenceId);
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await ChoreService.ApproveOccurrence(occurrence.OccurrenceId, occurrence.DecisionReasonDraft);
            if (!result.TryGetValueOrNotify(Notifications, "Failed to approve chore.", out _, out _))
            {
                return;
            }

            Notifications.ShowSuccess("Approved. Tokens will be credited shortly.");
            await RefreshAsync();
        }
        finally
        {
            _busyOccurrenceIds.Remove(occurrence.OccurrenceId);
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task RejectAsync(OccurrenceRow occurrence)
    {
        if (_busyOccurrenceIds.Contains(occurrence.OccurrenceId))
        {
            return;
        }

        _busyOccurrenceIds.Add(occurrence.OccurrenceId);
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await ChoreService.RejectOccurrence(occurrence.OccurrenceId, occurrence.DecisionReasonDraft);
            if (!result.TryGetValueOrNotify(Notifications, "Failed to reject chore.", out _, out _))
            {
                return;
            }

            Notifications.ShowSuccess("Rejected.");
            await RefreshAsync();
        }
        finally
        {
            _busyOccurrenceIds.Remove(occurrence.OccurrenceId);
            await InvokeAsync(StateHasChanged);
        }
    }

    protected string ResolveProfileName(Guid profileId)
        => _profileNames.TryGetValue(profileId, out var name) ? name : "Child";

    protected sealed class OccurrenceRow
    {
        public OccurrenceRow(ChoreOccurrenceModel occurrence)
        {
            OccurrenceId = occurrence.OccurrenceId;
            AssignmentId = occurrence.AssignmentId;
            ChildProfileId = occurrence.ChildProfileId;
            ChoreName = occurrence.ChoreName;
            TokenAmount = occurrence.TokenAmount;
            RequiresApproval = occurrence.RequiresApproval;
            DueAtUtc = occurrence.DueAtUtc;
            OpensAtUtc = occurrence.OpensAtUtc;
            ClosesAtUtc = occurrence.ClosesAtUtc;
            Status = occurrence.Status;
            CompletedByProfileId = occurrence.CompletedByProfileId;
            CompletedOnUtc = occurrence.CompletedOnUtc;
            DecidedByProfileId = occurrence.DecidedByProfileId;
            DecidedOnUtc = occurrence.DecidedOnUtc;
            DecisionReason = occurrence.DecisionReason;
            DecisionReasonDraft = occurrence.DecisionReason;
        }

        public Guid OccurrenceId { get; }
        public Guid AssignmentId { get; }
        public Guid ChildProfileId { get; }
        public string ChoreName { get; }
        public int TokenAmount { get; }
        public bool RequiresApproval { get; }

        public DateTimeOffset DueAtUtc { get; }
        public DateTimeOffset OpensAtUtc { get; }
        public DateTimeOffset ClosesAtUtc { get; }
        public string Status { get; }

        public Guid? CompletedByProfileId { get; }
        public DateTimeOffset? CompletedOnUtc { get; }
        public Guid? DecidedByProfileId { get; }
        public DateTimeOffset? DecidedOnUtc { get; }
        public string? DecisionReason { get; }

        public string? DecisionReasonDraft { get; set; }
    }
}
