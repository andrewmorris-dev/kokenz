using Kokenz.Web.Modules.Auth.Domain.Events;
using Kokenz.Web.Modules.Auth.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Auth.Domain.Model;

public static class UserProfileTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateParentShould
    {
        [Fact]
        public void TrimInputInitializeStateAndRaiseEvent()
        {
            var userId = Guid.NewGuid();

            var profile = UserProfile.CreateParent(userId, "  Parent  ");

            profile.Id.ShouldNotBe(Guid.Empty);
            profile.UserId.ShouldBe(userId);
            profile.DisplayName.ShouldBe("Parent");
            profile.Type.ShouldBe(ProfileType.Parent);

            profile.Events.OfType<ParentProfileCreated>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.ProfileId.ShouldBe(profile.Id);
                    evt.UserId.ShouldBe(userId);
                    evt.DisplayName.ShouldBe("Parent");
                });
        }

        [Fact]
        public void ThrowWhenUserIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => UserProfile.CreateParent(Guid.Empty, "Parent"));
        }

        [Fact]
        public void ThrowWhenNameIsWhitespace()
        {
            Should.Throw<ArgumentException>(() => UserProfile.CreateParent(Guid.NewGuid(), "   "));
        }

        [Fact]
        public void ThrowWhenNameIsTooLong()
        {
            var longName = new string('a', UserProfile.Rules.NameMaxLength + 1);

            Should.Throw<ArgumentException>(() => UserProfile.CreateParent(Guid.NewGuid(), longName));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateChildShould
    {
        [Fact]
        public void RaiseChildCreatedEvent()
        {
            var userId = Guid.NewGuid();

            var profile = UserProfile.CreateChild(userId, "Kid");

            profile.Type.ShouldBe(ProfileType.Child);
            profile.Events.OfType<ChildProfileCreated>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.ProfileId.ShouldBe(profile.Id);
                    evt.UserId.ShouldBe(userId);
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
            var userId = Guid.NewGuid();
            var profile = UserProfile.CreateChild(userId, "Kid");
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
            var profile = UserProfile.CreateParent(Guid.NewGuid(), "Parent");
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
            var profile = UserProfile.CreateParent(Guid.NewGuid(), "Parent");
            var longHash = new string('x', UserProfile.Rules.PinHashMaxLength + 1);

            Should.Throw<ArgumentException>(() => profile.SetPinHash(longHash, DateTimeOffset.UtcNow));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ParentPinResetRequestShould
    {
        [Fact]
        public void RaiseRequestedEventForParentProfile()
        {
            var profile = UserProfile.CreateParent(Guid.NewGuid(), "Parent");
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
            var profile = UserProfile.CreateChild(Guid.NewGuid(), "Kid");

            Should.Throw<InvalidOperationException>(() =>
                profile.RequestParentPinReset("parent@kokenz.local", "token", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenEmailIsBlank()
        {
            var profile = UserProfile.CreateParent(Guid.NewGuid(), "Parent");

            Should.Throw<ArgumentException>(() =>
                profile.RequestParentPinReset("  ", "token", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenTokenIsBlank()
        {
            var profile = UserProfile.CreateParent(Guid.NewGuid(), "Parent");

            Should.Throw<ArgumentException>(() =>
                profile.RequestParentPinReset("parent@kokenz.local", " ", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenRequestIdIsEmpty()
        {
            var profile = UserProfile.CreateParent(Guid.NewGuid(), "Parent");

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
            var profile = UserProfile.CreateParent(Guid.NewGuid(), "Parent");
            profile.ClearEvents();
            var requestId = Guid.NewGuid();

            profile.CompleteParentPinReset("  parent@kokenz.local ", requestId);

            profile.Events.OfType<ParentPinResetCompleted>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.ProfileId.ShouldBe(profile.Id);
                    evt.UserId.ShouldBe(profile.UserId);
                    evt.Email.ShouldBe("parent@kokenz.local");
                    evt.RequestId.ShouldBe(requestId);
                });
        }

        [Fact]
        public void ThrowWhenProfileIsNotParent()
        {
            var profile = UserProfile.CreateChild(Guid.NewGuid(), "Kid");

            Should.Throw<InvalidOperationException>(() =>
                profile.CompleteParentPinReset("parent@kokenz.local", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenEmailIsBlank()
        {
            var profile = UserProfile.CreateParent(Guid.NewGuid(), "Parent");

            Should.Throw<ArgumentException>(() =>
                profile.CompleteParentPinReset("  ", Guid.NewGuid()));
        }

        [Fact]
        public void ThrowWhenRequestIdIsEmpty()
        {
            var profile = UserProfile.CreateParent(Guid.NewGuid(), "Parent");

            Should.Throw<ArgumentException>(() =>
                profile.CompleteParentPinReset("parent@kokenz.local", Guid.Empty));
        }
    }
}
