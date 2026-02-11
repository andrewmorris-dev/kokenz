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

public abstract class WalletPageComponent : ComponentBase
{
    [Inject] protected IProfileService ProfileService { get; set; } = null!;
    [Inject] protected IGoalService GoalService { get; set; } = null!;
    [Inject] protected IWalletService WalletService { get; set; } = null!;
    [Inject] protected INotificationService Notifications { get; set; } = null!;

    protected bool _isLoading = true;

    protected ProfileSummary? _activeProfile;
    protected readonly List<ProfileSummary> _childProfiles = [];
    protected readonly List<GoalSummaryModel> _goals = [];

    // Child view.
    protected int _myBalance;
    protected readonly List<WalletRedemptionItemModel> _myRedemptions = [];

    // Parent view.
    protected Guid? _selectedChildProfileId;
    protected int _childBalance;
    protected readonly List<WalletLedgerEntryModel> _childLedgerEntries = [];
    protected readonly List<PendingRedemptionRow> _pendingRedemptions = [];
    protected readonly HashSet<Guid> _busyRedemptionIds = [];

    protected int _adjustAmount;
    protected string _adjustReason = string.Empty;
    protected bool _isAdjusting;

    protected Guid? _grantGoalId;
    protected int? _grantTokensToCharge;
    protected string? _grantOverrideReason;
    protected bool _isGranting;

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

        await RefreshGoalsAsync();

        if (_activeProfile?.Type == ProfileType.Child)
        {
            await RefreshChildViewAsync();
        }
        else if (_activeProfile?.Type == ProfileType.Parent)
        {
            if (_selectedChildProfileId is null && _childProfiles.Count == 1)
            {
                _selectedChildProfileId = _childProfiles[0].Id;
            }

            if (_selectedChildProfileId is not null)
            {
                await RefreshParentViewAsync();
            }
        }

