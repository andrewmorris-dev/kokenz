namespace Kokenz.Web.Modules.Messaging.Options;

/// <summary>
/// Provides configuration for the messaging module, including email defaults, providers, and storage.
/// </summary>
public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    public MessagingEmailOptions Email { get; set; } = new();

    public PostmarkOptions Postmark { get; set; } = new();

    public MessagingBodyStorageOptions BodyStorage { get; set; } = new();

    public EmailTemplateOptions Templates { get; set; } = new();
}

/// <summary>
/// Default email addressing configuration applied when no per-message overrides are provided.
/// </summary>
public sealed class MessagingEmailOptions
{
    /// <summary>
    /// Controls whether outbound email is delivered via an external provider (for example, Postmark).
    /// When disabled, the messaging pipeline will use a stub sender that records a successful submission
    /// without delivering externally.
    /// </summary>
    public bool? DeliveryEnabled { get; set; }

    public string? FromEmailAddress { get; set; }

    public string? FromName { get; set; }

    public string? ReplyToEmailAddress { get; set; }

    public string? ReplyToName { get; set; }
}

/// <summary>
/// Postmark configuration for outbound email delivery.
/// </summary>
public sealed class PostmarkOptions
{
    public string? ServerToken { get; set; }

    public string? MessageStream { get; set; }
}

/// <summary>
/// Controls where rendered message bodies are stored.
/// </summary>
public sealed class MessagingBodyStorageOptions
{
    public string RootPrefix { get; set; } = "messaging";
}

/// <summary>
/// Email template rendering configuration.
/// </summary>
public sealed class EmailTemplateOptions
{
    public string LayoutTemplatePath { get; set; } = "Modules/Messaging/Templates/email-template.html";

    public string BaseUrl { get; set; } = string.Empty;

    public string? AssetBaseUrl { get; set; }
}

public static class MessagingStorageDefaults
{
    public const string ContainerResourceName = "kokenz-storage";
    public const string ContainerName = "kokenz";
}
