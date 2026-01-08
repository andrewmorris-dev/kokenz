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
            var goal = Goal.Create("  Read  ");

            goal.Id.ShouldNotBe(Guid.Empty);
            goal.Name.ShouldBe("Read");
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
            Should.Throw<ArgumentException>(() => Goal.Create("   "));
        }

        [Fact]
        public void ThrowWhenNameIsTooLong()
        {
            var longName = new string('a', Goal.Rules.NameMaxLength + 1);

            Should.Throw<ArgumentException>(() => Goal.Create(longName));
        }
    }
}
