using Bunit;
using Kokenz.Test.Helpers;
using Kokenz.Web.Client.Components.Base;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Kokenz.Test.WebClient;

public class ScrollParallaxTests : BunitContext
{
    [Fact]
    public void ImportsModuleAndEnablesParallax()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<int>("enableParallax", _ => true).SetResult(1);
        module.SetupVoid("disableParallax", _ => true).SetVoidResult();

        var cut = Render<ScrollParallax>();

        cut.Instance.ShouldNotBeNull();

        module.Invocations.ShouldContain(invocation => invocation.Identifier == "enableParallax");
    }

    [Fact]
    public async Task ResetsSubscriptionWhenRequested()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<int>("enableParallax", _ => true).SetResult(1);
        module.SetupVoid("disableParallax", _ => true).SetVoidResult();

        var cut = Render<ScrollParallax>();

        cut.Instance.ShouldNotBeNull();

        cut.WaitForAssertion(() =>
            module.Invocations.Count(invocation => invocation.Identifier == "enableParallax").ShouldBe(1));

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        module.Invocations.Count(invocation => invocation.Identifier == "disableParallax").ShouldBe(1);
        module.Invocations.Count(invocation => invocation.Identifier == "enableParallax").ShouldBe(2);
    }

    [Fact]
    public void HandlesInvalidOperationDuringInit()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new InvalidOperationException("No JS yet.")));

        var cut = Render<ScrollParallax>();

        cut.Instance.ShouldNotBeNull();
    }

    [Fact]
    public void HandlesJsDisconnectedDuringInit()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new JSDisconnectedException("Gone")));

        var cut = Render<ScrollParallax>();

        cut.Instance.ShouldNotBeNull();
    }

    [Fact]
    public async Task NavigationAndResetNoopWhenJsUnavailable()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new InvalidOperationException("No JS yet.")));

        var cut = Render<ScrollParallax>();

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/new-location");

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        cut.Instance.ShouldNotBeNull();
    }

    [Fact]
    public void ResetsOnNavigation()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<int>("enableParallax", _ => true).SetResult(1);
        module.SetupVoid("disableParallax", _ => true).SetVoidResult();

        var cut = Render<ScrollParallax>();

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/new-location");

        cut.WaitForAssertion(() =>
            module.Invocations.Count(invocation => invocation.Identifier == "enableParallax").ShouldBe(2));
    }

    [Fact]
    public async Task HandlesJsDisconnectedDuringReset()
    {
        var module = new StubJsModule();
        module.SetResult("enableParallax", 1);
        module.SetException("disableParallax", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollParallax>();

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        module.CallCount("disableParallax").ShouldBe(1);
        module.CallCount("enableParallax").ShouldBe(2);
    }

    [Fact]
    public void HandlesJsDisconnectedDuringEnable()
    {
        var module = new StubJsModule();
        module.SetException("enableParallax", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollParallax>();

        cut.Instance.ShouldNotBeNull();
        module.CallCount("enableParallax").ShouldBe(1);
    }

    [Fact]
    public async Task HandlesObjectDisposedDuringReset()
    {
        var module = new StubJsModule();
        module.SetResult("enableParallax", 1);
        module.SetException("disableParallax", new ObjectDisposedException("module"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollParallax>();

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        module.CallCount("disableParallax").ShouldBe(1);
        module.CallCount("enableParallax").ShouldBe(1);
    }

    [Fact]
    public void HandlesObjectDisposedDuringEnable()
    {
        var module = new StubJsModule();
        module.SetException("enableParallax", new ObjectDisposedException("module"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollParallax>();

        cut.Instance.ShouldNotBeNull();
        module.CallCount("enableParallax").ShouldBe(1);
    }

    [Fact]
    public async Task HandlesObjectDisposedDuringDispose()
    {
        var module = new StubJsModule();
        module.SetResult("enableParallax", 1);
        module.SetDisposeException(new ObjectDisposedException("module"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollParallax>();

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync());

        module.CallCount("enableParallax").ShouldBe(1);
    }

    [Fact]
    public async Task HandlesJsDisconnectedDuringDispose()
    {
        var module = new StubJsModule();
        module.SetResult("enableParallax", 1);
        module.SetException("disableParallax", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollParallax>();

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync());

        module.CallCount("disableParallax").ShouldBe(1);
    }
}
