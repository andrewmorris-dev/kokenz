using Kokenz.Web.Modules.Planning.Domain.Model;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Planning.Data.Config;

public sealed class ChoreAssignmentConfig()
    : Kokenz.Web.Platform.Core.Data.Configs.EntityConfig<ChoreAssignment>(nameof(IModuleDb.ChoreAssignments), IModuleDb.SchemaName.ToLower())
{
    public override void Configure(EntityTypeBuilder<ChoreAssignment> builder)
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

        builder.Property(e => e.CreatedByProfileId)
            .IsRequired();

        builder.Property(e => e.Name)
            .HasMaxLength(ChoreAssignment.Rules.NameMaxLength)
            .IsRequired();

        builder.Property(e => e.TokenAmount)
            .IsRequired();

        builder.Property(e => e.RequiresApproval)
            .IsRequired();

        builder.Property(e => e.RecurrenceUnit)
            .IsRequired();

        builder.Property(e => e.RecurrenceInterval)
            .IsRequired();

        builder.Property(e => e.Weekdays)
            .IsRequired();

        builder.Property(e => e.FirstDueAtUtc)
            .IsRequired();

        builder.Property(e => e.OpensBeforeDueMinutes)
            .IsRequired();

        builder.Property(e => e.ClosesAfterDueMinutes)
            .IsRequired();

        builder.Property(e => e.EndsOnUtc);

        builder.HasIndex(e => e.HouseholdId);
        builder.HasIndex(e => e.ChildProfileId);
        builder.HasIndex(e => new { e.HouseholdId, e.ChildProfileId });
    }
}

