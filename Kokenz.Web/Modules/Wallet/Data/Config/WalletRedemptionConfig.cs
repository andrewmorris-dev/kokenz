using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Wallet.Data.Config;

public sealed class WalletRedemptionConfig()
    : EntityConfig<WalletRedemption>(nameof(IModuleDb.WalletRedemptions), IModuleDb.SchemaName.ToLower())
{
    public override void Configure(EntityTypeBuilder<WalletRedemption> builder)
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

        builder.Property(e => e.RequestedByProfileId)
            .IsRequired();

        builder.Property(e => e.GoalId)
            .IsRequired();

        builder.Property(e => e.GoalName)
            .HasMaxLength(WalletRedemption.Rules.GoalNameMaxLength)
            .IsRequired();

        builder.Property(e => e.GoalTokenCost)
            .IsRequired();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_wallet_walletredemptions_goal_token_cost_non_negative",
                "\"GoalTokenCost\" >= 0");
            table.HasCheckConstraint(
                "CK_wallet_walletredemptions_tokens_charged_valid_range",
                "\"TokensCharged\" IS NULL OR (\"TokensCharged\" >= 0 AND \"TokensCharged\" <= \"GoalTokenCost\")");
        });

        builder.Property(e => e.RedemptionRequiresApproval)
            .IsRequired();

        builder.Property(e => e.Status)
            .IsRequired();

        builder.Property(e => e.DecidedByProfileId);
        builder.Property(e => e.DecidedOnUtc);

        builder.Property(e => e.DecisionReason)
            .HasMaxLength(WalletRedemption.Rules.DecisionReasonMaxLength);

        builder.Property(e => e.TokensCharged);

        builder.Property(e => e.LedgerEntryId);

        builder.HasIndex(e => e.HouseholdId);
        builder.HasIndex(e => e.ChildProfileId);
        builder.HasIndex(e => new { e.HouseholdId, e.Status });
        builder.HasIndex(e => new { e.HouseholdId, e.ChildProfileId, e.Status });
        builder.HasIndex(e => new { e.HouseholdId, e.ChildProfileId, e.CreatedOn });
    }
}
