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
/// colour of text (they can be marked and copied). Hidden until <see cref="Show"/>; a screen reader hears it when it comes. The look is the control theme <c>MatInfoBar</c>.
/// </summary>
public sealed class MatInfoBar : Border
{
    private readonly MatIcon _icon = new() { Size = 18, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 10, 0) };
    private readonly SelectableTextBlock _text = new() { TextWrapping = TextWrapping.Wrap };

    /// <summary>A bar without a message, hidden.</summary>
    public MatInfoBar()
    {
        IsVisible = false;
        this.Themed("MatInfoBar");
        _text.Use(SelectableTextBlock.ForegroundProperty, "Mat.Text");
        Child = new DockPanel { Children = { _icon.Docked(Dock.Left), _text } };
    }

    /// <summary>The message shown last, or null.</summary>
    public string? Text => _text.Text;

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
        this.Use(BackgroundProperty, MatTones.Background(tone));
        _icon.Use(MatIcon.ForegroundProperty, MatTones.Text(tone));
        _icon.Icon = icon;
        AutomationProperties.SetLiveSetting(_text, severity == MatInfoSeverity.Error ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite);
        IsVisible = true;
        _text.Text = message;
    }

    /// <summary>Takes the message away.</summary>
    public void Hide() => IsVisible = false;
}
