using Bunit;
using Kokenz.Test.Helpers;
using Kokenz.Web.Client.Components.Base;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Kokenz.Test.WebClient;

public class ScrollRevealTests : BunitContext
{
    [Fact]
    public void ImportsModuleAndEnablesScrollReveal()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<int>("enableScrollReveal", _ => true).SetResult(1);
        module.SetupVoid("markHydrated", _ => true).SetVoidResult();

        var cut = Render<ScrollReveal>();

        cut.Instance.ShouldNotBeNull();

        module.Invocations.ShouldContain(invocation => invocation.Identifier == "enableScrollReveal");
        module.Invocations.ShouldContain(invocation => invocation.Identifier == "markHydrated");
    }

    [Fact]
    public async Task ResetsObserverWhenRequested()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<int>("enableScrollReveal", _ => true).SetResult(1);
        module.SetupVoid("markHydrated", _ => true).SetVoidResult();
        module.SetupVoid("unobserveVisibility", _ => true).SetVoidResult();

        var cut = Render<ScrollReveal>();

        cut.Instance.ShouldNotBeNull();

        cut.WaitForAssertion(() =>
            module.Invocations.Count(invocation => invocation.Identifier == "enableScrollReveal").ShouldBe(1));

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        module.Invocations.Count(invocation => invocation.Identifier == "unobserveVisibility").ShouldBe(1);
        module.Invocations.Count(invocation => invocation.Identifier == "enableScrollReveal").ShouldBe(2);
    }

    [Fact]
    public void HandlesInvalidOperationDuringInit()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new InvalidOperationException("No JS yet.")));

        var cut = Render<ScrollReveal>();

        cut.Instance.ShouldNotBeNull();
    }

    [Fact]
    public void HandlesJsDisconnectedDuringInit()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new JSDisconnectedException("Gone")));

        var cut = Render<ScrollReveal>();

        cut.Instance.ShouldNotBeNull();
    }

    [Fact]
    public async Task NavigationAndResetNoopWhenJsUnavailable()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new InvalidOperationException("No JS yet.")));

        var cut = Render<ScrollReveal>();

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
        module.Setup<int>("enableScrollReveal", _ => true).SetResult(1);
        module.SetupVoid("markHydrated", _ => true).SetVoidResult();
        module.SetupVoid("unobserveVisibility", _ => true).SetVoidResult();

        var cut = Render<ScrollReveal>();

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/new-location");

        cut.WaitForAssertion(() =>
            module.Invocations.Count(invocation => invocation.Identifier == "enableScrollReveal").ShouldBe(2));
    }

    [Fact]
    public async Task HandlesJsDisconnectedDuringReset()
    {
        var module = new StubJsModule();
        module.SetResult("enableScrollReveal", 1);
        module.SetException("unobserveVisibility", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollReveal>();

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        module.CallCount("unobserveVisibility").ShouldBe(1);
        module.CallCount("enableScrollReveal").ShouldBe(2);
    }

    [Fact]
    public void HandlesJsDisconnectedDuringEnable()
    {
        var module = new StubJsModule();
        module.SetException("enableScrollReveal", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollReveal>();

        cut.Instance.ShouldNotBeNull();
        module.CallCount("enableScrollReveal").ShouldBe(1);
    }

    [Fact]
    public async Task HandlesObjectDisposedDuringReset()
    {
        var module = new StubJsModule();
        module.SetResult("enableScrollReveal", 1);
        module.SetException("unobserveVisibility", new ObjectDisposedException("module"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollReveal>();

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        module.CallCount("unobserveVisibility").ShouldBe(1);
        module.CallCount("enableScrollReveal").ShouldBe(1);
    }

    [Fact]
    public void HandlesObjectDisposedDuringEnable()
    {
        var module = new StubJsModule();
        module.SetException("enableScrollReveal", new ObjectDisposedException("module"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollReveal>();

        cut.Instance.ShouldNotBeNull();
        module.CallCount("enableScrollReveal").ShouldBe(1);
    }

    [Fact]
    public async Task HandlesObjectDisposedDuringDispose()
    {
        var module = new StubJsModule();
        module.SetResult("enableScrollReveal", 1);
        module.SetDisposeException(new ObjectDisposedException("module"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollReveal>();

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync());

        module.CallCount("enableScrollReveal").ShouldBe(1);
    }

    [Fact]
    public async Task HandlesJsDisconnectedDuringDispose()
    {
        var module = new StubJsModule();
        module.SetResult("enableScrollReveal", 1);
        module.SetException("unobserveVisibility", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<ScrollReveal>();

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync());

        module.CallCount("unobserveVisibility").ShouldBe(1);
    }
}
