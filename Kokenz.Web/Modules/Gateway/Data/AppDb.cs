using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Media.Domain.Model;
using Kokenz.Web.Modules.Messaging.Domain.Model;
using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Gateway.Data;

public class AppDb : KokenzDb<AppUser, AppRole>,
    Kokenz.Web.Modules.Auth.Data.IModuleDb,
    Kokenz.Web.Modules.Billing.Data.IModuleDb,
    Kokenz.Web.Modules.Planning.Data.IModuleDb,
    Kokenz.Web.Modules.Media.Data.IModuleDb,
    Kokenz.Web.Modules.Messaging.Data.IModuleDb,
    Kokenz.Web.Modules.Wallet.Data.IModuleDb,
    IDataProtectionKeyContext
{
    public AppDb(DbContextOptions<AppDb> options, IHandlerContextAccessor accessor) : base(options, accessor)
    {
        
    }

    protected AppDb(DbContextOptions options, IHandlerContextAccessor accessor) : base(options, accessor)
    {
        
    }
    
    protected override void KokenzOnModelCreating(ModelBuilder builder)
    {
        builder.ConfigureAuthSchema();
        builder.ApplyConfigurationsFromAssembly(typeof(Kokenz.Web.Modules.Billing.Data.IModuleDb).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(Kokenz.Web.Modules.Planning.Data.IModuleDb).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(Kokenz.Web.Modules.Media.Data.IModuleDb).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(Kokenz.Web.Modules.Messaging.Data.IModuleDb).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(Kokenz.Web.Modules.Wallet.Data.IModuleDb).Assembly);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDb).Assembly);
    }
    
    protected override void KokenzOnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Additional write-context configuration can be applied here if needed.
    }

    // Planning Module
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<ChoreAssignment> ChoreAssignments => Set<ChoreAssignment>();
    public DbSet<ChoreOccurrence> ChoreOccurrences => Set<ChoreOccurrence>();

    // Billing Module
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<PlanPrice> PlanPrices => Set<PlanPrice>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Entitlement> Entitlements => Set<Entitlement>();
    public DbSet<ProviderCustomer> ProviderCustomers => Set<ProviderCustomer>();
    public DbSet<ProviderEvent> ProviderEvents => Set<ProviderEvent>();

    // Media Module
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();

    // Messaging Module
    public DbSet<MessagingMessage> MessagingMessages => Set<MessagingMessage>();

    // Auth Module
    public DbSet<Household> Households => Set<Household>();
    public DbSet<HouseholdMember> HouseholdMembers => Set<HouseholdMember>();
    public DbSet<DeviceSession> DeviceSessions => Set<DeviceSession>();
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<SignupIntent> SignupIntents => Set<SignupIntent>();
    public DbSet<AccountAccess> AccountAccesses => Set<AccountAccess>();

    // Wallet Module
    public DbSet<WalletAccount> WalletAccounts => Set<WalletAccount>();
    public DbSet<WalletLedgerEntry> WalletLedgerEntries => Set<WalletLedgerEntry>();
    public DbSet<WalletRedemption> WalletRedemptions => Set<WalletRedemption>();

    // Data Protection
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;
}
