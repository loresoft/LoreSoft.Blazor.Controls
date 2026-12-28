using Microsoft.JSInterop;

namespace LoreSoft.Blazor.Controls.Tests.Breakpoint;

public class BreakpointProviderTests : BunitContext
{
    private readonly BunitJSModuleInterop _module;
    private readonly BunitJSModuleInterop _monitor;

    public BreakpointProviderTests()
    {
        _module = JSInterop.SetupModule("./_content/LoreSoft.Blazor.Controls/js/breakpoint.js");
        _monitor = _module.SetupModule(invocation => invocation.Identifier == "createMonitor");
        _monitor.SetupVoid("dispose").SetVoidResult();
    }

    [Fact]
    public void Creates_Monitor_With_Settings()
    {
        _monitor.Setup<string>("getCurrent").SetResult("tablet");
        var breakpoints = new Dictionary<string, int> { ["mobile"] = 0, ["tablet"] = 768 };

        var cut = Render<BreakpointProvider>(parameters => parameters
            .Add(p => p.Breakpoints, breakpoints)
            .Add(p => p.Debounce, 100)
        );

        var create = _module.VerifyInvoke("createMonitor");
        Assert.IsType<DotNetObjectReference<BreakpointProvider>>(create.Arguments[0]);
        Assert.Same(breakpoints, create.Arguments[1]);
        Assert.Equal(100, create.Arguments[2]);

        Assert.Equal("tablet", cut.Instance.Current);
    }

    [Fact]
    public async Task View_Follows_Breakpoint()
    {
        _monitor.Setup<string>("getCurrent").SetResult("xl");

        var cut = Render<BreakpointProvider>(parameters => parameters
            .AddChildContent<BreakpointView>(view => view
                .Add(p => p.ExtraSmall, "small")
                .Add(p => p.Large, "large")
            )
        );

        cut.WaitForAssertion(() => cut.MarkupMatches("large"));

        await cut.InvokeAsync(() => cut.Instance.OnBreakpointChanged(new() { Current = "sm", Previous = "xl", Width = 600 }));

        cut.WaitForAssertion(() => cut.MarkupMatches("small"));
    }

    [Fact]
    public async Task Dispose_Stops_Monitor()
    {
        _monitor.Setup<string>("getCurrent").SetResult("md");
        var provider = Render<BreakpointProvider>().Instance;

        await DisposeComponentsAsync();
        provider.OnBreakpointChanged(new() { Current = "xs" });

        _monitor.VerifyInvoke("dispose");
        Assert.Equal("md", provider.Current);
    }

    [Fact]
    public async Task Dispose_During_Initialization_Stops_Monitor()
    {
        var getCurrent = _monitor.Setup<string>("getCurrent");
        var cut = Render<BreakpointProvider>();

        await DisposeComponentsAsync();
        _monitor.VerifyNotInvoke("dispose");

        // the browser answers after the component is gone
        getCurrent.SetResult("md");

        cut.WaitForAssertion(() => _monitor.VerifyInvoke("dispose"));
    }

    [Fact]
    public async Task Ignores_Disconnected_Browser()
    {
        _monitor.Setup<string>("getCurrent").SetException(new JSDisconnectedException("disconnected"));
        _monitor.SetupVoid("dispose").SetException(new JSDisconnectedException("disconnected"));

        var provider = Render<BreakpointProvider>().Instance;
        await DisposeComponentsAsync();

        Assert.Empty(provider.Current);
    }
}
