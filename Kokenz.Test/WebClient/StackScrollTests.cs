using Bunit;
using Kokenz.Test.Helpers;
using Kokenz.Web.Client.Components.Base;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Kokenz.Test.WebClient;

public class StackScrollTests : BunitContext
{
    [Fact]
    public void ImportsModuleAndEnablesStackScroll()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<int>("enableStackScroll", _ => true).SetResult(1);
        module.SetupVoid("disableStackScroll", _ => true).SetVoidResult();

        var cut = Render<StackScroll>();

        cut.Instance.ShouldNotBeNull();

        module.Invocations.ShouldContain(invocation => invocation.Identifier == "enableStackScroll");
    }

    [Fact]
    public async Task ResetsSubscriptionWhenRequested()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<int>("enableStackScroll", _ => true).SetResult(1);
        module.SetupVoid("disableStackScroll", _ => true).SetVoidResult();

        var cut = Render<StackScroll>();

        cut.Instance.ShouldNotBeNull();

        cut.WaitForAssertion(() =>
            module.Invocations.Count(invocation => invocation.Identifier == "enableStackScroll").ShouldBe(1));

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        module.Invocations.Count(invocation => invocation.Identifier == "disableStackScroll").ShouldBe(1);
        module.Invocations.Count(invocation => invocation.Identifier == "enableStackScroll").ShouldBe(2);
    }

    [Fact]
    public void HandlesInvalidOperationDuringInit()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new InvalidOperationException("No JS yet.")));

        var cut = Render<StackScroll>();

        cut.Instance.ShouldNotBeNull();
    }

    [Fact]
    public void HandlesJsDisconnectedDuringInit()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new JSDisconnectedException("Gone")));

        var cut = Render<StackScroll>();

        cut.Instance.ShouldNotBeNull();
    }

    [Fact]
    public async Task NavigationAndResetNoopWhenJsUnavailable()
    {
        Services.AddSingleton<IJSRuntime>(new ThrowingJsRuntime(new InvalidOperationException("No JS yet.")));

        var cut = Render<StackScroll>();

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
        module.Setup<int>("enableStackScroll", _ => true).SetResult(1);
        module.SetupVoid("disableStackScroll", _ => true).SetVoidResult();

        var cut = Render<StackScroll>();

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/new-location");

        cut.WaitForAssertion(() =>
            module.Invocations.Count(invocation => invocation.Identifier == "enableStackScroll").ShouldBe(2));
    }

    [Fact]
    public async Task HandlesJsDisconnectedDuringReset()
    {
        var module = new StubJsModule();
        module.SetResult("enableStackScroll", 1);
        module.SetException("disableStackScroll", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<StackScroll>();

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        module.CallCount("disableStackScroll").ShouldBe(1);
        module.CallCount("enableStackScroll").ShouldBe(2);
    }

    [Fact]
    public void HandlesJsDisconnectedDuringEnable()
    {
        var module = new StubJsModule();
        module.SetException("enableStackScroll", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<StackScroll>();

        cut.Instance.ShouldNotBeNull();
        module.CallCount("enableStackScroll").ShouldBe(1);
    }

    [Fact]
    public async Task HandlesObjectDisposedDuringReset()
    {
        var module = new StubJsModule();
        module.SetResult("enableStackScroll", 1);
        module.SetException("disableStackScroll", new ObjectDisposedException("module"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<StackScroll>();

        await cut.InvokeAsync(() => cut.Instance.ResetForTestAsync());

        module.CallCount("disableStackScroll").ShouldBe(1);
        module.CallCount("enableStackScroll").ShouldBe(1);
    }

    [Fact]
    public void HandlesObjectDisposedDuringEnable()
    {
        var module = new StubJsModule();
        module.SetException("enableStackScroll", new ObjectDisposedException("module"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<StackScroll>();

        cut.Instance.ShouldNotBeNull();
        module.CallCount("enableStackScroll").ShouldBe(1);
    }

    [Fact]
    public async Task HandlesObjectDisposedDuringDispose()
    {
        var module = new StubJsModule();
        module.SetResult("enableStackScroll", 1);
        module.SetDisposeException(new ObjectDisposedException("module"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<StackScroll>();

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync());

        module.CallCount("enableStackScroll").ShouldBe(1);
    }

    [Fact]
    public async Task HandlesJsDisconnectedDuringDispose()
    {
        var module = new StubJsModule();
        module.SetResult("enableStackScroll", 1);
        module.SetException("disableStackScroll", new JSDisconnectedException("Gone"));
        Services.AddSingleton<IJSRuntime>(new StubJsRuntime(module));

        var cut = Render<StackScroll>();

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync());

        module.CallCount("disableStackScroll").ShouldBe(1);
    }
}
