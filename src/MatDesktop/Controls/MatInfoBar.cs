using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>What a message is: it chooses the tint and the icon of a <see cref="MatInfoBar"/>.</summary>
public enum MatInfoSeverity
{
    /// <summary>A hint.</summary>
    Info,

    /// <summary>Something worked.</summary>
    Success,

    /// <summary>Something needs attention.</summary>
    Warning,

    /// <summary>Something went wrong.</summary>
    Error,
}

/// <summary>
/// A message of a page, like <c>mat-alert</c> of the web: a result, a hint, an error without a field. The tint of the state behind it, the icon in the colour of the state, the words in the
/// colour of text (they can be marked and copied). The look is the control theme <c>MatInfoBar</c>.
/// <para>Without a message it takes no room, nor does its margin, but it stays in the tree with an empty text: a live region that is hidden is not read (A11Y-08), so a screen reader could not
/// hear the message that comes. <see cref="HasMessage"/> says whether there is one, <c>IsVisible</c> does not. The <c>Spacing</c> of a panel counts it all the same: give the bar a margin instead.</para>
/// </summary>
public sealed class MatInfoBar : Border
{
    private readonly MatIcon _icon = new() { Size = 18, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 10, 0), IsVisible = false };
    private readonly SelectableTextBlock _text = new() { TextWrapping = TextWrapping.Wrap, Focusable = false };
    private IDisposable? _tint;

    /// <summary>A bar without a message.</summary>
    public MatInfoBar()
    {
        this.Themed("MatInfoBar");
        _text.Use(SelectableTextBlock.ForegroundProperty, "Mat.Text");
        Child = new DockPanel { Children = { _icon.Docked(Dock.Left), _text } };
    }

    /// <summary>The message, or null.</summary>
    public string? Text => _text.Text;

    /// <summary>True while a message is shown.</summary>
    public bool HasMessage => !string.IsNullOrEmpty(Text);

    /// <summary>What the message is.</summary>
    public MatInfoSeverity Severity { get; private set; }

    /// <summary>Shows a message.</summary>
    public void Show(string message, MatInfoSeverity severity = MatInfoSeverity.Info)
    {
        var (tone, icon) = severity switch
        {
            MatInfoSeverity.Success => (MatTone.Success, "check-circle"),
            MatInfoSeverity.Warning => (MatTone.Warning, "alert"),
            MatInfoSeverity.Error => (MatTone.Danger, "x-circle"),
            _ => (MatTone.Info, "info"),
        };
        Severity = severity;
        _tint = this.Bind(BackgroundProperty, this.GetResourceObservable(MatTones.Background(tone)));
        _icon.Use(MatIcon.ForegroundProperty, MatTones.Text(tone));
        _icon.Icon = icon;
        AutomationProperties.SetLiveSetting(_text, severity == MatInfoSeverity.Error ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite);
        SetText(message);
    }

    /// <summary>Takes the message away. The same message shown again afterwards is read again.</summary>
    public void Hide()
    {
        SetText(null);
        _tint?.Dispose(); // where the bar is stretched (in a row beside a button) it would stay as an empty strip
        _tint = null;
    }

    /// <inheritdoc />
    protected override Size MeasureCore(Size availableSize)
    {
        var size = base.MeasureCore(availableSize);
        return HasMessage ? size : default; // the margin too
    }

    private void SetText(string? message)
    {
        _text.Text = message;
        _text.Focusable = _icon.IsVisible = HasMessage; // an empty line is no stop of the Tab key
        InvalidateMeasure();
    }
}
