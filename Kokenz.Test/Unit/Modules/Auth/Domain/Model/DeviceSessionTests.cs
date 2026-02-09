using Kokenz.Web.Modules.Auth.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Auth.Domain.Model;

public static class DeviceSessionTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void ThrowWhenUserIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => DeviceSession.Create(Guid.Empty, "hash", DateTimeOffset.UtcNow));
        }

        [Fact]
        public void ThrowWhenTokenHashIsBlank()
        {
            Should.Throw<ArgumentException>(() => DeviceSession.Create(Guid.NewGuid(), "  ", DateTimeOffset.UtcNow));
        }

        [Fact]
        public void InitializeState()
        {
            var userId = Guid.NewGuid();
            var now = DateTimeOffset.UtcNow;

            var session = DeviceSession.Create(userId, "hash", now);

            session.Id.ShouldNotBe(Guid.Empty);
            session.UserId.ShouldBe(userId);
            session.TokenHash.ShouldBe("hash");
            session.ActiveProfileId.ShouldBeNull();
            session.ParentVerifiedUntilUtc.ShouldBeNull();
            session.LastSeenUtc.ShouldBe(now);
            session.RevokedOnUtc.ShouldBeNull();
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class SelectionShould
    {
        [Fact]
        public void ThrowWhenProfileIdIsEmpty()
        {
            var session = DeviceSession.Create(Guid.NewGuid(), "hash", DateTimeOffset.UtcNow);
            Should.Throw<ArgumentException>(() => session.SelectProfile(Guid.Empty, DateTimeOffset.UtcNow, null));
        }

        [Fact]
        public void SetActiveProfileAndVerification()
        {
            var now = DateTimeOffset.UtcNow;
            var verifiedUntil = now.AddMinutes(5);
            var profileId = Guid.NewGuid();
            var session = DeviceSession.Create(Guid.NewGuid(), "hash", now.AddMinutes(-1));

            session.SelectProfile(profileId, now, verifiedUntil);

            session.ActiveProfileId.ShouldBe(profileId);
            session.ParentVerifiedUntilUtc.ShouldBe(verifiedUntil);
            session.LastSeenUtc.ShouldBe(now);
        }

        [Fact]
        public void ClearSelectionResetsFields()
        {
            var now = DateTimeOffset.UtcNow;
            var session = DeviceSession.Create(Guid.NewGuid(), "hash", now.AddMinutes(-1));
            session.SelectProfile(Guid.NewGuid(), now, now.AddMinutes(5));

            var clearedAt = now.AddMinutes(1);
            session.ClearSelection(clearedAt);

            session.ActiveProfileId.ShouldBeNull();
            session.ParentVerifiedUntilUtc.ShouldBeNull();
            session.LastSeenUtc.ShouldBe(clearedAt);
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class RevokeShould
    {
        [Fact]
        public void SetRevokedOnAndUpdateLastSeen()
        {
            var now = DateTimeOffset.UtcNow;
            var session = DeviceSession.Create(Guid.NewGuid(), "hash", now.AddMinutes(-1));

            session.Revoke(now);

            session.RevokedOnUtc.ShouldBe(now);
            session.LastSeenUtc.ShouldBe(now);
        }
    }
}

