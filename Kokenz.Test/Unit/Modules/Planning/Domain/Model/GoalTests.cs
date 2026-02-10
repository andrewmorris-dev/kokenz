using Kokenz.Web.Modules.Planning.Domain.Events;
using Kokenz.Web.Modules.Planning.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Planning.Domain.Model;

public static class GoalTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void TrimInputInitializeStateAndRaiseEvent()
        {
            var householdId = Guid.CreateVersion7();
            var profileId = Guid.CreateVersion7();

            var goal = Goal.Create(
                "  Read  ",
                tokenCost: 25,
                redemptionRequiresApproval: true,
                householdId,
                profileId);

            goal.Id.ShouldNotBe(Guid.Empty);
            goal.HouseholdId.ShouldBe(householdId);
            goal.CreatedByProfileId.ShouldBe(profileId);
            goal.Name.ShouldBe("Read");
            goal.TokenCost.ShouldBe(25);
            goal.RedemptionRequiresApproval.ShouldBeTrue();
            goal.Events.OfType<GoalCreated>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.GoalId.ShouldBe(goal.Id);
                    evt.Name.ShouldBe("Read");
                });
        }

        [Fact]
        public void ThrowWhenNameIsWhitespace()
        {
            Should.Throw<ArgumentException>(() => Goal.Create(
                "   ",
                tokenCost: 0,
                redemptionRequiresApproval: true,
                householdId: Guid.CreateVersion7(),
                createdByProfileId: Guid.CreateVersion7()));
        }

        [Fact]
        public void ThrowWhenNameIsTooLong()
        {
            var longName = new string('a', Goal.Rules.NameMaxLength + 1);

            Should.Throw<ArgumentException>(() => Goal.Create(
                longName,
                tokenCost: 0,
                redemptionRequiresApproval: true,
                householdId: Guid.CreateVersion7(),
                createdByProfileId: Guid.CreateVersion7()));
        }

        [Fact]
        public void ThrowWhenTokenCostIsNegative()
        {
            Should.Throw<ArgumentOutOfRangeException>(() => Goal.Create(
                "Read",
                tokenCost: -1,
                redemptionRequiresApproval: true,
                householdId: Guid.CreateVersion7(),
                createdByProfileId: Guid.CreateVersion7()));
        }
    }
}
