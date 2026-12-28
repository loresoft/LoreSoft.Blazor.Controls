#pragma warning disable IDE0130 // Namespace does not match folder structure

using System.Diagnostics.CodeAnalysis;

using LoreSoft.Blazor.Controls.Utilities;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace LoreSoft.Blazor.Controls;

/// <summary>
/// A lightweight HTML editor with a configurable toolbar. Binds, validates and posts like <see cref="InputText"/>.
/// </summary>
/// <remarks>
/// <para>
/// The bound value is updated when the editor loses focus, the same as <see cref="InputText"/>.
/// </para>
/// <para>
/// The editor removes scripts from the HTML it displays, but the value comes from the browser and can't be trusted.
/// Sanitize it on the server before rendering it as markup.
/// </para>
/// <para>
/// Tools that prompt for a value, like <see cref="HtmlEditorTool.Link"/>, use the <see cref="Controls.ModalService"/> and need
/// a <see cref="ModalContainer"/> in the application.
/// </para>
/// </remarks>
public partial class HtmlEditor : InputBase<string?>, IAsyncDisposable
{
    private const string ModulePath = "./_content/LoreSoft.Blazor.Controls/js/editor.js";

    // attributes that belong to the form field, everything else applies to the editable content
    private static readonly HashSet<string> _fieldAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        "id", "name", "form", "required", "maxlength", "autofocus"
    };

    private readonly string _paletteId = Identifier.Sequential("html-editor-palette");

    private JavaScriptModule? _module;
    private DotNetObjectReference<HtmlEditor>? _instance;
    private ElementReference _root;
    private string? _editorValue;

    /// <summary>
    /// Gets or sets the JavaScript runtime for interop operations.
    /// </summary>
    [Inject]
    protected IJSRuntime JavaScript { get; set; } = null!;

    /// <summary>
    /// Gets or sets the modal service used to prompt for link and image URLs.
    /// </summary>
    [Inject]
    protected ModalService ModalService { get; set; } = null!;

    /// <summary>
    /// Gets or sets the toolbar buttons, in display order. Default is <see cref="HtmlEditorTool.Default"/>.
    /// Set to an empty list to hide the toolbar.
    /// </summary>
    [Parameter]
    public IReadOnlyList<HtmlEditorTool>? Toolbar { get; set; } = HtmlEditorTool.Default;

    /// <summary>
    /// Gets or sets the text shown when the editor is empty.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the editor is disabled.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the editor is read-only.
    /// </summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>
    /// Gets or sets the reference to the editable element. May be <see langword="null"/> if accessed before the component is rendered.
    /// </summary>
    [DisallowNull]
    public ElementReference? Element { get; protected set; }

    /// <summary>
    /// Gets the CSS class for the editor container, including the validation state.
    /// </summary>
    protected string? ClassName => CssBuilder.Pool.Use(builder => builder
        .AddClass("html-editor")
        .AddClass("html-editor-disabled", Disabled)
        .AddClass(CssClass)
        .ToString()
    );

    /// <summary>
    /// Gets the inline style for the editor container.
    /// </summary>
    protected string? StyleValue
        => AdditionalAttributes?.TryGetValue("style", out var style) == true ? style?.ToString() : null;

    // evaluated on every render because InputBase changes AdditionalAttributes when the validation state changes
    private IEnumerable<KeyValuePair<string, object>>? FieldAttributes
        => AdditionalAttributes?.Where(a => _fieldAttributes.Contains(a.Key));

    private IEnumerable<KeyValuePair<string, object>>? ContentAttributes
        => AdditionalAttributes?.Where(a => !_fieldAttributes.Contains(a.Key) && a.Key is not ("class" or "style"));

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        base.OnInitialized();
        _module = new JavaScriptModule(JavaScript, ModulePath);
        _instance = DotNetObjectReference.Create(this);
    }

    /// <summary>
    /// JavaScript-invokable method called when a toolbar command needs a value from the user.
    /// </summary>
    /// <param name="title">The title of the prompt.</param>
    /// <param name="message">The message of the prompt.</param>
    /// <param name="value">The initial value.</param>
    /// <returns>The entered value, or <see langword="null"/> when the prompt was cancelled.</returns>
    [JSInvokable]
    public Task<string?> OnPrompt(string title, string message, string value)
        => ModalService.Prompt(message, title, value);

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // only reload the content when the value changed outside the editor, reloading loses the caret and undo history
        if (!firstRender && _editorValue == CurrentValueAsString)
            return;

        _editorValue = CurrentValueAsString;

        if (_module is null)
            return;

        if (firstRender)
            await _module.InvokeVoidAsync("attach", _root, _instance);
        else
            await _module.InvokeVoidAsync("update", _root);
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(
        string? value,
        out string? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = value;
        validationErrorMessage = null;
        return true;
    }

    private void HandleChange(string? value)
    {
        _editorValue = value;
        CurrentValueAsString = value;
    }

    /// <summary>
    /// Releases the JavaScript resources and the validation subscriptions held by the base class.
    /// </summary>
    /// <returns>A <see cref="ValueTask"/> representing the asynchronous dispose operation.</returns>
    public async ValueTask DisposeAsync()
    {
        // Blazor only calls DisposeAsync when both interfaces are implemented, so the base has to be disposed here
        ((IDisposable)this).Dispose();

        if (_module != null)
            await _module.DisposeAsync();

        _instance?.Dispose();

        GC.SuppressFinalize(this);
    }
}
