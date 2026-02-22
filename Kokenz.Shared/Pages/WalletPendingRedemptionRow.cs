using System;
using Kokenz.Shared.App.Wallet;

namespace Kokenz.Shared.Pages;

public sealed class WalletPendingRedemptionRow
{
    public WalletPendingRedemptionRow(WalletRedemptionItemModel redemption)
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
