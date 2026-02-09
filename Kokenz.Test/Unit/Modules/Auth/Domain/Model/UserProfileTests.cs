using Kokenz.Web.Modules.Auth.Domain.Events;
using Kokenz.Web.Modules.Auth.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Auth.Domain.Model;

public static class ProfileTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateParentShould
    {
        [Fact]
        public void TrimInputInitializeStateAndRaiseEvent()
        {
            var householdId = Guid.NewGuid();

            var profile = Profile.CreateParent(householdId, "  Parent  ");

            profile.Id.ShouldNotBe(Guid.Empty);
            profile.HouseholdId.ShouldBe(householdId);
            profile.DisplayName.ShouldBe("Parent");
            profile.Type.ShouldBe(ProfileType.Parent);

            profile.Events.OfType<ParentProfileCreated>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.ProfileId.ShouldBe(profile.Id);
                    evt.HouseholdId.ShouldBe(householdId);
                    evt.DisplayName.ShouldBe("Parent");
                });
        }

        [Fact]
        public void ThrowWhenHouseholdIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => Profile.CreateParent(Guid.Empty, "Parent"));
        }

        [Fact]
        public void ThrowWhenNameIsWhitespace()
        {
            Should.Throw<ArgumentException>(() => Profile.CreateParent(Guid.NewGuid(), "   "));
        }

        [Fact]
        public void ThrowWhenNameIsTooLong()
        {
            var longName = new string('a', Profile.Rules.NameMaxLength + 1);

            Should.Throw<ArgumentException>(() => Profile.CreateParent(Guid.NewGuid(), longName));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateChildShould
    {
        [Fact]
        public void RaiseChildCreatedEvent()
        {
            var householdId = Guid.NewGuid();

            var profile = Profile.CreateChild(householdId, "Kid");

            profile.Type.ShouldBe(ProfileType.Child);
            profile.Events.OfType<ChildProfileCreated>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.ProfileId.ShouldBe(profile.Id);
                    evt.HouseholdId.ShouldBe(householdId);
                    evt.DisplayName.ShouldBe("Kid");
                });
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ActivationShould
    {
        [Fact]
        public void RaiseEventsWhenChildIsDisabledAndEnabled()
        {
            var householdId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var profile = Profile.CreateChild(householdId, "Kid");
            profile.ClearEvents();

            profile.Deactivate(userId);

            profile.InactivatedOn.ShouldNotBeNull();
            profile.Events.OfType<ChildProfileDisabled>().ShouldHaveSingleItem()
                .ProfileId.ShouldBe(profile.Id);

            profile.ClearEvents();
            profile.Activate(userId);

            profile.InactivatedOn.ShouldBeNull();
            profile.Events.OfType<ChildProfileEnabled>().ShouldHaveSingleItem()
                .ProfileId.ShouldBe(profile.Id);
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class PinShould
    {
        [Fact]
        public void RaiseSetAndChangeEvents()
        {
            var profile = Profile.CreateParent(Guid.NewGuid(), "Parent");
            profile.ClearEvents();

            profile.SetPinHash("hash-one", DateTimeOffset.UtcNow);

            profile.PinHash.ShouldBe("hash-one");
            profile.Events.OfType<ParentPinSet>().ShouldHaveSingleItem()
                .ProfileId.ShouldBe(profile.Id);

            profile.ClearEvents();
            profile.SetPinHash("hash-two", DateTimeOffset.UtcNow);

            profile.PinHash.ShouldBe("hash-two");
            profile.Events.OfType<ParentPinChanged>().ShouldHaveSingleItem()
                .ProfileId.ShouldBe(profile.Id);
        }

        [Fact]
        public void ThrowWhenHashIsTooLong()
        {
            var profile = Profile.CreateParent(Guid.NewGuid(), "Parent");
            var longHash = new string('x', Profile.Rules.PinHashMaxLength + 1);

            Should.Throw<ArgumentException>(() => profile.SetPinHash(longHash, DateTimeOffset.UtcNow));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ParentPinResetRequestShould
    {
        [Fact]
        public void RaiseRequestedEventForParentProfile()
        {
            var profile = Profile.CreateParent(Guid.NewGuid(), "Parent");
            profile.ClearEvents();
            var requestId = Guid.NewGuid();

            profile.RequestParentPinReset("  parent@kokenz.local ", "token-123", requestId);

            profile.Events.OfType<ParentPinResetRequested>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.Email.ShouldBe("parent@kokenz.local");
                    evt.ResetToken.ShouldBe("token-123");
                    evt.RequestId.ShouldBe(requestId);
                });
        }

        [Fact]
        public void ThrowWhenProfileIsNotParent()
        {
            var profile = Profile.CreateChild(Guid.NewGuid(), "Kid");

            Should.Throw<InvalidOperationException>(() =>
                profile.RequestParentPinReset("parent@kokenz.local", "token", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenEmailIsBlank()
        {
            var profile = Profile.CreateParent(Guid.NewGuid(), "Parent");

            Should.Throw<ArgumentException>(() =>
                profile.RequestParentPinReset("  ", "token", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenTokenIsBlank()
        {
            var profile = Profile.CreateParent(Guid.NewGuid(), "Parent");

            Should.Throw<ArgumentException>(() =>
                profile.RequestParentPinReset("parent@kokenz.local", " ", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenRequestIdIsEmpty()
        {
            var profile = Profile.CreateParent(Guid.NewGuid(), "Parent");

            Should.Throw<ArgumentException>(() =>
                profile.RequestParentPinReset("parent@kokenz.local", "token", Guid.Empty));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ParentPinResetCompletionShould
    {
        [Fact]
        public void RaiseCompletedEventForParentProfile()
        {
            var profile = Profile.CreateParent(Guid.NewGuid(), "Parent");
            profile.ClearEvents();
            var requestId = Guid.NewGuid();

            profile.CompleteParentPinReset("  parent@kokenz.local ", requestId);

            profile.Events.OfType<ParentPinResetCompleted>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.ProfileId.ShouldBe(profile.Id);
                    evt.HouseholdId.ShouldBe(profile.HouseholdId);
                    evt.Email.ShouldBe("parent@kokenz.local");
                    evt.RequestId.ShouldBe(requestId);
                });
        }

        [Fact]
        public void ThrowWhenProfileIsNotParent()
        {
            var profile = Profile.CreateChild(Guid.NewGuid(), "Kid");

            Should.Throw<InvalidOperationException>(() =>
                profile.CompleteParentPinReset("parent@kokenz.local", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenEmailIsBlank()
        {
            var profile = Profile.CreateParent(Guid.NewGuid(), "Parent");

            Should.Throw<ArgumentException>(() =>
                profile.CompleteParentPinReset("  ", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenRequestIdIsEmpty()
        {
            var profile = Profile.CreateParent(Guid.NewGuid(), "Parent");

            Should.Throw<ArgumentException>(() =>
                profile.CompleteParentPinReset("parent@kokenz.local", Guid.Empty));
        }
    }
}
