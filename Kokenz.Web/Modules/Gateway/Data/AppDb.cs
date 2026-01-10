using Kokenz.Web.Modules.Media.Domain.Model;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Gateway.Data;

public class AppDb : KokenzDb,
    Kokenz.Web.Modules.Planning.Data.IModuleDb,
    Kokenz.Web.Modules.Media.Data.IModuleDb,
    Kokenz.Web.Modules.Wallet.Data.IModuleDb
{
    public AppDb(DbContextOptions<AppDb> options, IHandlerContextAccessor accessor) : base(options, accessor)
    {
        
    }

    protected AppDb(DbContextOptions options, IHandlerContextAccessor accessor) : base(options, accessor)
    {
        
    }
    
    protected override void KokenzOnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(Kokenz.Web.Modules.Planning.Data.IModuleDb).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(Kokenz.Web.Modules.Media.Data.IModuleDb).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(Kokenz.Web.Modules.Wallet.Data.IModuleDb).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDb).Assembly);
    }
    
    protected override void KokenzOnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Additional write-context configuration can be applied here if needed.
    }

    // Planning Module
    public DbSet<Goal> Goals => Set<Goal>();

    // Media Module
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
}
