using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LoreSoft.Blazor.Controls.Tests.Modals;

public class ModalDialogTests : BunitContext
{
    private readonly BunitJSModuleInterop _module;
    private readonly ModalService _modalService;

    public ModalDialogTests()
    {
        Services.AddBlazorControls();

        _module = JSInterop.SetupModule("./_content/LoreSoft.Blazor.Controls/js/dialog.js");
        _module.Mode = JSRuntimeMode.Loose;

        _modalService = Services.GetRequiredService<ModalService>();
    }

    [Fact]
    public async Task Opens_Dialog_Element_Once()
    {
        var cut = Render<ModalContainer>();

        await ShowAsync(cut);
        cut.FindComponent<ModalDialog>().Render();

        var open = _module.VerifyInvoke("open");
        Assert.NotNull(Assert.IsType<ElementReference>(open.Arguments[0]).Id);
        Assert.IsType<DotNetObjectReference<ModalDialog>>(open.Arguments[1]);
    }

    [Fact]
    public async Task Closing_Modal_Closes_Only_Its_Dialog()
    {
        var cut = Render<ModalContainer>();

        var first = await ShowAsync(cut);
        await ShowAsync(cut);

        await cut.InvokeAsync(() => first.CloseAsync(ModalResult.Success()));

        var opened = _module.Invocations["open"][0];
        var closed = _module.VerifyInvoke("close");

        Assert.Equal(
            Assert.IsType<ElementReference>(opened.Arguments[0]).Id,
            Assert.IsType<ElementReference>(closed.Arguments[0]).Id);
        Assert.Equal("--closed--", closed.Arguments[1]);
    }

    [Fact]
    public async Task User_Close_Cancels_Modal()
    {
        var cut = Render<ModalContainer>();
        var modal = await ShowAsync(cut);

        var dialog = cut.FindComponent<ModalDialog>();
        await cut.InvokeAsync(() => dialog.Instance.OnDialogClosed(string.Empty));

        var result = await modal.Result;
        Assert.True(result.Cancelled);
    }

    [Fact]
    public async Task Ignores_Disconnected_Browser()
    {
        _module.SetupVoid("open", _ => true).SetException(new JSDisconnectedException("disconnected"));
        _module.SetupVoid("close", _ => true).SetException(new JSDisconnectedException("disconnected"));

        var cut = Render<ModalContainer>();
        var modal = await ShowAsync(cut);
        var dialog = cut.FindComponent<ModalDialog>().Instance;

        await cut.InvokeAsync(() => modal.CloseAsync(ModalResult.Success()));

        await dialog.DisposeAsync();
        await dialog.DisposeAsync();

        Assert.False((await modal.Result).Cancelled);
    }

    private async Task<IModalReference> ShowAsync(IRenderedComponent<ModalContainer> cut)
    {
        IModalReference? modal = null;
        await cut.InvokeAsync(async () => modal = await _modalService.Show<EmptyModal>());

        return modal!;
    }

    private sealed class EmptyModal : ModalComponentBase;
}
