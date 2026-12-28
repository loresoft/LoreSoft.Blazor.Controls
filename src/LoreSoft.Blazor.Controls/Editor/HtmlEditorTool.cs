#pragma warning disable IDE0130 // Namespace does not match folder structure

namespace LoreSoft.Blazor.Controls;

/// <summary>
/// Defines a toolbar button for the <see cref="HtmlEditor"/> component.
/// </summary>
/// <param name="Command">The browser editing command to run, for example <c>bold</c> or <c>insertHTML</c>.</param>
/// <param name="Title">The button tooltip and accessible name. Also used as the button text when there is no <see cref="Icon"/>.</param>
/// <remarks>
/// Use a <c>with</c> expression to customize a built-in tool, for example <c>HtmlEditorTool.Bold with { Title = "Fett" }</c>.
/// </remarks>
public record HtmlEditorTool(string Command, string Title)
{
    /// <summary>
    /// Gets the value passed to the command. When <see cref="Prompt"/> is set, this is the initial value of the prompt.
    /// When <see cref="Colors"/> is set, this is the value that removes the color.
    /// </summary>
    public string? Value { get; init; }

    /// <summary>
    /// Gets the message used to prompt the user for the command value. The prompt is shown by the <see cref="ModalService"/>.
    /// </summary>
    public string? Prompt { get; init; }

    /// <summary>
    /// Gets the CSS colors to choose the command value from. When set, the button opens a color palette.
    /// </summary>
    public IReadOnlyList<string>? Colors { get; init; }

    /// <summary>
    /// Gets the CSS class of the button icon.
    /// </summary>
    public string? Icon { get; init; }


    /// <summary>A visual separator between groups of buttons.</summary>
    public static HtmlEditorTool Separator { get; } = new("separator", string.Empty);

    /// <summary>Toggles bold text.</summary>
    public static HtmlEditorTool Bold { get; } = new("bold", "Bold") { Icon = "html-editor-icon html-editor-icon-bold" };

    /// <summary>Toggles italic text.</summary>
    public static HtmlEditorTool Italic { get; } = new("italic", "Italic") { Icon = "html-editor-icon html-editor-icon-italic" };

    /// <summary>Toggles underlined text.</summary>
    public static HtmlEditorTool Underline { get; } = new("underline", "Underline") { Icon = "html-editor-icon html-editor-icon-underline" };

    /// <summary>Toggles strikethrough text.</summary>
    public static HtmlEditorTool Strikethrough { get; } = new("strikeThrough", "Strikethrough") { Icon = "html-editor-icon html-editor-icon-strikethrough" };

    /// <summary>Sets the text color.</summary>
    public static HtmlEditorTool TextColor { get; } = new("foreColor", "Text color")
    {
        Value = "inherit",
        Colors = ["black", "gray", "maroon", "red", "orange", "green", "teal", "blue", "purple"],
        Icon = "html-editor-icon html-editor-icon-text-color"
    };

    /// <summary>Sets the background color of the text.</summary>
    public static HtmlEditorTool BackgroundColor { get; } = new("hiliteColor", "Background color")
    {
        Value = "transparent",
        Colors = ["yellow", "gold", "orange", "pink", "plum", "lightblue", "palegreen", "lightgray", "beige"],
        Icon = "html-editor-icon html-editor-icon-background-color"
    };

    /// <summary>Toggles a level 1 heading.</summary>
    public static HtmlEditorTool Heading1 { get; } = new("formatBlock", "Heading 1") { Value = "h1", Icon = "html-editor-icon html-editor-icon-h1" };

    /// <summary>Toggles a level 2 heading.</summary>
    public static HtmlEditorTool Heading2 { get; } = new("formatBlock", "Heading 2") { Value = "h2", Icon = "html-editor-icon html-editor-icon-h2" };

    /// <summary>Toggles a level 3 heading.</summary>
    public static HtmlEditorTool Heading3 { get; } = new("formatBlock", "Heading 3") { Value = "h3", Icon = "html-editor-icon html-editor-icon-h3" };

    /// <summary>Toggles a block quote.</summary>
    public static HtmlEditorTool Quote { get; } = new("formatBlock", "Quote") { Value = "blockquote", Icon = "html-editor-icon html-editor-icon-quote" };

    /// <summary>Toggles a bulleted list.</summary>
    public static HtmlEditorTool BulletList { get; } = new("insertUnorderedList", "Bulleted list") { Icon = "html-editor-icon html-editor-icon-bullet-list" };

    /// <summary>Toggles a numbered list.</summary>
    public static HtmlEditorTool NumberList { get; } = new("insertOrderedList", "Numbered list") { Icon = "html-editor-icon html-editor-icon-number-list" };

    /// <summary>Aligns text to the left.</summary>
    public static HtmlEditorTool AlignLeft { get; } = new("justifyLeft", "Align left") { Icon = "html-editor-icon html-editor-icon-align-left" };

    /// <summary>Centers text.</summary>
    public static HtmlEditorTool AlignCenter { get; } = new("justifyCenter", "Align center") { Icon = "html-editor-icon html-editor-icon-align-center" };

    /// <summary>Aligns text to the right.</summary>
    public static HtmlEditorTool AlignRight { get; } = new("justifyRight", "Align right") { Icon = "html-editor-icon html-editor-icon-align-right" };

    /// <summary>Links the selected text to a URL, or removes the link when the selection is already linked.</summary>
    public static HtmlEditorTool Link { get; } = new("createLink", "Link") { Value = "https://", Prompt = "Link URL", Icon = "html-editor-icon html-editor-icon-link" };

    /// <summary>Inserts an image from a URL.</summary>
    public static HtmlEditorTool Image { get; } = new("insertImage", "Image") { Value = "https://", Prompt = "Image URL", Icon = "html-editor-icon html-editor-icon-image" };

    /// <summary>Removes inline formatting from the selected text.</summary>
    public static HtmlEditorTool ClearFormat { get; } = new("removeFormat", "Clear formatting") { Icon = "html-editor-icon html-editor-icon-clear" };

    /// <summary>Undoes the last edit.</summary>
    public static HtmlEditorTool Undo { get; } = new("undo", "Undo") { Icon = "html-editor-icon html-editor-icon-undo" };

    /// <summary>Redoes the last undone edit.</summary>
    public static HtmlEditorTool Redo { get; } = new("redo", "Redo") { Icon = "html-editor-icon html-editor-icon-redo" };

    /// <summary>Toggles between the formatted view and the HTML source.</summary>
    public static HtmlEditorTool Source { get; } = new("source", "HTML source") { Icon = "html-editor-icon html-editor-icon-source" };


    /// <summary>
    /// Gets the tools shown when no toolbar is configured.
    /// </summary>
    // static members initialize in declaration order, keep this after the tools it uses
    public static IReadOnlyList<HtmlEditorTool> Default { get; } =
    [
        Bold, Italic, Underline, Strikethrough,
        Separator,
        TextColor, BackgroundColor,
        Separator,
        Heading1, Heading2, Heading3, Quote,
        Separator,
        BulletList, NumberList,
        Separator,
        AlignLeft, AlignCenter, AlignRight,
        Separator,
        Link, ClearFormat,
        Separator,
        Undo, Redo,
        Separator,
        Source,
    ];
}
