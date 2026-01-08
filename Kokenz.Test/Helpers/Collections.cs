using Xunit;

namespace Kokenz.Test.Helpers;

[CollectionDefinition("Seeder", DisableParallelization = true)]
public sealed class SeederCollection : ICollectionFixture<TestFixture>
{
}
