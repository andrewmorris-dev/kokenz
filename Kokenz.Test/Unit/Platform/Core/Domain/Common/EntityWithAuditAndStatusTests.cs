using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Test.Unit.Platform.Core.Domain.Common;

public static class EntityWithAuditAndStatusTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class AuditStatusShould
    {
        [Fact]
        public void ReflectActivationAndDeactivation()
        {
            var entity = new TestEntity();

            entity.AuditStatus.ShouldBe(AuditStatus.Active);

            var userId = Guid.NewGuid();
            entity.Deactivate(userId);

            entity.InactivatedOn.ShouldNotBeNull();
            entity.InactivatedBy.ShouldBe(userId);
            entity.AuditStatus.ShouldBe(AuditStatus.Inactive);

            entity.Activate(userId);

            entity.InactivatedOn.ShouldBeNull();
            entity.InactivatedBy.ShouldBeNull();
            entity.AuditStatus.ShouldBe(AuditStatus.Active);
        }

        [Fact]
        public void PreferDeletedStatusWhenMultipleFlagsAreSet()
        {
            var entity = new TestEntity();
            var userId = Guid.NewGuid();

            entity.Deactivate(userId);
            entity.Delete(userId);

            entity.DeletedOn.ShouldNotBeNull();
            entity.DeletedBy.ShouldBe(userId);
            entity.AuditStatus.ShouldBe(AuditStatus.Deleted);
        }

        [Fact]
        public void RestoreDeletedEntities()
        {
            var entity = new TestEntity();
            var userId = Guid.NewGuid();

            entity.Delete(userId);

            entity.DeletedOn.ShouldNotBeNull();
            entity.DeletedBy.ShouldBe(userId);
            entity.AuditStatus.ShouldBe(AuditStatus.Deleted);

            entity.Restore(userId);

            entity.DeletedOn.ShouldBeNull();
            entity.DeletedBy.ShouldBeNull();
            entity.AuditStatus.ShouldBe(AuditStatus.Active);
        }
    }

    private sealed class TestEntity : EntityWithAuditAndStatus<Guid>
    {
    }
}
