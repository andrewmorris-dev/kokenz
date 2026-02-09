using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Auth.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="SignupIntent"/> entity.
/// </summary>
public sealed class SignupIntentConfig() : EntityConfig<SignupIntent>(nameof(IModuleDb.SignupIntents), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<SignupIntent> builder)
    {
        base.Configure(builder);

        builder.HasKey(intent => intent.Id);

        builder.Property(intent => intent.Email)
            .HasMaxLength(SignupIntent.Rules.EmailMaxLength)
            .IsRequired();

        builder.Property(intent => intent.Provider)
            .HasMaxLength(SignupIntent.Rules.ProviderMaxLength)
            .IsRequired();

        builder.Property(intent => intent.PlanKey)
            .HasMaxLength(SignupIntent.Rules.PlanKeyMaxLength);

        builder.Property(intent => intent.PlanInterval)
            .HasMaxLength(SignupIntent.Rules.PlanIntervalMaxLength);

        builder.Property(intent => intent.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(intent => intent.CheckoutSessionId)
            .HasMaxLength(SignupIntent.Rules.CheckoutSessionIdMaxLength);

        builder.Property(intent => intent.CheckoutUrl)
            .HasMaxLength(SignupIntent.Rules.CheckoutUrlMaxLength);

        builder.Property(intent => intent.UtmSource)
            .HasMaxLength(SignupIntent.Rules.UtmMaxLength);

        builder.Property(intent => intent.UtmMedium)
            .HasMaxLength(SignupIntent.Rules.UtmMaxLength);

        builder.Property(intent => intent.UtmCampaign)
            .HasMaxLength(SignupIntent.Rules.UtmMaxLength);

        builder.Property(intent => intent.UtmTerm)
            .HasMaxLength(SignupIntent.Rules.UtmMaxLength);

        builder.Property(intent => intent.UtmContent)
            .HasMaxLength(SignupIntent.Rules.UtmMaxLength);

        builder.Property(intent => intent.Referrer)
            .HasMaxLength(SignupIntent.Rules.ReferrerMaxLength);

        builder.Property(intent => intent.UserAgent)
            .HasMaxLength(SignupIntent.Rules.UserAgentMaxLength);

        builder.Property(intent => intent.IpAddress)
            .HasMaxLength(SignupIntent.Rules.IpAddressMaxLength);

        builder.HasIndex(intent => intent.UserId);
        builder.HasIndex(intent => intent.Email);
        builder.HasIndex(intent => intent.Status);
    }
}
