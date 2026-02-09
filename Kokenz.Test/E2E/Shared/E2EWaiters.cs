using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Shared;

public sealed class AppReadyPayload
{
    public string? Mode { get; set; }
    public string? Path { get; set; }
    public long Timestamp { get; set; }
}

public static class E2EWaiters
{
    private const string ReadySelector = "#e2e-ready[data-e2e-ready='true']";

    public static async Task<AppReadyPayload> NavigateAndWaitForAppReadyAsync(
        IPage page,
        string url,
        int timeoutMs = 60_000)
    {
        ArgumentNullException.ThrowIfNull(page);

        await page.GotoAsync(url, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = timeoutMs
        });
        return await WaitForAppReadyAsync(page, TimeSpan.FromMilliseconds(timeoutMs));
    }

    public static async Task<AppReadyPayload> WaitForAppReadyAsync(IPage page, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(page);

        var waitTimeout = timeout ?? TimeSpan.FromSeconds(60);
        // The E2E-ready beacon is rendered via an interactive server island (no prerender), so it can
        // take longer than a few seconds to appear on cold starts. Keep a fallback for non-interactive
        // pages, but wait long enough to make UI interactions reliable.
        var beaconTimeout = TimeSpan.FromSeconds(Math.Min(20, waitTimeout.TotalSeconds));
        IElementHandle? element = null;

        try
        {
            element = await page.WaitForSelectorAsync(ReadySelector, new PageWaitForSelectorOptions
            {
                State = WaitForSelectorState.Attached,
                Timeout = (float)beaconTimeout.TotalMilliseconds
            });
        }
        catch (TimeoutException)
        {
            await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        }

        if (element is not null)
        {
            var mode = await element.GetAttributeAsync("data-mode");
            var path = await element.GetAttributeAsync("data-path");
            var timestampRaw = await element.GetAttributeAsync("data-ts");
            _ = long.TryParse(timestampRaw, out var timestamp);

            return new AppReadyPayload
            {
                Mode = mode,
                Path = path,
                Timestamp = timestamp
            };
        }

        var fallbackPath = page.Url;
        if (Uri.TryCreate(fallbackPath, UriKind.Absolute, out var fallbackUri))
        {
            fallbackPath = fallbackUri.PathAndQuery;
        }

        return new AppReadyPayload
        {
            Mode = "server",
            Path = fallbackPath,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
    }
}
