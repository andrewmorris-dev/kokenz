using Kokenz.Web.Modules.Media.Services;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Modules.Media.Data;

public sealed class Seeder : KokenzDbSeeder<Seeder, IModuleDb>
{
    private sealed record SeedAsset(string Key, string FileName);

    private static readonly SeedAsset[] SeedAssets =
    [
        new("promo.shared.page-title.background.lg", "demo-application-page-title-bg.jpg"),
        new("promo.shared.reviews-showcase.background.lg", "demo-application-home-slider-bg.jpg"),
        new("promo.page.how-it-works.presentation.background.lg", "demo-application-how-it-works-bg-01.jpg"),
        new("promo.page.faq.accordion.decoration.md", "demo-application-about-bg-right.png"),
        new("promo.page.home.hero.background.lg", "demo-application-home-banner.jpg"),
        new("promo.shared.brand.logo.white", "demo-application-logo-white.png"),
        new("promo.shared.brand.logo.white.2x", "demo-application-logo-white@@2x.png"),
        new("promo.shared.brand.logo.black", "demo-application-logo-black.png"),
        new("promo.shared.brand.logo.black.2x", "demo-application-logo-black@@2x.png"),
        new("promo.shared.store-badge.apple.white", "app-store-white.svg"),
        new("promo.shared.store-badge.google.white", "play-store-white.svg"),
        new("promo.shared.brand.icon.md", "promo-brand-icon-md.png"),
        new("promo.shared.brand.favicon", "favicon.png"),
        new("promo.shared.brand.apple-touch.57", "apple-touch-icon-57x57.png"),
        new("promo.shared.brand.apple-touch.72", "apple-touch-icon-72x72.png"),
        new("promo.shared.brand.apple-touch.114", "apple-touch-icon-114x114.png"),
        new("promo.page.home.hero.screen.primary.xl", "promo-home-hero-screen-primary-xl.png"),
        new("promo.page.home.hero.screen.secondary.lg", "promo-home-hero-screen-secondary-lg.png"),
        new("promo.page.home.feature-card.parent-controls.icon.sm", "promo-home-feature-parent-controls-sm.png"),
        new("promo.page.home.feature-card.goals.icon.sm", "promo-home-feature-goals-sm.png"),
        new("promo.page.home.feature-card.ledger.icon.sm", "promo-home-feature-ledger-sm.png"),
        new("promo.page.about.hero.image.lg", "promo-about-hero-lg.png"),
        new("promo.page.about.hero.float.md", "promo-about-hero-float-md.png"),
        new("promo.page.about.values.clarity.icon.md", "promo-about-values-clarity-md.png"),
        new("promo.page.about.values.kid-safe.icon.md", "promo-about-values-kid-safe-md.png"),
        new("promo.page.about.values.ledger.icon.md", "promo-about-values-ledger-md.png"),
        new("promo.page.download.value-chores.icon.md", "promo-download-value-chores-md.png"),
        new("promo.page.download.value-goals.icon.md", "promo-download-value-goals-md.png"),
        new("promo.page.download.value-kid-safe.icon.md", "promo-download-value-kid-safe-md.png"),
        new("promo.shared.download-cta.screen.left.xl", "promo-download-cta-screen-left-xl.png"),
        new("promo.shared.download-cta.screen.right.xl", "promo-download-cta-screen-right-xl.png"),
        new("promo.page.features.card.chores.icon.sm", "promo-features-chores-sm.png"),
        new("promo.page.features.card.goals.icon.sm", "promo-features-goals-sm.png"),
        new("promo.page.features.card.approvals.icon.sm", "promo-features-approvals-sm.png"),
        new("promo.page.features.card.ledger.icon.sm", "promo-features-ledger-sm.png"),
        new("promo.page.features.card.kid-safe.icon.sm", "promo-features-kid-safe-sm.png"),
        new("promo.page.features.card.mobile.icon.sm", "promo-features-mobile-sm.png"),
        new("promo.page.features.preview.image.lg", "promo-features-preview-lg.png"),
        new("promo.page.how-it-works.preview.image.lg", "promo-how-it-works-preview-lg.png"),
        new("promo.shared.reviews-showcase.avatar.one.md", "promo-review-avatar-1-md.png"),
        new("promo.shared.reviews-showcase.avatar.two.md", "promo-review-avatar-2-md.png"),
        new("promo.shared.reviews-showcase.avatar.three.md", "promo-review-avatar-3-md.png")
    ];

    protected override Task ApplyViews(IModuleDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        => Task.CompletedTask;

    protected override async Task SeedData(IModuleDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var environment = serviceProvider.GetRequiredService<IHostEnvironment>();
        var logger = serviceProvider.GetRequiredService<ILogger<Seeder>>();
        var storage = serviceProvider.GetRequiredService<IMediaStorage>();
        var seedRoot = Path.Combine(environment.ContentRootPath, "Modules", "Media", "Data", "Seeds", "Assets");

        if (!Directory.Exists(seedRoot))
        {
            logger.LogWarning("Media seed assets folder not found at {SeedRoot}. Skipping media seeding.", seedRoot);
            return;
        }

        foreach (var seed in SeedAssets)
        {
            var filePath = Path.Combine(seedRoot, seed.FileName);
            if (!File.Exists(filePath))
            {
                logger.LogWarning(
                    "Media seed asset missing for key {SeedKey}. Expected file {FileName}.",
                    seed.Key,
                    seed.FileName);
                continue;
            }

            var exists = await db.MediaAssets.AnyAsync(asset => asset.FileName == seed.FileName, cancellationToken);
            if (exists)
            {
                continue;
            }

            var contentType = ResolveContentType(seed.FileName);
            await using var stream = File.OpenRead(filePath);
            var formFile = new FormFile(stream, 0, stream.Length, "file", seed.FileName)
            {
                Headers = new HeaderDictionary(),
                ContentType = contentType
            };

            await storage.UploadAsync(formFile, cancellationToken);

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Seeded media asset {SeedKey} from {FileName}.", seed.Key, seed.FileName);
            }
        }
    }

    private static string ResolveContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            _ => throw new InvalidOperationException($"Unsupported seed asset file type: {fileName}")
        };
    }
}
