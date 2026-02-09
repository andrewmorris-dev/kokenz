using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Auth.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="AccountAccess"/> entity.
/// </summary>
public sealed class AccountAccessConfig() : EntityConfig<AccountAccess>(nameof(IModuleDb.AccountAccesses), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<AccountAccess> builder)
    {
        base.Configure(builder);

        builder.HasKey(access => access.Id);

        builder.Property(access => access.UserId)
            .IsRequired();

        builder.Property(access => access.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(access => access.Reason)
            .HasMaxLength(AccountAccess.Rules.ReasonMaxLength);

        builder.Property(access => access.LastCheckoutSessionId)
            .HasMaxLength(AccountAccess.Rules.CheckoutSessionIdMaxLength);

        builder.Property(access => access.ActivatedOn);

        builder.HasIndex(access => access.UserId)
            .IsUnique();
    }
}
