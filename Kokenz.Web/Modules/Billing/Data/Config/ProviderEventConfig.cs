using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Billing.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="ProviderEvent"/> entity.
/// </summary>
public sealed class ProviderEventConfig() : EntityConfig<ProviderEvent>(nameof(IModuleDb.ProviderEvents), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<ProviderEvent> builder)
    {
        base.Configure(builder);

        builder.HasKey(evt => evt.Id);

        builder.Property(evt => evt.Provider)
            .IsRequired();

        builder.Property(evt => evt.ProviderEventId)
            .HasMaxLength(ProviderEvent.Rules.ProviderEventIdMaxLength)
            .IsRequired();

        builder.Property(evt => evt.EventType)
            .HasMaxLength(ProviderEvent.Rules.EventTypeMaxLength)
            .IsRequired();

        builder.Property(evt => evt.Status)
            .IsRequired();

        builder.Property(evt => evt.Payload)
            .IsRequired();

        builder.Property(evt => evt.Signature)
            .HasMaxLength(ProviderEvent.Rules.SignatureMaxLength);

        builder.Property(evt => evt.Error)
            .HasMaxLength(ProviderEvent.Rules.ErrorMaxLength);

        builder.Property(evt => evt.ReceivedOn)
            .IsRequired();

        builder.Property(evt => evt.ProcessedOn);

        builder.HasIndex(evt => new { evt.Provider, evt.ProviderEventId })
            .IsUnique();

        builder.HasIndex(evt => evt.Status);
    }
}
