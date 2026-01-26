using Kokenz.Web.Modules.Messaging.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Test.Helpers;

internal sealed class MessagingTestDbContext(DbContextOptions<MessagingTestDbContext> options, IHandlerContextAccessor accessor)
    : KokenzDb<IdentityUser<Guid>, IdentityRole<Guid>>(options, accessor),
        Kokenz.Web.Modules.Messaging.Data.IModuleDb
{
    public DbSet<MessagingMessage> MessagingMessages => Set<MessagingMessage>();

    protected override void KokenzOnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(Kokenz.Web.Modules.Messaging.Data.IModuleDb).Assembly);
    }

    protected override void KokenzOnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
    }
}
