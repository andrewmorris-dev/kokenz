using Kokenz.Web.Modules.Messaging.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Messaging.Services;

public interface IEmailLayoutService
{
    Task<string> ApplyLayoutAsync(string bodyHtml, CancellationToken cancellationToken);
}

public sealed class EmailLayoutService : IEmailLayoutService
{
    private readonly string _layoutPath;
    private readonly string _baseUrl;
    private readonly string _assetBaseUrl;
    private readonly object _lock = new();
    private string? _cachedLayout;

    public EmailLayoutService(IHostEnvironment environment, IOptions<MessagingOptions> options)
    {
        if (environment is null)
        {
            throw new ArgumentNullException(nameof(environment));
        }

        var templateOptions = options?.Value?.Templates ?? new EmailTemplateOptions();
        var templatePath = templateOptions.LayoutTemplatePath ?? string.Empty;
        if (string.IsNullOrWhiteSpace(templatePath))
        {
            throw new InvalidOperationException("Messaging template layout path is not configured.");
        }

        _layoutPath = Path.Combine(environment.ContentRootPath, templatePath);
        _baseUrl = NormalizeBaseUrl(templateOptions.BaseUrl);
        if (string.IsNullOrWhiteSpace(_baseUrl))
        {
            throw new InvalidOperationException("Messaging template base URL is not configured.");
        }

        _assetBaseUrl = NormalizeBaseUrl(templateOptions.AssetBaseUrl);
        if (string.IsNullOrWhiteSpace(_assetBaseUrl))
        {
            _assetBaseUrl = _baseUrl;
        }
    }

    public async Task<string> ApplyLayoutAsync(string bodyHtml, CancellationToken cancellationToken)
    {
        var layout = await GetLayoutAsync(cancellationToken);
        return layout
            .Replace("{email-body}", bodyHtml ?? string.Empty, StringComparison.Ordinal)
            .Replace("{base-url}", _baseUrl, StringComparison.Ordinal)
            .Replace("{asset-base-url}", _assetBaseUrl, StringComparison.Ordinal);
    }

    private async Task<string> GetLayoutAsync(CancellationToken cancellationToken)
    {
        if (_cachedLayout is not null)
        {
            return _cachedLayout;
        }

        lock (_lock)
        {
            if (_cachedLayout is not null)
            {
                return _cachedLayout;
            }
        }

        if (!File.Exists(_layoutPath))
        {
            throw new FileNotFoundException($"Email layout template not found at '{_layoutPath}'.");
        }

        var content = await File.ReadAllTextAsync(_layoutPath, cancellationToken);

        lock (_lock)
        {
            _cachedLayout ??= content;
        }

        return content;
    }

    private static string NormalizeBaseUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Trim().TrimEnd('/');
    }
}
