using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Billing.Domain.Model;

public static class ProviderCustomerTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void TrimInputInitializeStateAndRaiseEvent()
        {
            var userId = Guid.NewGuid();

            var customer = ProviderCustomer.Create(userId, PaymentProvider.Stripe, " cust_1 ");

            customer.UserId.ShouldBe(userId);
            customer.Provider.ShouldBe(PaymentProvider.Stripe);
            customer.ProviderCustomerId.ShouldBe("cust_1");

            var created = customer.Events.OfType<ProviderCustomerCreated>().ShouldHaveSingleItem();
            created.CustomerId.ShouldBe(customer.Id);
            created.UserId.ShouldBe(userId);
            created.Provider.ShouldBe(PaymentProvider.Stripe);
            created.ProviderCustomerId.ShouldBe("cust_1");
        }

        [Fact]
        public void ThrowWhenUserIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => ProviderCustomer.Create(Guid.Empty, PaymentProvider.Stripe, "cust"));
        }

        [Fact]
        public void ThrowWhenProviderIsMissing()
        {
            Should.Throw<ArgumentException>(() => ProviderCustomer.Create(Guid.NewGuid(), PaymentProvider.None, "cust"));
        }

        [Fact]
        public void ThrowWhenProviderCustomerIdIsMissing()
        {
            Should.Throw<ArgumentException>(() => ProviderCustomer.Create(Guid.NewGuid(), PaymentProvider.Stripe, " "));
        }

        [Fact]
        public void ThrowWhenProviderCustomerIdIsTooLong()
        {
            var longId = new string('x', ProviderCustomer.Rules.ProviderIdMaxLength + 1);

            Should.Throw<ArgumentException>(() => ProviderCustomer.Create(Guid.NewGuid(), PaymentProvider.Stripe, longId));
        }
    }
}
