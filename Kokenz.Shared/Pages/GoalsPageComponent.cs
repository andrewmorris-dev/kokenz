using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Kokenz.Shared.App.Goals;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.App.Wallet;
using Kokenz.Shared.Results;
using Kokenz.Shared.Services;
using Microsoft.AspNetCore.Components;

namespace Kokenz.Shared.Pages;

public abstract class GoalsPageComponent : ComponentBase
{
    [Inject] protected IProfileService ProfileService { get; set; } = null!;
    [Inject] protected IGoalService GoalService { get; set; } = null!;
    [Inject] protected IWalletService WalletService { get; set; } = null!;
    [Inject] protected INotificationService Notifications { get; set; } = null!;

    protected bool _isLoading = true;
    protected bool _isSubmitting;

    protected ProfileSummary? _activeProfile;
    protected readonly List<GoalSummaryModel> _goals = [];
    protected readonly HashSet<Guid> _busyGoalIds = [];

    protected string _newGoalName = string.Empty;
    protected int _newGoalTokenCost;
    protected bool _newGoalRequiresApproval = true;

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

        _goals.Clear();
        if (_activeProfile is not null)
        {
            await RefreshGoalsAsync();
        }

        _isLoading = false;
        await InvokeAsync(StateHasChanged);
    }

    protected async Task RefreshGoalsAsync()
    {
        _goals.Clear();

        var result = await GoalService.Get();
        if (result.TryGetValueOrNotify(Notifications, "Failed to load goals.", out var page, out _))
        {
            _goals.AddRange(page.Goals);
        }
    }

    protected async Task CreateGoalAsync()
    {
        if (_isSubmitting)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_newGoalName))
        {
            Notifications.ShowError("Goal name is required.");
            return;
        }

        _isSubmitting = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await GoalService.Create(
                _newGoalName,
                _newGoalTokenCost,
                _newGoalRequiresApproval,
                image: null);

            if (!result.TryGetValueOrNotify(Notifications, "Goal creation failed.", out _, out _))
            {
                return;
            }

            Notifications.ShowSuccess("Goal created.");
            _newGoalName = string.Empty;
            _newGoalTokenCost = 0;
            _newGoalRequiresApproval = true;

            await RefreshGoalsAsync();
        }
        finally
        {
            _isSubmitting = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task RedeemAsync(Guid goalId)
    {
        if (_busyGoalIds.Contains(goalId))
        {
            return;
        }

        _busyGoalIds.Add(goalId);
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await WalletService.RedeemGoal(goalId);
            if (!result.TryGetValueOrNotify(Notifications, "Redemption failed.", out var redemption, out _))
            {
                return;
            }

            var message = redemption.Status.Equals("approved", StringComparison.OrdinalIgnoreCase)
                ? $"Redeemed. Charged {redemption.TokensCharged ?? 0} tokens."
                : "Redemption requested. Waiting for parent approval.";

            Notifications.ShowSuccess(message);
        }
        finally
        {
            _busyGoalIds.Remove(goalId);
            await InvokeAsync(StateHasChanged);
        }
    }
}
