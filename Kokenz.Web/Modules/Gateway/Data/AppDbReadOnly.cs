using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Gateway.Data;

public class AppDbReadOnly(DbContextOptions<AppDbReadOnly> options, IHandlerContextAccessor accessor) : AppDb(options, accessor),
    Kokenz.Web.Modules.Auth.Data.IModuleDbReadOnly,
    Kokenz.Web.Modules.Billing.Data.IModuleDbReadOnly,
    Kokenz.Web.Modules.Planning.Data.IModuleDbReadOnly,
    Kokenz.Web.Modules.Media.Data.IModuleDbReadOnly,
    Kokenz.Web.Modules.Messaging.Data.IModuleDbReadOnly,
    Kokenz.Web.Modules.Wallet.Data.IModuleDbReadOnly
{
    protected override void KokenzOnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.KokenzOnConfiguring(optionsBuilder);
        optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    }

    public override int SaveChanges()
        => throw new InvalidOperationException("This database context is read-only. Saving changes is not allowed.");

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("This database context is read-only. Saving changes is not allowed.");
}
