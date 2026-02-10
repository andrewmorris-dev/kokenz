using Kokenz.Web.Modules.Planning.Domain.Model;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Planning.Data.Config;

public sealed class ChoreOccurrenceConfig()
    : Kokenz.Web.Platform.Core.Data.Configs.EntityConfig<ChoreOccurrence>(nameof(IModuleDb.ChoreOccurrences), IModuleDb.SchemaName.ToLower())
{
    public override void Configure(EntityTypeBuilder<ChoreOccurrence> builder)
    {
        base.Configure(builder);

        builder.HasKey(e => e.Id);

        builder.Property(e => e.RowVersion)
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.Property(e => e.HouseholdId)
            .IsRequired();

        builder.Property(e => e.AssignmentId)
            .IsRequired();

        builder.Property(e => e.ChildProfileId)
            .IsRequired();

        builder.Property(e => e.ChoreName)
            .HasMaxLength(ChoreOccurrence.Rules.ChoreNameMaxLength)
            .IsRequired();

        builder.Property(e => e.TokenAmount)
            .IsRequired();

        builder.Property(e => e.RequiresApproval)
            .IsRequired();

        builder.Property(e => e.DueAtUtc)
            .IsRequired();

        builder.Property(e => e.OpensAtUtc)
            .IsRequired();

        builder.Property(e => e.ClosesAtUtc)
            .IsRequired();

        builder.Property(e => e.Status)
            .IsRequired();

        builder.Property(e => e.CompletedByProfileId);
        builder.Property(e => e.CompletedOnUtc);
        builder.Property(e => e.DecidedByProfileId);
        builder.Property(e => e.DecidedOnUtc);

        builder.Property(e => e.DecisionReason)
            .HasMaxLength(ChoreOccurrence.Rules.DecisionReasonMaxLength);

        builder.HasIndex(e => e.HouseholdId);
        builder.HasIndex(e => e.ChildProfileId);
        builder.HasIndex(e => e.AssignmentId);

        builder.HasIndex(e => new { e.HouseholdId, e.Status });
        builder.HasIndex(e => new { e.HouseholdId, e.ChildProfileId, e.Status });

        builder.HasIndex(e => new { e.AssignmentId, e.DueAtUtc })
            .IsUnique();
    }
}

