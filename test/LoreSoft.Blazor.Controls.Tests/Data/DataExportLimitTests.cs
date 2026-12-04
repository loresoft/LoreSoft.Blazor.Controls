using LoreSoft.Blazor.Controls.Events;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LoreSoft.Blazor.Controls.Tests.Data;

public class DataExportLimitTests : BunitContext
{
    private const int TotalItems = 2500;

    private readonly List<DataRequest> _requests = [];
    private readonly List<ModalShow> _modals = [];
    private readonly Func<ModalShow, ValueTask> _modalHandler;
    private bool _confirmModal;
    private int _enumerated;

    public DataExportLimitTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddBlazorControls();

        // stands in for the modal container by answering confirm dialogs immediately
        _modalHandler = async message =>
        {
            _modals.Add(message);
            await message.Modal.CloseAsync(_confirmModal ? ModalResult.Success() : ModalResult.Cancel());
        };
        Services.GetRequiredService<EventBus>().Subscribe(_modalHandler);
    }

    [Fact]
    public async Task DataGrid_ExportAsync_DefaultLimit_RequestsFirstPageOfLimit()
    {
        var grid = RenderGrid();
        _requests.Clear();

        await grid.InvokeAsync(() => grid.Instance.ExportAsync("test.csv"));

        var request = Assert.Single(_requests);
        Assert.Equal(1, request.Page);
        Assert.Equal(1000, request.PageSize);
        Assert.Null(request.ContinuationToken);
        Assert.Equal(1000, _enumerated);
    }

    [Fact]
    public async Task DataGrid_ExportAsync_CustomLimit_TruncatesWhenProviderIgnoresPaging()
    {
        var grid = RenderGrid();
        _requests.Clear();

        await grid.InvokeAsync(() => grid.Instance.ExportAsync("test.csv", exportLimit: 50));

        var request = Assert.Single(_requests);
        Assert.Equal(50, request.PageSize);
        Assert.Equal(50, _enumerated);
    }

    [Fact]
    public async Task DataGrid_ExportAsync_ZeroLimit_ExportsAll()
    {
        var grid = RenderGrid();
        _requests.Clear();

        await grid.InvokeAsync(() => grid.Instance.ExportAsync("test.csv", exportLimit: 0));

        var request = Assert.Single(_requests);
        Assert.Equal(0, request.Page);
        Assert.Equal(0, request.PageSize);
        Assert.Equal(TotalItems, _enumerated);
    }

    [Fact]
    public async Task DataList_ExportAsync_DefaultLimit_RequestsFirstPageOfLimit()
    {
        var list = RenderList();
        _requests.Clear();

        await list.InvokeAsync(() => list.Instance.ExportAsync("test.csv"));

        var request = Assert.Single(_requests);
        Assert.Equal(1, request.Page);
        Assert.Equal(1000, request.PageSize);
        Assert.Equal(1000, _enumerated);
    }

    [Fact]
    public async Task DataGridToolbar_Export_WhenTotalExceedsLimit_AndNotConfirmed_DoesNotExport()
    {
        var grid = RenderGrid().Instance;
        _confirmModal = false;

        var toolbar = Render<DataGridToolbar<ExportItem>>(p => p
            .Add(t => t.DataGrid, grid)
            .Add(t => t.ExportLimit, 100));

        _requests.Clear();
        await toolbar.Find("button[name=export-button]").ClickAsync(new());

        var modal = Assert.Single(_modals);
        Assert.Equal(typeof(ConfirmModal), modal.Modal.ComponentType);
        Assert.Equal(ModalVariant.Warning, modal.Modal.Parameters[nameof(ModalComponentBase.Variant)]);
        Assert.Empty(_requests);
    }

    [Fact]
    public async Task DataGridToolbar_Export_WhenTotalExceedsLimit_AndConfirmed_ExportsLimit()
    {
        var grid = RenderGrid().Instance;
        _confirmModal = true;

        var toolbar = Render<DataGridToolbar<ExportItem>>(p => p
            .Add(t => t.DataGrid, grid)
            .Add(t => t.ExportLimit, 100));

        _requests.Clear();
        await toolbar.Find("button[name=export-button]").ClickAsync(new());

        Assert.Single(_modals);
        var request = Assert.Single(_requests);
        Assert.Equal(100, request.PageSize);
    }

    [Fact]
    public async Task DataGridToolbar_Export_WhenTotalWithinLimit_DoesNotWarn()
    {
        var grid = RenderGrid().Instance;

        var toolbar = Render<DataGridToolbar<ExportItem>>(p => p
            .Add(t => t.DataGrid, grid)
            .Add(t => t.ExportLimit, TotalItems));

        _requests.Clear();
        await toolbar.Find("button[name=export-button]").ClickAsync(new());

        Assert.Empty(_modals);
        var request = Assert.Single(_requests);
        Assert.Equal(TotalItems, request.PageSize);
    }

    [Fact]
    public async Task DataListToolbar_Export_WhenTotalExceedsLimit_AndNotConfirmed_DoesNotExport()
    {
        var list = RenderList().Instance;
        _confirmModal = false;

        var toolbar = Render<DataListToolbar<ExportItem>>(p => p
            .Add(t => t.DataList, list));

        _requests.Clear();
        await toolbar.Find("button[name=export-button]").ClickAsync(new());

        Assert.Single(_modals);
        Assert.Empty(_requests);
    }

    private IRenderedComponent<DataGrid<ExportItem>> RenderGrid()
    {
        RenderFragment columns = builder =>
        {
            builder.OpenComponent<DataColumn<ExportItem>>(0);
            builder.AddAttribute(1, nameof(DataColumn<ExportItem>.Property), (System.Linq.Expressions.Expression<Func<ExportItem, object>>)(i => i.Name));
            builder.CloseComponent();
        };

        var cut = Render<DataGrid<ExportItem>>(p => p
            .Add(g => g.DataProvider, Provider)
            .Add(g => g.DataColumns, columns));

        cut.WaitForAssertion(() => Assert.Equal(TotalItems, cut.Instance.Pager.Total));

        return cut;
    }

    private IRenderedComponent<DataList<ExportItem>> RenderList()
    {
        RenderFragment fields = builder =>
        {
            builder.OpenComponent<DataField<ExportItem>>(0);
            builder.AddAttribute(1, nameof(DataField<ExportItem>.Property), (System.Linq.Expressions.Expression<Func<ExportItem, object>>)(i => i.Name));
            builder.CloseComponent();
        };

        var cut = Render<DataList<ExportItem>>(p => p
            .Add(l => l.DataProvider, Provider)
            .Add(l => l.DataFields, fields)
            .Add(l => l.RowTemplate, item => builder => builder.AddContent(0, item.Name)));

        cut.WaitForAssertion(() => Assert.Equal(TotalItems, cut.Instance.Pager.Total));

        return cut;
    }

    // simulates a provider that ignores paging so the component must enforce the limit itself
    private ValueTask<DataResult<ExportItem>> Provider(DataRequest request)
    {
        _requests.Add(request);
        _enumerated = 0;

        return ValueTask.FromResult(new DataResult<ExportItem>(Items(), TotalItems));
    }

    private IEnumerable<ExportItem> Items()
    {
        for (var i = 0; i < TotalItems; i++)
        {
            _enumerated++;
            yield return new ExportItem { Name = $"Item {i}" };
        }
    }

    public class ExportItem
    {
        public string Name { get; set; } = string.Empty;
    }
}
