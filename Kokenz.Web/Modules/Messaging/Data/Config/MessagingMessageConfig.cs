using Kokenz.Web.Modules.Messaging.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Messaging.Data.Config;

public sealed class MessagingMessageConfig() : EntityConfig<MessagingMessage>(nameof(IModuleDb.MessagingMessages), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<MessagingMessage> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(MessagingMessage.Rules.ChannelMaxLength);

        builder.Property(x => x.MessageType)
            .IsRequired()
            .HasMaxLength(MessagingMessage.Rules.MessageTypeMaxLength);

        builder.Property(x => x.TemplateKey)
            .IsRequired()
            .HasMaxLength(MessagingMessage.Rules.TemplateKeyMaxLength);

        builder.Property(x => x.Subject)
            .IsRequired()
            .HasMaxLength(MessagingMessage.Rules.SubjectMaxLength);

        builder.Property(x => x.RecipientEmailAddress)
            .IsRequired()
            .HasMaxLength(MessagingMessage.Rules.EmailAddressMaxLength);

        builder.Property(x => x.RecipientName)
            .HasMaxLength(MessagingMessage.Rules.NameMaxLength);

        builder.Property(x => x.SenderEmailAddress)
            .IsRequired()
            .HasMaxLength(MessagingMessage.Rules.EmailAddressMaxLength);

        builder.Property(x => x.SenderName)
            .HasMaxLength(MessagingMessage.Rules.NameMaxLength);

        builder.Property(x => x.ReplyToEmailAddress)
            .HasMaxLength(MessagingMessage.Rules.EmailAddressMaxLength);

        builder.Property(x => x.ReplyToName)
            .HasMaxLength(MessagingMessage.Rules.NameMaxLength);

        builder.Property(x => x.ProviderName)
            .HasMaxLength(MessagingMessage.Rules.ProviderNameMaxLength);

        builder.Property(x => x.ProviderMessageIdentifier)
            .HasMaxLength(MessagingMessage.Rules.ProviderMessageIdMaxLength);

        builder.Property(x => x.BodyBlobPath)
            .IsRequired()
            .HasMaxLength(MessagingMessage.Rules.BlobPathMaxLength);

        builder.Property(x => x.BodyContentType)
            .IsRequired()
            .HasMaxLength(MessagingMessage.Rules.ContentTypeMaxLength);

        builder.Property(x => x.BodyChecksum)
            .IsRequired()
            .HasMaxLength(MessagingMessage.Rules.ChecksumMaxLength);

        builder.Property(x => x.BodyPreview)
            .HasMaxLength(MessagingMessage.Rules.PreviewMaxLength);

        builder.Property(x => x.PayloadJson)
            .HasColumnType("text");

        builder.Property(x => x.MetadataJson)
            .HasColumnType("text");

        builder.Property(x => x.LastError)
            .HasColumnType("text");

        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.MessageType);
    }
}
