using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Auth.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="Profile"/> entity.
/// </summary>
public class ProfileConfig() : EntityConfig<Profile>(nameof(IModuleDb.Profiles), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<Profile> builder)
    {
        base.Configure(builder);

        builder.HasKey(profile => profile.Id);

        builder.Property(profile => profile.DisplayName)
            .HasMaxLength(Profile.Rules.NameMaxLength)
            .IsRequired();

        builder.Property(profile => profile.Type)
            .IsRequired();

        builder.Property(profile => profile.HouseholdId)
            .IsRequired();

        builder.Property(profile => profile.PinHash)
            .HasMaxLength(Profile.Rules.PinHashMaxLength);

        builder.Property(profile => profile.PinFailedCount)
            .IsRequired();

        builder.Property(profile => profile.PinLockoutEnd);

        builder.Property(profile => profile.PinLastChangedOn);

        builder.Property(profile => profile.RowVersion)
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.HasIndex(profile => profile.HouseholdId);
        builder.HasIndex(profile => new { profile.HouseholdId, profile.Type });
    }
}
