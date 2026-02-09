using Kokenz.Web.Modules.Auth.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Auth.Domain.Model;

public static class HouseholdTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void ThrowWhenOwnerUserIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => Household.Create(Guid.Empty));
        }

        [Fact]
        public void DefaultNameToHouseholdWhenBlank()
        {
            var ownerId = Guid.NewGuid();

            var household = Household.Create(ownerId, "   ");

            household.OwnerUserId.ShouldBe(ownerId);
            household.Name.ShouldBe("Household");
        }

        [Fact]
        public void TrimProvidedName()
        {
            var household = Household.Create(Guid.NewGuid(), "  My Home  ");

            household.Name.ShouldBe("My Home");
        }

        [Fact]
        public void ThrowWhenNameIsTooLong()
        {
            var ownerId = Guid.NewGuid();
            var longName = new string('a', Household.Rules.NameMaxLength + 1);

            Should.Throw<ArgumentException>(() => Household.Create(ownerId, longName));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class RenameShould
    {
        [Fact]
        public void TrimAndUpdateName()
        {
            var household = Household.Create(Guid.NewGuid(), "Initial");

            household.Rename("  Updated  ");

            household.Name.ShouldBe("Updated");
        }

        [Fact]
        public void DefaultNameToHouseholdWhenBlank()
        {
            var household = Household.Create(Guid.NewGuid(), "Initial");

            household.Rename("   ");

            household.Name.ShouldBe("Household");
        }
    }
}

