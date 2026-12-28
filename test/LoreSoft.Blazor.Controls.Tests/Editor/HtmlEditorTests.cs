using System.ComponentModel.DataAnnotations;

using LoreSoft.Blazor.Controls.Events;

using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace LoreSoft.Blazor.Controls.Tests.Editor;

public class HtmlEditorTests : BunitContext
{
    private readonly BunitJSModuleInterop _module;

    public HtmlEditorTests()
    {
        Services.AddBlazorControls();

        _module = JSInterop.SetupModule("./_content/LoreSoft.Blazor.Controls/js/editor.js");
        _module.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Renders_Default_Toolbar()
    {
        var cut = RenderEditor();

        var expected = HtmlEditorTool.Default
            .Where(t => t != HtmlEditorTool.Separator)
            .Select(t => t.Title);

        Assert.Equal(expected, cut.FindAll(".html-editor-button").Select(b => b.GetAttribute("title")));
        Assert.Equal(HtmlEditorTool.Default.Count(t => t == HtmlEditorTool.Separator), cut.FindAll(".html-editor-separator").Count);
    }

    [Fact]
    public void Renders_Custom_Toolbar()
    {
        var cut = RenderEditor(parameters => parameters
            .Add(p => p.Toolbar,
            [
                HtmlEditorTool.Link,
                new HtmlEditorTool("insertHTML", "Signature") { Value = "<p>Regards</p>" },
            ])
        );

        var buttons = cut.FindAll("button");
        Assert.Equal(2, buttons.Count);

        Assert.Equal("createLink", buttons[0].GetAttribute("data-command"));
        Assert.Equal("Link URL", buttons[0].GetAttribute("data-prompt"));
        Assert.NotNull(buttons[0].QuerySelector("i.html-editor-icon-link"));

        Assert.Equal("<p>Regards</p>", buttons[1].GetAttribute("data-value"));
        Assert.Equal("Signature", buttons[1].TextContent.Trim());
    }

    [Fact]
    public void Default_Toolbar_Includes_Alignment_And_Colors()
    {
        HtmlEditorTool[] expected =
        [
            HtmlEditorTool.AlignLeft, HtmlEditorTool.AlignCenter, HtmlEditorTool.AlignRight,
            HtmlEditorTool.TextColor, HtmlEditorTool.BackgroundColor
        ];

        Assert.All(expected, tool => Assert.Contains(tool, HtmlEditorTool.Default));
    }

    [Fact]
    public void Color_Tool_Opens_Palette()
    {
        var cut = RenderEditor(parameters => parameters
            .Add(p => p.Toolbar, [HtmlEditorTool.TextColor with { Colors = ["red", "#0000ff"] }])
        );

        // the button only opens the palette, the swatches run the command
        var button = cut.Find(".html-editor-button");
        var palette = cut.Find("[popover]");
        Assert.Equal(palette.Id, button.GetAttribute("popovertarget"));
        Assert.False(button.HasAttribute("data-command"));

        var swatches = cut.FindAll(".html-editor-swatch");
        Assert.Equal(["inherit", "red", "#0000ff"], swatches.Select(s => s.GetAttribute("data-value")));
        Assert.All(swatches, s => Assert.Equal("foreColor", s.GetAttribute("data-command")));
    }

    [Fact]
    public void Palette_Ids_Are_Unique()
    {
        var first = RenderEditor();
        var second = RenderEditor();

        var ids = first.FindAll("[popover]").Concat(second.FindAll("[popover]")).Select(p => p.Id).ToList();

        Assert.Equal(4, ids.Count);
        Assert.Equal(4, ids.Distinct().Count());
    }

    [Theory]
    [InlineData(true, "https://example.com")]
    [InlineData(false, null)]
    public async Task Prompt_Uses_Modal_Service(bool confirm, string? expected)
    {
        ModalReference? modal = null;

        // stands in for the modal container by answering the prompt immediately
        Func<ModalShow, ValueTask> handler = async message =>
        {
            modal = message.Modal;
            await modal.CloseAsync(confirm ? ModalResult.Success("https://example.com") : ModalResult.Cancel());
        };
        Services.GetRequiredService<EventBus>().Subscribe(handler);

        var cut = RenderEditor();
        var result = await cut.InvokeAsync(() => cut.Instance.OnPrompt("Link", "Link URL", "https://"));

        Assert.Equal(expected, result);
        Assert.NotNull(modal);
        Assert.Equal(typeof(PromptModal), modal.ComponentType);
        Assert.Equal("Link", modal.Parameters[nameof(PromptModal.Title)]);
        Assert.Equal("Link URL", modal.Parameters[nameof(PromptModal.Message)]);
        Assert.Equal("https://", modal.Parameters[nameof(PromptModal.DefaultValue)]);

        GC.KeepAlive(handler);
    }

    [Fact]
    public void Hides_Toolbar_When_Empty()
    {
        var cut = RenderEditor(parameters => parameters.Add(p => p.Toolbar, []));

        Assert.Empty(cut.FindAll(".html-editor-toolbar"));
    }

    [Fact]
    public void Default_Tools_Are_Initialized()
    {
        Assert.All(HtmlEditorTool.Default, Assert.NotNull);
    }

    [Fact]
    public void Change_Updates_Bound_Value_Without_Reloading_Editor()
    {
        string? value = "<p>one</p>";

        var cut = Render<HtmlEditor>(parameters => parameters.Bind(p => p.Value, value, v => value = v));
        cut.Find("textarea").Change("<p>two</p>");

        Assert.Equal("<p>two</p>", value);
        _module.VerifyInvoke("attach", 1);
        _module.VerifyNotInvoke("update");
    }

    [Fact]
    public void External_Value_Change_Reloads_Editor()
    {
        var cut = RenderEditor(parameters => parameters.Add(p => p.Value, "<p>one</p>"));
        cut.Render(parameters => parameters.Add(p => p.Value, "<p>two</p>"));

        Assert.Equal("<p>two</p>", cut.Find("textarea").GetAttribute("value"));
        _module.VerifyInvoke("update", 1);
    }

    [Fact]
    public void Value_Replaced_By_Parent_Reloads_Editor()
    {
        IRenderedComponent<HtmlEditor>? cut = null;
        cut = RenderEditor(parameters => parameters
            .Add(p => p.Value, "<p>one</p>")
            .Add(p => p.ValueChanged, (string? _) => cut!.Render(p => p.Add(c => c.Value, "<p>clean</p>")))
        );

        cut.Find("textarea").Change("<p>dirty</p>");

        cut.WaitForAssertion(() => Assert.Equal("<p>clean</p>", cut.Find("textarea").GetAttribute("value")));
        _module.VerifyInvoke("update", 1);
    }

    [Fact]
    public void Attributes_Are_Applied_To_Matching_Elements()
    {
        var cut = RenderEditor(parameters => parameters
            .AddUnmatched("id", "body")
            .AddUnmatched("name", "Post.Body")
            .AddUnmatched("class", "form-control")
            .AddUnmatched("style", "height: 300px")
            .AddUnmatched("placeholder", "Enter text")
            .AddUnmatched("aria-label", "Body")
        );

        var root = cut.Find(".html-editor");
        Assert.Contains("form-control", root.ClassList);
        Assert.Equal("height: 300px", root.GetAttribute("style"));

        var field = cut.Find("textarea");
        Assert.Equal("body", field.Id);
        Assert.Equal("Post.Body", field.GetAttribute("name"));
        Assert.Equal("html-editor-source", field.ClassName);
        Assert.False(field.HasAttribute("style"));

        var content = cut.Find("[role=textbox]");
        Assert.Equal("Enter text", content.GetAttribute("aria-placeholder"));
        Assert.Equal("Body", content.GetAttribute("aria-label"));
        Assert.Equal("html-editor-content", content.ClassName);
        Assert.False(content.HasAttribute("id"));
    }

    [Theory]
    [InlineData("disabled")]
    [InlineData("readonly")]
    public void Disabled_And_ReadOnly_Prevent_Editing(string attribute)
    {
        var cut = RenderEditor(parameters => parameters.AddUnmatched(attribute, true));

        Assert.Equal("false", cut.Find("[role=textbox]").GetAttribute("contenteditable"));
        Assert.True(cut.Find("textarea").HasAttribute(attribute));
        Assert.All(cut.FindAll(".html-editor-button"), b => Assert.True(b.HasAttribute("disabled")));
    }

    [Fact]
    public void Validates_In_Edit_Form()
    {
        var model = new Post { Body = "<p>one</p>" };

        var cut = Render<EditForm>(parameters => parameters
            .Add(p => p.Model, model)
            .Add(p => p.ChildContent, _ => builder =>
            {
                builder.OpenComponent<DataAnnotationsValidator>(0);
                builder.CloseComponent();
                builder.OpenComponent<HtmlEditor>(1);
                builder.AddComponentParameter(2, "Value", model.Body);
                builder.AddComponentParameter(3, "ValueChanged", Microsoft.AspNetCore.Components.EventCallback.Factory.Create<string?>(this, v => model.Body = v));
                builder.AddComponentParameter(4, "ValueExpression", (System.Linq.Expressions.Expression<Func<string?>>)(() => model.Body));
                builder.CloseComponent();
            })
        );

        cut.Find("textarea").Change("");
        cut.Find("form").Submit();

        Assert.Contains("invalid", cut.Find(".html-editor").ClassList);
        Assert.Equal("true", cut.Find("[role=textbox]").GetAttribute("aria-invalid"));

        cut.Find("textarea").Change("<p>two</p>");

        Assert.Equal("<p>two</p>", model.Body);
        Assert.Contains("valid", cut.Find(".html-editor").ClassList);
        Assert.False(cut.Find("[role=textbox]").HasAttribute("aria-invalid"));
    }

    [Fact]
    public async Task Dispose_Unsubscribes_From_Validation()
    {
        var model = new Post();
        var context = new EditContext(model);

        var cut = Render<HtmlEditor>(parameters => parameters
            .AddCascadingValue(context)
            .Add(p => p.ValueExpression, () => model.Body)
        );

        var renders = cut.RenderCount;
        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
        await cut.InvokeAsync(context.NotifyValidationStateChanged);

        Assert.Equal(renders, cut.RenderCount);
    }

    // the value expression is required by InputBase, @bind-Value normally provides it
    private IRenderedComponent<HtmlEditor> RenderEditor(Action<ComponentParameterCollectionBuilder<HtmlEditor>>? configure = null)
        => Render<HtmlEditor>(parameters =>
        {
            parameters.Add(p => p.ValueExpression, () => new Post().Body);
            configure?.Invoke(parameters);
        });

    private class Post
    {
        [Required]
        public string? Body { get; set; }
    }
}
