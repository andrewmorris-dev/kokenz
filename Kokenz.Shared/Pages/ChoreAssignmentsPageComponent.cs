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

public abstract class ChoreAssignmentsPageComponent : ComponentBase
{
    protected static readonly string[] WeekdayOptions =
    [
        "monday",
        "tuesday",
        "wednesday",
        "thursday",
        "friday",
        "saturday",
        "sunday"
    ];

    [Inject] protected IProfileService ProfileService { get; set; } = null!;
    [Inject] protected IChoreService ChoreService { get; set; } = null!;
    [Inject] protected INotificationService Notifications { get; set; } = null!;

    protected bool _isLoading = true;
    protected bool _isSubmitting;

    protected ProfileSummary? _activeProfile;
    protected readonly List<ProfileSummary> _childProfiles = [];

    protected readonly List<ChoreAssignmentModel> _assignments = [];

    protected Guid? _filterChildProfileId;

    // Create form fields.
    protected Guid? _createChildProfileId;
    protected string _createName = string.Empty;
    protected int _createTokenAmount = 1;
    protected bool _createRequiresApproval = true;
    protected string _createRecurrenceUnit = "daily";
    protected int _createRecurrenceInterval = 1;
    protected readonly HashSet<string> _createWeekdays = new(StringComparer.OrdinalIgnoreCase);
    protected DateTime _createFirstDueLocal = DateTime.Now.AddHours(1);
    protected DateTime? _createEndsOnLocal;
    protected int _createOpensBeforeDueMinutes;
    protected int _createClosesAfterDueMinutes;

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

        _childProfiles.Clear();
        _childProfiles.AddRange(list.Profiles.Where(p => p.Type == ProfileType.Child && p.IsActive));

        if (_createChildProfileId is null && _childProfiles.Count == 1)
        {
            _createChildProfileId = _childProfiles[0].Id;
        }

        await RefreshAssignmentsAsync();

        _isLoading = false;
        await InvokeAsync(StateHasChanged);
    }

    protected async Task RefreshAssignmentsAsync()
    {
        _assignments.Clear();

        if (_activeProfile?.Type != ProfileType.Parent)
        {
            return;
        }

        var result = await ChoreService.GetAssignments(_filterChildProfileId);
        if (result.TryGetValueOrNotify(Notifications, "Failed to load assignments.", out var model, out _))
        {
            _assignments.AddRange(model.Assignments);
        }
    }

    protected async Task CreateAsync()
    {
        if (_isSubmitting)
        {
            return;
        }

        if (_createChildProfileId is null || _createChildProfileId == Guid.Empty)
        {
            Notifications.ShowError("Select a child profile.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_createName))
        {
            Notifications.ShowError("Chore name is required.");
            return;
        }

        _isSubmitting = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            var firstDue = ToOffset(_createFirstDueLocal);
            DateTimeOffset? endsOn = _createEndsOnLocal is null ? null : ToOffset(_createEndsOnLocal.Value);

            var request = new ChoreAssignmentCreateRequest(
                _createChildProfileId.Value,
                _createName,
                _createTokenAmount,
                _createRequiresApproval,
                _createRecurrenceUnit,
                _createRecurrenceInterval,
                _createWeekdays.Count == 0 ? null : _createWeekdays.ToArray(),
                firstDue,
                _createOpensBeforeDueMinutes,
                _createClosesAfterDueMinutes,
                endsOn);

            var result = await ChoreService.CreateAssignment(request);
            if (!result.TryGetValueOrNotify(Notifications, "Failed to create assignment.", out _, out _))
            {
                return;
            }

            Notifications.ShowSuccess("Chore assignment created.");
            _createName = string.Empty;
            _createWeekdays.Clear();
            _createFirstDueLocal = DateTime.Now.AddHours(1);
            _createEndsOnLocal = null;

            await RefreshAssignmentsAsync();
        }
        finally
        {
            _isSubmitting = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected static DateTimeOffset ToOffset(DateTime localDateTime)
    {
        var offset = TimeZoneInfo.Local.GetUtcOffset(localDateTime);
        return new DateTimeOffset(DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified), offset);
    }

    protected bool IsWeekdaySelected(string weekday)
        => _createWeekdays.Contains(weekday);

    protected void ToggleWeekday(string weekday)
    {
        if (!_createWeekdays.Add(weekday))
        {
            _createWeekdays.Remove(weekday);
        }
    }

    protected string ResolveChildName(Guid childProfileId)
        => _childProfiles.FirstOrDefault(p => p.Id == childProfileId)?.Name ?? "Child";

    protected static string DescribeRecurrence(ChoreAssignmentModel assignment)
    {
        var unit = assignment.RecurrenceUnit;
        var interval = assignment.RecurrenceInterval;

        if (string.Equals(unit, "daily", StringComparison.OrdinalIgnoreCase))
        {
            return interval == 1 ? "Daily" : $"Every {interval} days";
        }

        if (string.Equals(unit, "weekly", StringComparison.OrdinalIgnoreCase))
        {
            var days = assignment.Weekdays.Count > 0
                ? string.Join(", ", assignment.Weekdays.Select(d => d[..3].ToUpperInvariant()))
                : "Default weekday";

            return interval == 1 ? $"Weekly on {days}" : $"Every {interval} weeks on {days}";
        }

        return $"{unit} (every {interval})";
    }
}
