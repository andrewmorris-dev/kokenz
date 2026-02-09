using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Auth.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="HouseholdMember"/> entity.
/// </summary>
public sealed class HouseholdMemberConfig() : EntityConfig<HouseholdMember>(nameof(IModuleDb.HouseholdMembers), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<HouseholdMember> builder)
    {
        base.Configure(builder);

        builder.HasKey(member => member.Id);

        builder.Property(member => member.HouseholdId)
            .IsRequired();

        builder.Property(member => member.UserId)
            .IsRequired();

        builder.Property(member => member.Role)
            .IsRequired();

        builder.HasIndex(member => new { member.HouseholdId, member.UserId })
            .IsUnique();

        builder.HasIndex(member => member.UserId);
    }
}
