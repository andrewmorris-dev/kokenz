using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Wallet.Data.Config;

public sealed class WalletLedgerEntryConfig()
    : EntityConfig<WalletLedgerEntry>(nameof(IModuleDb.WalletLedgerEntries), IModuleDb.SchemaName.ToLower())
{
    public override void Configure(EntityTypeBuilder<WalletLedgerEntry> builder)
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

        builder.Property(e => e.ActorProfileId)
            .IsRequired();

        builder.Property(e => e.EntryType)
            .HasMaxLength(WalletLedgerEntry.Rules.EntryTypeMaxLength)
            .IsRequired();

        builder.Property(e => e.Amount)
            .IsRequired();

        builder.Property(e => e.Reason)
            .HasMaxLength(WalletLedgerEntry.Rules.ReasonMaxLength)
            .IsRequired();

        builder.Property(e => e.OccurredOnUtc)
            .IsRequired();

        builder.Property(e => e.BalanceAfter)
            .IsRequired();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_wallet_walletledgerentries_balance_after_non_negative",
                "\"BalanceAfter\" >= 0");
        });

        builder.Property(e => e.ReferenceType)
            .HasMaxLength(WalletLedgerEntry.Rules.ReferenceTypeMaxLength);

        builder.Property(e => e.ReferenceId);

        builder.HasIndex(e => e.HouseholdId);
        builder.HasIndex(e => e.ChildProfileId);
        builder.HasIndex(e => new { e.HouseholdId, e.ChildProfileId, e.OccurredOnUtc });

        builder.HasIndex(e => new { e.ReferenceType, e.ReferenceId })
            .IsUnique();
    }
}
