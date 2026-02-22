using Kokenz.Web.Modules.Wallet.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Wallet.Domain.Model;

public static class WalletRedemptionTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreatePendingShould
    {
        [Fact]
        public void InitializeState()
        {
            var householdId = Guid.CreateVersion7();
            var childProfileId = Guid.CreateVersion7();
            var requestedBy = Guid.CreateVersion7();
            var goalId = Guid.CreateVersion7();

            var redemption = WalletRedemption.CreatePending(
                householdId,
                childProfileId,
                requestedBy,
                goalId,
                "  New Bike  ",
                goalTokenCost: 100,
                redemptionRequiresApproval: true);

            redemption.Id.ShouldNotBe(Guid.Empty);
            redemption.HouseholdId.ShouldBe(householdId);
            redemption.ChildProfileId.ShouldBe(childProfileId);
            redemption.RequestedByProfileId.ShouldBe(requestedBy);
            redemption.GoalId.ShouldBe(goalId);
            redemption.GoalName.ShouldBe("New Bike");
            redemption.GoalTokenCost.ShouldBe(100);
            redemption.RedemptionRequiresApproval.ShouldBeTrue();
            redemption.Status.ShouldBe(WalletRedemptionStatus.Pending);
            redemption.TokensCharged.ShouldBeNull();
            redemption.LedgerEntryId.ShouldBeNull();
        }

        [Fact]
        public void ThrowWhenGoalTokenCostIsNegative()
        {
            Should.Throw<ArgumentOutOfRangeException>(() => WalletRedemption.CreatePending(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Goal",
                goalTokenCost: -1,
                redemptionRequiresApproval: true));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ApproveShould
    {
        [Fact]
        public void TransitionPendingToApproved()
        {
            var redemption = WalletRedemption.CreatePending(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Goal",
                goalTokenCost: 50,
                redemptionRequiresApproval: true);

            var decidedBy = Guid.CreateVersion7();
            var now = DateTimeOffset.UtcNow;
            var ledgerEntryId = Guid.CreateVersion7();

            redemption.Approve(decidedBy, now, tokensCharged: 25, ledgerEntryId, decisionReason: "Override");

            redemption.Status.ShouldBe(WalletRedemptionStatus.Approved);
            redemption.DecidedByProfileId.ShouldBe(decidedBy);
            redemption.DecidedOnUtc.ShouldBe(now);
            redemption.DecisionReason.ShouldBe("Override");
            redemption.TokensCharged.ShouldBe(25);
            redemption.LedgerEntryId.ShouldBe(ledgerEntryId);
        }

        [Fact]
        public void ThrowWhenNotPending()
        {
            var redemption = WalletRedemption.CreateApproved(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Goal",
                goalTokenCost: 10,
                redemptionRequiresApproval: false,
                decidedByProfileId: Guid.CreateVersion7(),
                decidedOnUtc: DateTimeOffset.UtcNow,
                tokensCharged: 10,
                ledgerEntryId: Guid.CreateVersion7());

            Should.Throw<InvalidOperationException>(() => redemption.Approve(Guid.CreateVersion7(), DateTimeOffset.UtcNow, 1, Guid.CreateVersion7(), null));
        }

        [Fact]
        public void ThrowWhenDiscountedWithoutReason()
        {
            var redemption = WalletRedemption.CreatePending(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Goal",
                goalTokenCost: 50,
                redemptionRequiresApproval: true);

            Should.Throw<ArgumentException>(() => redemption.Approve(
                Guid.CreateVersion7(),
                DateTimeOffset.UtcNow,
                tokensCharged: 25,
                ledgerEntryId: Guid.CreateVersion7(),
                decisionReason: null));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateApprovedShould
    {
        [Fact]
        public void ThrowWhenDiscountedWithoutReason()
        {
            Should.Throw<ArgumentException>(() => WalletRedemption.CreateApproved(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Goal",
                goalTokenCost: 50,
                redemptionRequiresApproval: true,
                decidedByProfileId: Guid.CreateVersion7(),
                decidedOnUtc: DateTimeOffset.UtcNow,
                tokensCharged: 25,
                ledgerEntryId: Guid.CreateVersion7(),
                decisionReason: null));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class RejectShould
    {
        [Fact]
        public void TransitionPendingToRejected()
        {
            var redemption = WalletRedemption.CreatePending(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Goal",
                goalTokenCost: 50,
                redemptionRequiresApproval: true);

            var decidedBy = Guid.CreateVersion7();
            var now = DateTimeOffset.UtcNow;

            redemption.Reject(decidedBy, now, decisionReason: "Not yet");

            redemption.Status.ShouldBe(WalletRedemptionStatus.Rejected);
            redemption.DecidedByProfileId.ShouldBe(decidedBy);
            redemption.DecidedOnUtc.ShouldBe(now);
            redemption.DecisionReason.ShouldBe("Not yet");
            redemption.TokensCharged.ShouldBeNull();
            redemption.LedgerEntryId.ShouldBeNull();
        }
    }
}
