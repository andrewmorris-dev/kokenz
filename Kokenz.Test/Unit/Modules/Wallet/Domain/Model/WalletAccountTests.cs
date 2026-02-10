using Kokenz.Web.Modules.Wallet.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Wallet.Domain.Model;

public static class WalletAccountTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void InitializeState()
        {
            var householdId = Guid.CreateVersion7();
            var childProfileId = Guid.CreateVersion7();

            var account = WalletAccount.Create(householdId, childProfileId);

            account.Id.ShouldNotBe(Guid.Empty);
            account.HouseholdId.ShouldBe(householdId);
            account.ChildProfileId.ShouldBe(childProfileId);
            account.Balance.ShouldBe(0);
        }

        [Fact]
        public void ThrowWhenHouseholdIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => WalletAccount.Create(Guid.Empty, Guid.CreateVersion7()));
        }

        [Fact]
        public void ThrowWhenChildProfileIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => WalletAccount.Create(Guid.CreateVersion7(), Guid.Empty));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ApplyDeltaShould
    {
        [Fact]
        public void IncreaseBalance()
        {
            var account = WalletAccount.Create(Guid.CreateVersion7(), Guid.CreateVersion7());

            account.ApplyDelta(10).ShouldBe(10);
            account.Balance.ShouldBe(10);
        }

        [Fact]
        public void DecreaseBalanceWhenSufficient()
        {
            var account = WalletAccount.Create(Guid.CreateVersion7(), Guid.CreateVersion7());
            account.ApplyDelta(10);

            account.ApplyDelta(-3).ShouldBe(7);
            account.Balance.ShouldBe(7);
        }

        [Fact]
        public void ThrowWhenInsufficientAndNegativeBalancesNotAllowed()
        {
            var account = WalletAccount.Create(Guid.CreateVersion7(), Guid.CreateVersion7());

            Should.Throw<InvalidOperationException>(() => account.ApplyDelta(-1));
        }

        [Fact]
        public void AllowNegativeWhenConfigured()
        {
            var account = WalletAccount.Create(Guid.CreateVersion7(), Guid.CreateVersion7());

            account.ApplyDelta(-5, allowNegativeBalance: true).ShouldBe(-5);
            account.Balance.ShouldBe(-5);
        }
    }
}

