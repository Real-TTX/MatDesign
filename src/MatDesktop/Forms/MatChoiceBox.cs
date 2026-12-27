using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace MatDesktop;

/// <summary>A list that opens, with headings between its groups.</summary>
public sealed class MatChoiceBox : ComboBox
{
    private bool _isShowing;

    /// <summary>An empty list; <see cref="Fill"/> puts something into it.</summary>
    public MatChoiceBox(string label)
    {
        this.Themed("MatRibbon.ComboBox");
        (MaxDropDownHeight, Focusable, VerticalAlignment, Height, IsTextSearchEnabled) = (420, false, VerticalAlignment.Center, 28, true);
        AutomationProperties.SetName(this, label);
        ToolTip.SetTip(this, label);

        // a long name ends in dots
        Styles.Add(new Style(any => any.OfType<TextBlock>()) { Setters = { new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis) } });
        DropDownOpened += (_, _) => Watch(isOpen: true);
        DropDownClosed += (_, _) => Watch(isOpen: false);
        SelectionChanged += (_, _) =>
        {
            if (!_isShowing && SelectedItem is ComboBoxItem { Tag: string value })
            {
                Chosen?.Invoke(value);
            }
        };
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(ComboBox);

    /// <summary>A list or a menu that closes gives the keys to the field that had them last, long ago perhaps: such a field gives them away again.</summary>
    public static bool IsListOpen { get; private set; }

    /// <summary>Something that opens says so here.</summary>
    public static void Watch(bool isOpen)
    {
        if (isOpen)
        {
            IsListOpen = true;
        }
        else
        {
            Dispatcher.UIThread.Post(() => IsListOpen = false, DispatcherPriority.Background);
        }
    }

    /// <summary>By somebody, not by <see cref="Show"/>.</summary>
    public event Action<string>? Chosen;

    /// <summary>What there is to choose from.</summary>
    public void Fill(IEnumerable<MatChoice> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        _isShowing = true;
        Items.Clear();
        string? group = null;
        foreach (var choice in choices)
        {
            if (choice.Group is not null && choice.Group != group)
            {
                Items.Add(Heading(group = choice.Group));
            }

            Items.Add(new ComboBoxItem { Content = choice.Text, Tag = choice.Value, MinHeight = 30, Padding = new Thickness(11, 4) });
        }

        _isShowing = false;
    }

    /// <summary>The one that is chosen. What is not in the list (the font of somebody else) stands there with its name.</summary>
    public void Show(string? value)
    {
        _isShowing = true;
        PlaceholderText = value;
        SelectedItem = Items.OfType<ComboBoxItem>().FirstOrDefault(item => item.Tag as string == value);
        _isShowing = false;
    }

    private static ComboBoxItem Heading(string text) =>
        new ComboBoxItem { Content = text, IsEnabled = false, FontWeight = FontWeight.SemiBold, MinHeight = 28, Padding = new Thickness(11, 6, 11, 2) }.Use(TemplatedControl.FontSizeProperty, "Mat.FontSizeXs");
}
