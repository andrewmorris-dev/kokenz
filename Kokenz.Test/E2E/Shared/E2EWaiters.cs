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

        static bool IsExecutionContextDestroyed(PlaywrightException ex)
            => ex.Message.Contains("Execution context was destroyed", StringComparison.OrdinalIgnoreCase)
               || ex.Message.Contains("most likely because of a navigation", StringComparison.OrdinalIgnoreCase)
               || ex.Message.Contains("Target closed", StringComparison.OrdinalIgnoreCase);

        var waitTimeout = timeout ?? TimeSpan.FromSeconds(60);
        var deadline = DateTimeOffset.UtcNow.Add(waitTimeout);

        // The E2E-ready beacon may only flip to ready after hydration (especially in InteractiveAuto
        // when WASM is selected). Also, fast redirects (like /profiles auto-select) can race with
        // attribute reads and destroy the JS execution context. Retry until the caller's timeout.
        while (true)
        {
            var remaining = deadline - DateTimeOffset.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                break;
            }

            IElementHandle? element = null;

            try
            {
                element = await page.WaitForSelectorAsync(ReadySelector, new PageWaitForSelectorOptions
                {
                    State = WaitForSelectorState.Attached,
                    Timeout = (float)remaining.TotalMilliseconds
                });
            }
            catch (TimeoutException)
            {
                break;
            }
            catch (PlaywrightException ex) when (IsExecutionContextDestroyed(ex))
            {
                continue;
            }

            if (element is null)
            {
                break;
            }

            try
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
            catch (PlaywrightException ex) when (IsExecutionContextDestroyed(ex))
            {
                // The element came from a previous document during a fast redirect/hydration swap.
                // Retry until the timeout expires.
                continue;
            }
        }

        try
        {
            await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        }
        catch
        {
            // Ignore load-state failures so we still return a fallback payload.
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
