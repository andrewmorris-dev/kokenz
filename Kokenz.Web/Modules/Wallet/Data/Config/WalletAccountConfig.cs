using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Wallet.Data.Config;

public sealed class WalletAccountConfig()
    : EntityConfig<WalletAccount>(nameof(IModuleDb.WalletAccounts), IModuleDb.SchemaName.ToLower())
{
    public override void Configure(EntityTypeBuilder<WalletAccount> builder)
    {
        base.Configure(builder);

        builder.HasKey(e => e.Id);

        builder.Property(e => e.RowVersion)
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.Property(e => e.HouseholdId)
            .IsRequired();

        builder.Property(e => e.ChildProfileId)
            .IsRequired();

        builder.Property(e => e.Balance)
            .IsRequired();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_wallet_walletaccounts_balance_non_negative",
                "\"Balance\" >= 0");
        });

        builder.HasIndex(e => e.HouseholdId);
        builder.HasIndex(e => e.ChildProfileId);
        builder.HasIndex(e => new { e.HouseholdId, e.ChildProfileId })
            .IsUnique();
    }
}
