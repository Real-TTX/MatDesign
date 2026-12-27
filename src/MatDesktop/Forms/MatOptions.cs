using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>The small parts of a row of options and of a form, all of one size. None of them takes the keys: they stay with what is being edited.</summary>
public static class MatOptions
{
    /// <summary>A button that is only an icon; the words are its tooltip and its name.</summary>
    public static Button IconButton(string icon, string text)
    {
        var button = new Button { Content = new MatIcon { Icon = icon, Size = 17 }, Width = 32, Height = 32, MinHeight = 0, Padding = default, Focusable = false, VerticalAlignment = VerticalAlignment.Center }.Themed("MatButton.Icon");
        return Named(button, text);
    }

    /// <summary>An icon that is on or off.</summary>
    public static ToggleButton IconToggle(string icon, string text) =>
        Named(new ToggleButton { Content = new MatIcon { Icon = icon, Size = 17 }, Width = 32, Height = 32, MinHeight = 0, Padding = default, HorizontalContentAlignment = HorizontalAlignment.Center, Focusable = false, VerticalAlignment = VerticalAlignment.Center }.Themed("MatRibbon.Toggle"), text);

    /// <summary>Words that are on or off.</summary>
    public static ToggleButton Chip(string text)
    {
        var chip = new ToggleButton { Content = text, Focusable = false, Height = 28, MinHeight = 0, Padding = new Thickness(10, 0), VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center }.Themed("MatRibbon.GalleryEntry").Use(TemplatedControl.FontSizeProperty, "Mat.FontSizeSm");
        AutomationProperties.SetName(chip, text);
        return chip;
    }

    /// <summary>One of a few beside each other, for <see cref="Segments"/>.</summary>
    public static ToggleButton Segment(string text, string? icon = null)
    {
        Control content = icon is null ? new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis } : new MatIcon { Icon = icon, Size = 16 };
        var button = new ToggleButton { Content = content, Focusable = false, Height = 26, MinHeight = 0, Padding = new Thickness(4, 0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center }.Themed("MatRibbon.Toggle").Use(TemplatedControl.FontSizeProperty, "Mat.FontSizeSm");
        AutomationProperties.SetName(button, text);
        if (icon is not null)
        {
            ToolTip.SetTip(button, text);
        }

        return button;
    }

    /// <summary>A few beside each other, one of them is on.</summary>
    public static Border Segments(string label, params ToggleButton[] buttons)
    {
        var row = new UniformGrid { Rows = 1 };
        row.Children.AddRange(buttons);
        var node = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(2), Child = row }.Use(Border.BackgroundProperty, "Mat.Surface2");
        AutomationProperties.SetName(node, label);
        return node;
    }

    /// <summary>A label or a value, a little smaller than the text of a page.</summary>
    public static TextBlock Words(string text, bool isStrong = false)
    {
        var words = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, ClipToBounds = false };
        if (isStrong)
        {
            words.FontWeight = FontWeight.Medium;
        }
        else
        {
            words.Themed("MatText.Muted");
        }

        words.TextWrapping = TextWrapping.NoWrap;
        return words.Use(TextBlock.FontSizeProperty, "Mat.FontSizeSm");
    }

    /// <summary>A thin line between two groups of a row.</summary>
    public static Border Line() => new Border { Width = 1, Height = 20, Margin = new Thickness(6, 0), VerticalAlignment = VerticalAlignment.Center }.Use(Border.BackgroundProperty, "Mat.Border");

    private static T Named<T>(T button, string text)
        where T : Button
    {
        AutomationProperties.SetName(button, text);
        ToolTip.SetTip(button, text);
        return button;
    }
}
