using Kokenz.Web.Platform.Core.Data.Queries;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Test.Unit.Platform.Core.Data.Queries;

public static class GenericAttributeViewQueriesTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ForEntityShould
    {
        [Fact]
        public void ThrowWhenEntityIsNull()
        {
            var query = new List<TestView>().AsQueryable();

            Should.Throw<ArgumentNullException>(() => GenericAttributeViewQueries.ForEntity(query, null!, "group"));
        }

        [Fact]
        public void ThrowWhenKeyGroupIsMissing()
        {
            var query = new List<TestView>().AsQueryable();
            var entity = new TestEntity { Id = Guid.NewGuid() };

            Should.Throw<ArgumentException>(() => GenericAttributeViewQueries.ForEntity(query, entity, string.Empty));
        }

        [Fact]
        public void BuildFilterExpression()
        {
            var query = new List<TestView>().AsQueryable();
            var entity = new TestEntity { Id = Guid.NewGuid() };

            var filtered = GenericAttributeViewQueries.ForEntity(query, entity, "group");
            var expression = filtered.Expression.ToString();

            expression.ShouldContain("EntityId");
            expression.ShouldContain("KeyGroup");
        }
    }

    private sealed class TestView
    {
    }

    private sealed class TestEntity : IEntity<Guid>
    {
        public Guid Id { get; set; }
    }
}
