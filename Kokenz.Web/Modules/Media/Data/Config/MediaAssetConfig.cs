using Kokenz.Web.Modules.Media.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Media.Data.Config;

public class MediaAssetConfig()
    : EntityConfig<MediaAsset>(nameof(IModuleDb.MediaAssets), IModuleDb.SchemaName.ToLower())
{
    public override void Configure(EntityTypeBuilder<MediaAsset> builder)
    {
        base.Configure(builder);

        builder.HasKey(asset => asset.Id);

        builder.Property(asset => asset.BlobName)
            .HasMaxLength(MediaAsset.Rules.BlobNameMaxLength)
            .IsRequired();

        builder.Property(asset => asset.FileName)
            .HasMaxLength(MediaAsset.Rules.FileNameMaxLength)
            .IsRequired();

        builder.Property(asset => asset.ContentType)
            .HasMaxLength(MediaAsset.Rules.ContentTypeMaxLength)
            .IsRequired();

        builder.Property(asset => asset.SizeBytes)
            .IsRequired();

        builder.Property(asset => asset.AttachedOn);

        builder.HasIndex(asset => asset.BlobName)
            .IsUnique();

        builder.HasIndex(asset => new { asset.AttachedOn, asset.CreatedOn });
    }
}
