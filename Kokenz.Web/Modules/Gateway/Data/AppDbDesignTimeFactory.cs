using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kokenz.Web.Modules.Gateway.Data;

// Allows `dotnet ef` to run without requiring Aspire/AppHost connection-string wiring.
public sealed class AppDbDesignTimeFactory : IDesignTimeDbContextFactory<AppDb>
{
    public AppDb CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<AppDb>();

        // Placeholder connection string for design-time metadata. No database connection is required
        // to scaffold migrations.
        builder.UseNpgsql("Host=localhost;Database=kokenz;Username=kokenz;Password=kokenz");

        return new AppDb(builder.Options, new HandlerContextAccessor());
    }
}

