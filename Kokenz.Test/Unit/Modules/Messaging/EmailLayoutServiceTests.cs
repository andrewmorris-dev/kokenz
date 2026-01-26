using Kokenz.Web.Modules.Messaging.Options;
using Kokenz.Web.Modules.Messaging.Services;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Unit.Modules.Messaging;

public sealed class EmailLayoutServiceTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ApplyLayoutAsync_ReplacesPlaceholders()
    {
        var root = Path.Combine(Path.GetTempPath(), $"kokenz-email-layout-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var layoutPath = Path.Combine(root, "layout.html");
        await File.WriteAllTextAsync(layoutPath, "<html>{email-body}|{base-url}|{asset-base-url}</html>");

        try
        {
            var options = Options.Create(new MessagingOptions
            {
                Templates = new EmailTemplateOptions
                {
                    LayoutTemplatePath = "layout.html",
                    BaseUrl = "https://example.com/",
                    AssetBaseUrl = "https://cdn.example.com/"
                }
            });
            var env = new TestHostEnvironment(root);
            var service = new EmailLayoutService(env, options);

            var html = await service.ApplyLayoutAsync("BODY", CancellationToken.None);

            html.ShouldContain("BODY");
            html.ShouldContain("https://example.com");
            html.ShouldContain("https://cdn.example.com");
            html.ShouldNotContain("{email-body}");
            html.ShouldNotContain("{base-url}");
            html.ShouldNotContain("{asset-base-url}");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task ApplyLayoutAsync_UsesBaseUrlWhenAssetBaseUrlMissing()
    {
        var root = Path.Combine(Path.GetTempPath(), $"kokenz-email-layout-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var layoutPath = Path.Combine(root, "layout.html");
        await File.WriteAllTextAsync(layoutPath, "<html>{email-body}|{base-url}|{asset-base-url}</html>");

        try
        {
            var options = Options.Create(new MessagingOptions
            {
                Templates = new EmailTemplateOptions
                {
                    LayoutTemplatePath = "layout.html",
                    BaseUrl = "https://example.com"
                }
            });
            var env = new TestHostEnvironment(root);
            var service = new EmailLayoutService(env, options);

            var html = await service.ApplyLayoutAsync("BODY", CancellationToken.None);

            html.ShouldContain("https://example.com|https://example.com");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public void Constructor_ThrowsWhenBaseUrlMissing()
    {
        var options = Options.Create(new MessagingOptions
        {
            Templates = new EmailTemplateOptions
            {
                LayoutTemplatePath = "layout.html"
            }
        });
        var env = new TestHostEnvironment(Path.GetTempPath());

        Should.Throw<InvalidOperationException>(() => new EmailLayoutService(env, options));
    }

    private sealed class TestHostEnvironment(string contentRootPath) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Kokenz.Tests";

        public string ContentRootPath { get; set; } = contentRootPath;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
