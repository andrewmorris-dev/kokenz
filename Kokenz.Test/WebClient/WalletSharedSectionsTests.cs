using Bunit;
using Kokenz.Shared.App.Goals;
using Kokenz.Shared.App.Wallet;
using Kokenz.Shared.Components;
using Kokenz.Shared.Pages;

namespace Kokenz.Test.WebClient;

public sealed class WalletSharedSectionsTests : WebClientTestContext
{
    [Theory]
    [InlineData(WalletUiVariant.AppKit)]
    [InlineData(WalletUiVariant.WebClient)]
    public void PendingRedemptionsSection_EnforcesUnifiedPolicyCopy(WalletUiVariant variant)
    {
        var redemption = CreatePendingRow(goalCost: 42);
        var cut = Render<WalletPendingRedemptionsSection>(parameters => parameters
            .Add(p => p.Variant, variant)
            .Add(p => p.PendingRedemptions, new[] { redemption })
            .Add(p => p.BusyRedemptionIds, new HashSet<Guid>())
            .Add(p => p.ChildBalance, 10));

        cut.Markup.ShouldContain("Suggested: full cost (42)");
        cut.Markup.ShouldContain("Insufficient balance: enter a charge amount and an override reason.");
        cut.Markup.ShouldContain("Override reason (required if overriding suggested)");
    }

    [Theory]
    [InlineData(WalletUiVariant.AppKit)]
    [InlineData(WalletUiVariant.WebClient)]
    public void GrantRedemptionSection_UsesUnifiedOverrideLabel(WalletUiVariant variant)
    {
        var goals = new[]
        {
            new GoalSummaryModel(
                GoalId: Guid.NewGuid(),
                Name: "Test goal",
                ImageAssetId: null,
                ImageDownloadUrl: null,
                TokenCost: 20,
                RedemptionRequiresApproval: true)
        };

        var cut = Render<WalletGrantRedemptionSection>(parameters => parameters
            .Add(p => p.Variant, variant)
            .Add(p => p.Goals, goals)
            .Add(p => p.IsGranting, false));

        cut.Markup.ShouldContain("Override reason (required if overriding suggested)");
        cut.Markup.ShouldContain("Grant redemption");
    }

    private static WalletPendingRedemptionRow CreatePendingRow(int goalCost)
    {
        var redemption = new WalletRedemptionItemModel(
            RedemptionId: Guid.NewGuid(),
            ChildProfileId: Guid.NewGuid(),
            GoalId: Guid.NewGuid(),
            GoalName: "Goal",
            GoalTokenCost: goalCost,
            RedemptionRequiresApproval: true,
            Status: "Pending",
            TokensCharged: null,
            LedgerEntryId: null,
            RequestedByProfileId: Guid.NewGuid(),
            RequestedOnUtc: DateTimeOffset.UtcNow,
            DecidedByProfileId: null,
            DecidedOnUtc: null,
            DecisionReason: null);

        return new WalletPendingRedemptionRow(redemption);
    }
}
