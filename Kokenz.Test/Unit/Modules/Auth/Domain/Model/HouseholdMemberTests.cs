using Kokenz.Web.Modules.Auth.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Auth.Domain.Model;

public static class HouseholdMemberTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void ThrowWhenHouseholdIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() =>
                HouseholdMember.Create(Guid.Empty, Guid.NewGuid(), HouseholdMemberRole.Owner));
        }

        [Fact]
        public void ThrowWhenUserIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() =>
                HouseholdMember.Create(Guid.NewGuid(), Guid.Empty, HouseholdMemberRole.Owner));
        }

        [Fact]
        public void InitializeState()
        {
            var householdId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var member = HouseholdMember.Create(householdId, userId, HouseholdMemberRole.Member);

            member.Id.ShouldNotBe(Guid.Empty);
            member.HouseholdId.ShouldBe(householdId);
            member.UserId.ShouldBe(userId);
            member.Role.ShouldBe(HouseholdMemberRole.Member);
        }
    }
}

