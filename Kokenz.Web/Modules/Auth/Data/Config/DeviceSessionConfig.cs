using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Auth.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="DeviceSession"/> entity.
/// </summary>
public sealed class DeviceSessionConfig() : EntityConfig<DeviceSession>(nameof(IModuleDb.DeviceSessions), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<DeviceSession> builder)
    {
        base.Configure(builder);

        builder.HasKey(session => session.Id);

        builder.Property(session => session.UserId)
            .IsRequired();

        builder.Property(session => session.TokenHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(session => session.ActiveProfileId);

        builder.Property(session => session.ParentVerifiedUntilUtc);

        builder.Property(session => session.LastSeenUtc)
            .IsRequired();

        builder.Property(session => session.RevokedOnUtc);

        builder.HasIndex(session => session.TokenHash)
            .IsUnique();

        builder.HasIndex(session => session.UserId);
    }
}
