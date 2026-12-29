using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace MatDesktop;

/// <summary>The resource keys of a tone: the tint behind, the colour of a text or an icon on it, and the strong colour of a mark on the surface.</summary>
public static class MatTones
{
    /// <summary>The tint behind a pill, a message or an icon.</summary>
    public static string Background(MatTone tone) => tone switch
    {
        MatTone.Success => "Mat.SuccessBg",
        MatTone.Warning => "Mat.WarningBg",
        MatTone.Danger => "Mat.DangerBg",
        MatTone.Info => "Mat.InfoBg",
        MatTone.Accent => "Mat.AccentSoft",
        _ => "Mat.Surface3",
    };

    /// <summary>The colour of the words and the icon on the tint, also readable on the surface.</summary>
    public static string Text(MatTone tone) => tone switch
    {
        MatTone.Success => "Mat.SuccessText",
        MatTone.Warning => "Mat.WarningText",
        MatTone.Danger => "Mat.DangerText",
        MatTone.Info => "Mat.InfoText",
        MatTone.Accent => "Mat.AccentText",
        _ => "Mat.TextMuted",
    };

    /// <summary>The strong colour: a dot, a bar.</summary>
    public static string Strong(MatTone tone) => tone switch
    {
        MatTone.Success => "Mat.Success",
        MatTone.Warning => "Mat.Warning",
        MatTone.Danger => "Mat.Danger",
        MatTone.Info => "Mat.Info",
        MatTone.Accent => "Mat.Accent",
        _ => "Mat.TextMuted",
    };
}

/// <summary>
/// A state as a pill (TABLE-03): an icon and a word on the tint of its tone ("Paid", "3 days overdue"), never the colour alone (COLOR-04). The look is the control theme <c>MatPill</c>.
/// </summary>
public sealed class MatStatePill : Border
{
    private readonly MatIcon _icon = new() { Size = 14 };
    private readonly TextBlock _text = new() { VerticalAlignment = VerticalAlignment.Center };

    /// <summary>A pill of a word, an icon of the sprite and a tone. A large one stands alone (beside a title), the others in a row of a table.</summary>
    public MatStatePill(string text, string icon, MatTone tone, bool isLarge = false)
    {
        this.Themed(isLarge ? "MatPill.Large" : "MatPill");
        if (isLarge)
        {
            _icon.Size = 16;
        }

        Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Children = { _icon, _text } };
        Show(text, icon, tone);
    }

    /// <summary>The word.</summary>
    public string Text => _text.Text ?? string.Empty;

    /// <summary>The tone it shows.</summary>
    public MatTone Tone { get; private set; }

    /// <summary>Shows another state.</summary>
    public void Show(string text, string icon, MatTone tone)
    {
        Tone = tone;
        _text.Text = text;
        _icon.Icon = icon;
        this.Use(BackgroundProperty, MatTones.Background(tone));
        _text.Use(TextBlock.ForegroundProperty, MatTones.Text(tone));
        _icon.Use(MatIcon.ForegroundProperty, MatTones.Text(tone));
    }
}

/// <summary>A figure of a start page as a tile: what it counts, an icon in its tint, the value and a line below it ("4 invoices"). The program formats the value.</summary>
public sealed class MatStatTile : Border
{
    private readonly TextBlock _value = new() { TextWrapping = Avalonia.Media.TextWrapping.NoWrap, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis };
    private readonly TextBlock _label = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _detail = new() { IsVisible = false, Margin = new Thickness(0, 2, 0, 0) };

    /// <summary>A tile of an icon, the words of what it counts and the tone of the icon; a compact one is lower (a row of many).</summary>
    public MatStatTile(string icon, string label, MatTone tone = MatTone.Accent, bool isCompact = false)
    {
        this.Themed("MatStatTile");
        if (isCompact)
        {
            Padding = new Thickness(MatTokens.Size.Space4, 10);
        }

        _value.Themed(isCompact ? "MatText.SectionTitle" : "MatText.PageTitle");
        _label.Text = label;
        _label.Themed("MatText.Muted");
        _detail.Themed("MatText.Muted");
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, isCompact ? 4 : 10) };
        head.Children.Add(MatLayout.IconTile(icon, isCompact ? 28 : 32, isCompact ? 15 : 17, tone).Docked(Dock.Right));
        head.Children.Add(_label);
        Child = new StackPanel { Children = { head, _value, _detail } };
    }

    /// <summary>What it counts.</summary>
    public string Label => _label.Text ?? string.Empty;

    /// <summary>The value it shows.</summary>
    public string Value => _value.Text ?? string.Empty;

    /// <summary>Shows a value and the line below it (optional).</summary>
    public void Show(string value, string? detail = null)
    {
        _value.Text = value;
        _detail.Text = detail;
        _detail.IsVisible = !string.IsNullOrEmpty(detail);
    }
}
