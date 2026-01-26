using Xunit;

namespace Kokenz.Test.E2E.Infrastructure;

[CollectionDefinition(CollectionName)]
public sealed class PlaywrightCollection : ICollectionFixture<PlaywrightAppFixture>
{
    public const string CollectionName = "Playwright";
}
