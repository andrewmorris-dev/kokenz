using Bunit;
using Kokenz.Test.Helpers;
using Kokenz.Web.Client.Components.Base;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Kokenz.Test.WebClient;

public class CounterItemTests : BunitContext
{
    [Fact]
    public void SkipsInteropWhenValueIsNotNumeric()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "n/a")
            .Add(p => p.Label, "Trips"));

        cut.Find("h2").TextContent.Trim().ShouldBe("n/a");
        cut.Find("span").TextContent.Trim().ShouldBe("Trips");
    }

    [Fact]
    public void RendersValueWhenPrefersReducedMotion()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<bool>("prefersReducedMotion", _ => true).SetResult(true);

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "10")
            .Add(p => p.DataTo, "10")
            .Add(p => p.Label, "Trips"));

        cut.Find("h2").TextContent.Trim().ShouldBe("10");
        cut.Find("span").TextContent.Trim().ShouldBe("Trips");

        module.Invocations.ShouldNotContain(invocation => invocation.Identifier == "isElementVisible");
        module.Invocations.ShouldNotContain(invocation => invocation.Identifier == "observeVisibility");
    }

    [Fact]
    public async Task RendersZeroValueWhenNotVisible()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<bool>("prefersReducedMotion", _ => true).SetResult(false);
        module.Setup<bool>("isElementVisible", _ => true).SetResult(false);
        module.Setup<int>("observeVisibility", _ => true).SetResult(1);

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "10")
            .Add(p => p.DataTo, "10")
            .Add(p => p.Label, "Trips"));

        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.Trim().ShouldBe("0"));
        cut.Find("span").TextContent.Trim().ShouldBe("Trips");

        module.Invocations.ShouldContain(invocation => invocation.Identifier == "observeVisibility");
    }

    [Fact]
    public void StartsHiddenWhenVisibleAndAnimateOnInit()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<bool>("prefersReducedMotion", _ => true).SetResult(false);
        module.Setup<bool>("isElementVisible", _ => true).SetResult(true);
        module.Setup<int>("observeVisibility", _ => true).SetResult(1);

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "10")
            .Add(p => p.DataTo, "10")
            .Add(p => p.Label, "Trips")
            .Add(p => p.AnimateIfVisibleOnInit, true));

        cut.WaitForAssertion(() => cut.Find("h2").TextContent.Trim().ShouldBe("0"));
    }

    [Fact]
    public async Task AnimatesToDecimalTargetWhenVisible()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<bool>("prefersReducedMotion", _ => true).SetResult(false);
        module.Setup<bool>("isElementVisible", _ => true).SetResult(false);
        module.Setup<int>("observeVisibility", _ => true).SetResult(1);
        module.SetupVoid("unobserveVisibility", _ => true).SetVoidResult();

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "0")
            .Add(p => p.DataTo, "1,200.5")
            .Add(p => p.Label, "Trips"));

        cut.Instance.AnimationDurationMs = 0;
        cut.Instance.AnimationSteps = 1;

        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.Trim().ShouldBe("0.0"));

        await cut.InvokeAsync(() => cut.Instance.HandleVisible(null));

        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.Trim().ShouldBe("1200.5"));
    }

    [Fact]
    public void RendersValueWhenVisibleAndNoAnimateOnInit()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<bool>("prefersReducedMotion", _ => true).SetResult(false);
        module.Setup<bool>("isElementVisible", _ => true).SetResult(true);
        module.Setup<int>("observeVisibility", _ => true).SetResult(1);
        module.SetupVoid("unobserveVisibility", _ => true).SetVoidResult();

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "10")
            .Add(p => p.DataTo, "10")
            .Add(p => p.Label, "Trips")
            .Add(p => p.AnimateIfVisibleOnInit, false));

        cut.Find("h2").TextContent.Trim().ShouldBe("10");
    }

    [Fact]
    public async Task AnimatesIntegerTargetWhenVisible()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<bool>("prefersReducedMotion", _ => true).SetResult(false);
        module.Setup<bool>("isElementVisible", _ => true).SetResult(false);
        module.Setup<int>("observeVisibility", _ => true).SetResult(1);
        module.SetupVoid("unobserveVisibility", _ => true).SetVoidResult();

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "10")
            .Add(p => p.DataTo, "10")
            .Add(p => p.Label, "Trips"));

        cut.Instance.AnimationDurationMs = 0;
        cut.Instance.AnimationSteps = 2;

        await cut.WaitForAssertionAsync(() =>
            module.Invocations.ShouldContain(invocation => invocation.Identifier == "observeVisibility"));

        await cut.InvokeAsync(() => cut.Instance.HandleVisible(null));

        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.Trim().ShouldBe("10"));
    }

    [Fact]
    public void HandlesInvalidOperationDuringInit()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new InvalidOperationException("No JS yet.")));

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "10")
            .Add(p => p.Label, "Trips"));

        cut.Find("h2").TextContent.Trim().ShouldBe("10");
    }

    [Fact]
    public void HandlesJsDisconnectedDuringInit()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new JSDisconnectedException("Gone")));

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "10")
            .Add(p => p.Label, "Trips"));

        cut.Find("h2").TextContent.Trim().ShouldBe("10");
    }

    [Fact]
    public async Task HandleVisibleReturnsWhenAlreadyAnimating()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<bool>("prefersReducedMotion", _ => true).SetResult(false);
        module.Setup<bool>("isElementVisible", _ => true).SetResult(true);
        module.Setup<int>("observeVisibility", _ => true).SetResult(1);

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "10")
            .Add(p => p.Label, "Trips"));

        cut.Find("h2").TextContent.Trim().ShouldBe("10");

        await cut.InvokeAsync(() => cut.Instance.HandleVisible(null));

        cut.Find("h2").TextContent.Trim().ShouldBe("10");
    }

    [Fact]
    public async Task HandleVisibleFallsBackWhenTargetInvalid()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "5")
            .Add(p => p.DataTo, "not-a-number")
            .Add(p => p.Label, "Trips"));

        await cut.InvokeAsync(() => cut.Instance.HandleVisible(null));

        cut.Find("h2").TextContent.Trim().ShouldBe("5");
    }

    [Fact]
    public async Task HandleVisibleFallsBackWhenValueWhitespace()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "")
            .Add(p => p.Label, "Trips"));

        await cut.InvokeAsync(() => cut.Instance.HandleVisible(null));

        cut.Find("h2").TextContent.ShouldBeEmpty();
    }

    [Fact]
    public async Task AnimateCounterCancelsPreviousTokenSource()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new InvalidOperationException("No JS yet.")));

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "0")
            .Add(p => p.DataTo, "10")
            .Add(p => p.Label, "Trips"));

        cut.Instance.AnimationDurationMs = 0;
        cut.Instance.AnimationSteps = 1;

        var ctsField = typeof(CounterItem).GetField("_animationCts", BindingFlags.NonPublic | BindingFlags.Instance)!;
        ctsField.SetValue(cut.Instance, new CancellationTokenSource());

        var method = typeof(CounterItem).GetMethod("AnimateCounterAsync", BindingFlags.NonPublic | BindingFlags.Instance)!;
        await cut.InvokeAsync(() => (Task)method.Invoke(cut.Instance, null)!);

        await cut.WaitForAssertionAsync(() => cut.Find("h2").TextContent.Trim().ShouldBe("10"));
    }

    [Fact]
    public async Task AnimateCounterHandlesCancellation()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new InvalidOperationException("No JS yet.")));

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "0")
            .Add(p => p.DataTo, "10")
            .Add(p => p.Label, "Trips"));

        cut.Instance.AnimationDurationMs = 200;
        cut.Instance.AnimationSteps = 2;

        var ctsField = typeof(CounterItem).GetField("_animationCts", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var method = typeof(CounterItem).GetMethod("AnimateCounterAsync", BindingFlags.NonPublic | BindingFlags.Instance)!;

        var animationTask = cut.InvokeAsync(() => (Task)method.Invoke(cut.Instance, null)!);

        CancellationTokenSource cts;
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        try
        {
            while (true)
            {
                if (ctsField.GetValue(cut.Instance) is CancellationTokenSource current)
                {
                    cts = current;
                    break;
                }
                await Task.Delay(5, timeoutCts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException("Failed to retrieve CancellationTokenSource from CounterItem instance after animation started.");
        }

        await cts.CancelAsync();

        await animationTask;

        cts.IsCancellationRequested.ShouldBeTrue();
    }

    [Fact]
    public async Task HandlesJsDisconnectedDuringDispose()
    {
        var module = new StubJsModule();
        module.SetResult("prefersReducedMotion", false);
        module.SetResult("isElementVisible", false);
        module.SetResult("observeVisibility", 1);
        module.SetException("unobserveVisibility", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<CounterItem>(parameters => parameters
            .Add(p => p.Value, "10")
            .Add(p => p.DataTo, "10")
            .Add(p => p.Label, "Trips"));

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync());

        module.CallCount("unobserveVisibility").ShouldBe(1);
    }
}