        _isLoading = false;
        await InvokeAsync(StateHasChanged);
    }

    protected async Task RefreshGoalsAsync()
    {
        _goals.Clear();
        var result = await GoalService.Get();
        if (result.TryGetValue(out var page))
        {
            _goals.AddRange(page.Goals);
        }
    }

    protected async Task RefreshChildViewAsync()
    {
        _myRedemptions.Clear();

        var ledgerResult = await WalletService.GetMyLedger(take: 10);
        if (ledgerResult.TryGetValueOrNotify(Notifications, "Failed to load wallet.", out var ledger, out _))
        {
            _myBalance = ledger.Balance;
        }

        var redemptionsResult = await WalletService.GetMyRedemptions(take: 50);
        if (redemptionsResult.TryGetValue(out var list))
        {
            _myRedemptions.AddRange(list.Redemptions);
        }
    }

    protected async Task RefreshParentViewAsync()
    {
        if (_selectedChildProfileId is null)
        {
            return;
        }

        _childLedgerEntries.Clear();
        _pendingRedemptions.Clear();

        var ledgerResult = await WalletService.GetChildLedger(_selectedChildProfileId.Value, take: 50);
        if (!ledgerResult.TryGetValueOrNotify(Notifications, "Failed to load child wallet.", out var ledger, out _))
        {
            return;
        }

        _childBalance = ledger.Balance;
        _childLedgerEntries.AddRange(ledger.Entries.OrderByDescending(e => e.OccurredOnUtc));

        var pendingResult = await WalletService.GetPendingRedemptions(take: 100);
        if (pendingResult.TryGetValue(out var pending))
        {
            var rows = pending.Redemptions
                .Where(r => r.ChildProfileId == _selectedChildProfileId.Value)
                .Select(r => new PendingRedemptionRow(r))
                .ToList();
            _pendingRedemptions.AddRange(rows);
        }

        await InvokeAsync(StateHasChanged);
    }

    protected async Task AdjustAsync()
    {
        if (_isAdjusting || _selectedChildProfileId is null)
        {
            return;
        }

        if (_adjustAmount == 0)
        {
            Notifications.ShowError("Amount cannot be 0.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_adjustReason))
        {
            Notifications.ShowError("Reason is required.");
            return;
        }

        _isAdjusting = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await WalletService.AdjustChildTokens(_selectedChildProfileId.Value, _adjustAmount, _adjustReason);
            if (!result.TryGetValueOrNotify(Notifications, "Adjustment failed.", out var response, out _))
            {
                return;
            }

            Notifications.ShowSuccess($"Balance is now {response.Balance}.");
            _adjustAmount = 0;
            _adjustReason = string.Empty;
            await RefreshParentViewAsync();
        }
        finally
        {
            _isAdjusting = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task ApproveAsync(PendingRedemptionRow redemption, int suggestedTokensToCharge)
    {
        if (_busyRedemptionIds.Contains(redemption.RedemptionId))
        {
            return;
        }

        var tokensToCharge = redemption.TokensToChargeDraft;
        var overrideReason = redemption.OverrideReasonDraft;

        if (tokensToCharge is not null
            && tokensToCharge.Value != suggestedTokensToCharge
            && string.IsNullOrWhiteSpace(overrideReason))
        {
            Notifications.ShowError("Override reason is required when overriding the suggested amount.");
            return;
        }

        _busyRedemptionIds.Add(redemption.RedemptionId);
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await WalletService.ApproveRedemption(redemption.RedemptionId, tokensToCharge, overrideReason);
            if (!result.TryGetValueOrNotify(Notifications, "Approve failed.", out var approved, out _))
            {
                return;
            }

            Notifications.ShowSuccess($"Approved. Charged {approved.TokensCharged ?? 0} tokens.");
            await RefreshParentViewAsync();
        }
        finally
        {
            _busyRedemptionIds.Remove(redemption.RedemptionId);
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task RejectAsync(PendingRedemptionRow redemption)
    {
        if (_busyRedemptionIds.Contains(redemption.RedemptionId))
        {
            return;
        }

        _busyRedemptionIds.Add(redemption.RedemptionId);
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await WalletService.RejectRedemption(redemption.RedemptionId, reason: redemption.OverrideReasonDraft);
            if (!result.TryGetValueOrNotify(Notifications, "Reject failed.", out _, out _))
            {
                return;
            }

            Notifications.ShowSuccess("Rejected.");
            await RefreshParentViewAsync();
        }
        finally
        {
            _busyRedemptionIds.Remove(redemption.RedemptionId);
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task GrantAsync()
    {
        if (_isGranting || _selectedChildProfileId is null)
        {
            return;
        }

        if (_grantGoalId is null || _grantGoalId == Guid.Empty)
        {
            Notifications.ShowError("Select a goal.");
            return;
        }

        var goal = _goals.FirstOrDefault(g => g.GoalId == _grantGoalId.Value);
        if (goal is null)
        {
            Notifications.ShowError("Goal not found.");
            return;
        }

        var suggested = Math.Min(goal.TokenCost, _childBalance);
        if (_grantTokensToCharge is not null
            && _grantTokensToCharge.Value != suggested
            && string.IsNullOrWhiteSpace(_grantOverrideReason))
        {
            Notifications.ShowError("Override reason is required when overriding the suggested amount.");
            return;
        }

        _isGranting = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            var result = await WalletService.GrantGoalRedemption(
                _selectedChildProfileId.Value,
                goal.GoalId,
                tokensToCharge: _grantTokensToCharge,
                overrideReason: _grantOverrideReason);

            if (!result.TryGetValueOrNotify(Notifications, "Grant failed.", out var redemption, out _))
            {
                return;
            }

            Notifications.ShowSuccess($"Granted. Charged {redemption.TokensCharged ?? 0} tokens.");
            _grantGoalId = null;
            _grantTokensToCharge = null;
            _grantOverrideReason = null;

            await RefreshParentViewAsync();
        }
        finally
        {
            _isGranting = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected sealed class PendingRedemptionRow
    {
        public PendingRedemptionRow(WalletRedemptionItemModel redemption)
        {
            RedemptionId = redemption.RedemptionId;
            ChildProfileId = redemption.ChildProfileId;
            GoalId = redemption.GoalId;
            GoalName = redemption.GoalName;
            GoalTokenCost = redemption.GoalTokenCost;
            Status = redemption.Status;
        }

        public Guid RedemptionId { get; }
        public Guid ChildProfileId { get; }
        public Guid GoalId { get; }
        public string GoalName { get; }
        public int GoalTokenCost { get; }
        public string Status { get; }

        public int? TokensToChargeDraft { get; set; }
        public string? OverrideReasonDraft { get; set; }
    }
}
