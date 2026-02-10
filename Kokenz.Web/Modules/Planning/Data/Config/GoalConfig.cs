using Kokenz.Web.Modules.Planning.Domain.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Planning.Data.Config;

public class GoalConfig() : Kokenz.Web.Platform.Core.Data.Configs.EntityConfig<Goal>(nameof(IModuleDb.Goals), IModuleDb.SchemaName.ToLower())
{
    
    public override void Configure(EntityTypeBuilder<Goal> builder)
    {
        base.Configure(builder);
        
        builder.HasKey(e => e.Id);

        builder.Property(e => e.RowVersion)
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.Property(e => e.HouseholdId)
            .IsRequired();

        builder.Property(e => e.CreatedByProfileId)
            .IsRequired();

        builder.HasIndex(e => e.HouseholdId);

        builder.Property(e => e.Name)
            .HasMaxLength(Goal.Rules.NameMaxLength)
            .IsRequired();

        builder.Property(e => e.ImageAssetId);

        builder.Property(e => e.TokenCost)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(e => e.RedemptionRequiresApproval)
            .IsRequired()
            .HasDefaultValue(true);
    }
}
