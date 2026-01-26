using Kokenz.Web.Platform.Core.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Platform.Core.Data.Configs;

/// <summary>
/// Configuration for the shared outbox table.
/// </summary>
public class OutboxMessageConfig() : EntityConfig<OutboxMessage>(nameof(IKokenzDb.OutboxMessages))
{
    public override void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        base.Configure(builder);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.MessageType).IsRequired().HasMaxLength(512);
        builder.Property(x => x.PayloadJson).IsRequired().HasColumnType("jsonb");
        builder.Property(x => x.HeadersJson).HasColumnType("jsonb");
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.AttemptCount).IsRequired();
        builder.Property(x => x.NextAttemptOn).IsRequired();
        builder.Property(x => x.LockId).HasMaxLength(64);
        builder.Property(x => x.CorrelationId).HasMaxLength(64);
        builder.Property(x => x.DedupKey).HasMaxLength(128);
        builder.Property(x => x.LastError).HasColumnType("text");
        builder.Property(x => x.CreatedOn).IsRequired();
        builder.Property(x => x.LastModifiedOn).IsRequired();

        builder.HasIndex(x => new { x.Status, x.NextAttemptOn });
        builder.HasIndex(x => new { x.Status, x.UnlockedOn });
        builder.HasIndex(x => new { x.Status, x.ProcessedOn });
        builder.HasIndex(x => new { x.Status, x.LastModifiedOn });
        builder.HasIndex(x => x.UnlockedOn);
        builder.HasIndex(x => x.CorrelationId);
        builder.HasIndex(x => x.DedupKey).IsUnique();
    }
}
