using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Auth.Data.Config;

public class UserProfileConfig() : EntityConfig<UserProfile>(nameof(IModuleDb.Profiles), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        base.Configure(builder);

        builder.HasKey(profile => profile.Id);

        builder.Property(profile => profile.DisplayName)
            .HasMaxLength(UserProfile.Rules.NameMaxLength)
            .IsRequired();

        builder.Property(profile => profile.Type)
            .IsRequired();

        builder.Property(profile => profile.UserId)
            .IsRequired();

        builder.Property(profile => profile.PinHash)
            .HasMaxLength(UserProfile.Rules.PinHashMaxLength);

        builder.Property(profile => profile.PinFailedCount)
            .IsRequired();

        builder.Property(profile => profile.PinLockoutEnd);

        builder.Property(profile => profile.PinLastChangedOn);

        builder.Property(profile => profile.RowVersion)
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.HasIndex(profile => profile.UserId);
        builder.HasIndex(profile => new { profile.UserId, profile.Type });
    }
}
