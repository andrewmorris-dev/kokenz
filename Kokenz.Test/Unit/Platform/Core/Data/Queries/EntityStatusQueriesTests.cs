using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Data.Queries;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Test.Unit.Platform.Core.Data.Queries;

public static class EntityStatusQueriesTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class FiltersShould
    {
        [Fact]
        public void FilterByEachStatus()
        {
            var items = new[]
            {
                new StatusItem(AuditStatus.Active),
                new StatusItem(AuditStatus.Inactive),
                new StatusItem(AuditStatus.Deleted)
            }.AsQueryable();

            items.WithAnActiveStatus().Single().AuditStatus.ShouldBe(AuditStatus.Active);
            items.WithAnInactiveStatus().Single().AuditStatus.ShouldBe(AuditStatus.Inactive);
            items.WithADeletedStatus().Single().AuditStatus.ShouldBe(AuditStatus.Deleted);
        }

        [Fact]
        public void ThrowWhenQueryIsNull()
        {
            Should.Throw<ArgumentNullException>(() =>
                EntityStatusQueries.WithAnActiveStatus<StatusItem>(null!));
        }
    }

    private sealed record StatusItem(AuditStatus AuditStatus) : IStatus;
}
