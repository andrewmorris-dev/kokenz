using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Test.Unit.Modules.Gateway.Data;

public static class AppDbReadOnlyTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class SaveChangesShould
    {
        [Fact]
        public void ThrowForSyncSave()
        {
            var db = CreateDb();

            Should.Throw<InvalidOperationException>(() => db.SaveChanges());
        }

        [Fact]
        public async Task ThrowForAsyncSave()
        {
            var db = CreateDb();

            await Should.ThrowAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }
    }

    private static AppDbReadOnly CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbReadOnly>()
            .UseNpgsql("Host=localhost;Database=postgres;Username=postgres;Password=postgres")
            .Options;

        return new AppDbReadOnly(options, new HandlerContextAccessor());
    }
}
