using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>
/// An icon of the sprite and a word beside it: the content of most buttons ("Open", "Copy path"). <see cref="IsIconFilled"/> fills the icon (a chosen favourite), <see cref="IsIconMirrored"/>
/// turns it round (an arrow to the other side), <see cref="IsTextVisible"/> false leaves the icon alone: the button then needs a tooltip and a name (DESK-07).
/// </summary>
public sealed class MatIconLabel : StackPanel
{
    /// <summary>The name of the icon in the sprite.</summary>
    public static readonly StyledProperty<string?> IconProperty = AvaloniaProperty.Register<MatIconLabel, string?>(nameof(Icon));

    /// <summary>The word beside it.</summary>
    public static readonly StyledProperty<string> TextProperty = AvaloniaProperty.Register<MatIconLabel, string>(nameof(Text), string.Empty);

    /// <summary>True fills the icon.</summary>
    public static readonly StyledProperty<bool> IsIconFilledProperty = AvaloniaProperty.Register<MatIconLabel, bool>(nameof(IsIconFilled));

    /// <summary>True mirrors the icon.</summary>
    public static readonly StyledProperty<bool> IsIconMirroredProperty = AvaloniaProperty.Register<MatIconLabel, bool>(nameof(IsIconMirrored));

    /// <summary>False shows the icon alone.</summary>
    public static readonly StyledProperty<bool> IsTextVisibleProperty = AvaloniaProperty.Register<MatIconLabel, bool>(nameof(IsTextVisible), true);

    /// <summary>The size of the icon.</summary>
    public static readonly StyledProperty<double> IconSizeProperty = AvaloniaProperty.Register<MatIconLabel, double>(nameof(IconSize), 16);

    private readonly MatIcon _icon = new();
    private readonly TextBlock _text = new() { VerticalAlignment = VerticalAlignment.Center };

    static MatIconLabel()
    {
        IconProperty.Changed.AddClassHandler<MatIconLabel>((label, _) => label.Refresh());
        TextProperty.Changed.AddClassHandler<MatIconLabel>((label, _) => label.Refresh());
        IsIconFilledProperty.Changed.AddClassHandler<MatIconLabel>((label, _) => label.Refresh());
        IsIconMirroredProperty.Changed.AddClassHandler<MatIconLabel>((label, _) => label.Refresh());
        IsTextVisibleProperty.Changed.AddClassHandler<MatIconLabel>((label, _) => label.Refresh());
        IconSizeProperty.Changed.AddClassHandler<MatIconLabel>((label, _) => label.Refresh());
    }

    /// <summary>An icon label for a window in XAML.</summary>
    public MatIconLabel()
    {
        Orientation = Orientation.Horizontal;
        Spacing = MatTokens.Size.Space2;
        Children.Add(_icon);
        Children.Add(_text);
        Refresh();
    }

    /// <summary>An icon and its word.</summary>
    public MatIconLabel(string icon, string text)
        : this()
    {
        Icon = icon;
        Text = text;
    }

    /// <summary>The name of the icon in the sprite (<c>copy</c>, <c>trash</c>).</summary>
    public string? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>The word beside it.</summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>True fills the icon.</summary>
    public bool IsIconFilled
    {
        get => GetValue(IsIconFilledProperty);
        set => SetValue(IsIconFilledProperty, value);
    }

    /// <summary>True mirrors the icon.</summary>
    public bool IsIconMirrored
    {
        get => GetValue(IsIconMirroredProperty);
        set => SetValue(IsIconMirroredProperty, value);
    }

    /// <summary>False shows the icon alone.</summary>
    public bool IsTextVisible
    {
        get => GetValue(IsTextVisibleProperty);
        set => SetValue(IsTextVisibleProperty, value);
    }

    /// <summary>The size of the icon.</summary>
    public double IconSize
    {
        get => GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    private void Refresh()
    {
        _icon.Icon = Icon;
        _icon.Size = IconSize;
        _icon.IsFilled = IsIconFilled;
        _icon.RenderTransform = IsIconMirrored ? new ScaleTransform(-1, 1) : null;
        _icon.IsVisible = !string.IsNullOrEmpty(Icon);
        _text.Text = Text;
        _text.IsVisible = IsTextVisible && !string.IsNullOrEmpty(Text);
    }
}
