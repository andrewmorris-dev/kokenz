using Kokenz.Web.Modules.Wallet.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Wallet.Domain.Model;

public static class WalletLedgerEntryTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void TrimFieldsAndInitializeState()
        {
            var householdId = Guid.CreateVersion7();
            var childProfileId = Guid.CreateVersion7();
            var actorProfileId = Guid.CreateVersion7();
            var occurredOn = DateTimeOffset.UtcNow;

            var entry = WalletLedgerEntry.Create(
                householdId,
                childProfileId,
                actorProfileId,
                "  adjustment  ",
                amount: 5,
                reason: "  bonus  ",
                occurredOnUtc: occurredOn,
                balanceAfter: 5,
                referenceType: "  manual  ",
                referenceId: Guid.CreateVersion7());

            entry.Id.ShouldNotBe(Guid.Empty);
            entry.HouseholdId.ShouldBe(householdId);
            entry.ChildProfileId.ShouldBe(childProfileId);
            entry.ActorProfileId.ShouldBe(actorProfileId);
            entry.EntryType.ShouldBe("adjustment");
            entry.Amount.ShouldBe(5);
            entry.Reason.ShouldBe("bonus");
            entry.OccurredOnUtc.ShouldBe(occurredOn);
            entry.BalanceAfter.ShouldBe(5);
            entry.ReferenceType.ShouldBe("manual");
            entry.ReferenceId.ShouldNotBeNull();
        }

        [Fact]
        public void ThrowWhenRequiredIdsAreEmpty()
        {
            var occurredOn = DateTimeOffset.UtcNow;

            Should.Throw<ArgumentException>(() =>
                WalletLedgerEntry.Create(
                    Guid.Empty,
                    Guid.CreateVersion7(),
                    Guid.CreateVersion7(),
                    "adjustment",
                    1,
                    "reason",
                    occurredOn,
                    1));

            Should.Throw<ArgumentException>(() =>
                WalletLedgerEntry.Create(
                    Guid.CreateVersion7(),
                    Guid.Empty,
                    Guid.CreateVersion7(),
                    "adjustment",
                    1,
                    "reason",
                    occurredOn,
                    1));

            Should.Throw<ArgumentException>(() =>
                WalletLedgerEntry.Create(
                    Guid.CreateVersion7(),
                    Guid.CreateVersion7(),
                    Guid.Empty,
                    "adjustment",
                    1,
                    "reason",
                    occurredOn,
                    1));
        }

        [Fact]
        public void ThrowWhenEntryTypeIsWhitespace()
        {
            Should.Throw<ArgumentException>(() =>
                WalletLedgerEntry.Create(
                    Guid.CreateVersion7(),
                    Guid.CreateVersion7(),
                    Guid.CreateVersion7(),
                    "   ",
                    1,
                    "reason",
                    DateTimeOffset.UtcNow,
                    1));
        }

        [Fact]
        public void ThrowWhenReasonIsWhitespace()
        {
            Should.Throw<ArgumentException>(() =>
                WalletLedgerEntry.Create(
                    Guid.CreateVersion7(),
                    Guid.CreateVersion7(),
                    Guid.CreateVersion7(),
                    "adjustment",
                    1,
                    "   ",
                    DateTimeOffset.UtcNow,
                    1));
        }
    }
}

