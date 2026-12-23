using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>
/// The frame of every page of a program (DESK-12), in the order of the web: the title with its buttons at the right, a sentence below it, the message line, the toolbar, the content, and below it
/// the actions at the left and the pager at the right. The Tab key goes in the same order. In a narrow window the actions wrap, and the pager goes to a line of its own.
/// </summary>
public sealed class MatPage : Border
{
    private readonly StackPanel _headerButtons = new() { Orientation = Orientation.Horizontal, Spacing = MatTokens.Size.Space2, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0), IsVisible = false };
    private readonly ContentControl _toolbar = new() { Margin = new Thickness(0, 16, 0, 0), HorizontalContentAlignment = HorizontalAlignment.Stretch, IsVisible = false };
    private readonly ContentControl _body = new() { Margin = new Thickness(0, 14, 0, 0), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private readonly MatPageFooter _footer = new() { Margin = new Thickness(0, 14, 0, 0), IsVisible = false };
    private bool _showsTools = true;

    /// <summary>A page of a title and a sentence below it (optional).</summary>
    public MatPage(string title, string? subtitle = null)
    {
        this.Use(BackgroundProperty, "Mat.Surface");
        Padding = new Thickness(32, 24, 32, 20);
        TitleText = new TextBlock().Themed("MatText.PageTitle");
        AutomationProperties.SetHeadingLevel(TitleText, 1);
        SubtitleText = new TextBlock { Margin = new Thickness(0, 4, 0, 0) }.Themed("MatText.Muted");
        Message.Margin = new Thickness(0, 12, 0, 0);
        Title = title;
        Subtitle = subtitle;

        var titleRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { TitleText.Cell(0, 0), _headerButtons.Cell(0, 1) } };
        var top = new StackPanel { Children = { titleRow, SubtitleText, Message, _toolbar } };
        Child = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Children = { top.Cell(0, 0), _body.Cell(1, 0), _footer.Cell(2, 0) } };
    }

    /// <summary>The line of the title.</summary>
    public TextBlock TitleText { get; }

    /// <summary>The sentence below the title.</summary>
    public TextBlock SubtitleText { get; }

    /// <summary>The message line: it takes no room until the page shows a message in it.</summary>
    public MatInfoBar Message { get; } = new();

    /// <summary>The title ("Invoices", "New customer").</summary>
    public string Title
    {
        get => TitleText.Text ?? string.Empty;
        set => TitleText.Text = value;
    }

    /// <summary>The sentence below the title; null or empty hides its line.</summary>
    public string? Subtitle
    {
        get => SubtitleText.Text;
        set
        {
            SubtitleText.Text = value;
            SubtitleText.IsVisible = !string.IsNullOrEmpty(value);
        }
    }

    /// <summary>The content: a table, a form (<see cref="FormBody"/>), an empty state. It takes the room that is left.</summary>
    public Control? Body
    {
        get => _body.Content as Control;
        set => _body.Content = value;
    }

    /// <summary>
    /// Shows or hides the working parts, which are the buttons beside the title, the toolbar and the line below the content, while the title, the sentence, the message and the content stay: a page
    /// with nothing to work on yet shows an empty state alone.
    /// </summary>
    public void ShowTools(bool isVisible)
    {
        _showsTools = isVisible;
        Refresh();
    }

    /// <summary>Adds a button at the right of the title: an action of the whole page, not of the chosen entry.</summary>
    public void AddHeaderButton(Control button)
    {
        _headerButtons.Children.Add(button);
        Refresh();
    }

    /// <summary>The toolbar above the content (<see cref="MatListToolbar"/>), or null for none.</summary>
    public void SetToolbar(Control? toolbar)
    {
        _toolbar.Content = toolbar;
        Refresh();
    }

    /// <summary>The line below the content: the actions at the left (<see cref="MatActionBar"/>), and at the right the pager or a note (optional). Null for none.</summary>
    public void SetFooter(Control? actions, Control? right = null)
    {
        _footer.Children.Clear();
        _footer.Children.AddRange(new[] { actions, right }.OfType<Control>());
        _footer.HasActions = actions is not null;
        Refresh();
    }

    /// <summary>The buttons below a form in one row (FORM-03): Save, Back, the <paramref name="more"/> ("Open in the browser"), and away from them Delete (null for a new entry).</summary>
    public static MatActionBar FormActions(Button save, Button back, Button? delete = null, params Button[] more)
    {
        var bar = new MatActionBar { Children = { save, back } };
        bar.Children.AddRange(more);
        if (delete is not null)
        {
            MatActionBar.SetSeparated(delete, true);
            bar.Children.Add(delete);
        }

        return bar;
    }

    /// <summary>The content of a form: it scrolls and keeps a width that can be read.</summary>
    public static ScrollViewer FormBody(Control content, double maxWidth = 760) => new()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        Padding = new Thickness(0, 0, 16, 0), // for the scroll bar
        Content = new MatFormWidth(maxWidth) { Child = content },
    };

    private void Refresh()
    {
        _headerButtons.IsVisible = _showsTools && _headerButtons.Children.Count > 0;
        _toolbar.IsVisible = _showsTools && _toolbar.Content is not null;
        _footer.IsVisible = _showsTools && _footer.Children.Count > 0;
    }
}

/// <summary>Gives its child the whole width up to a maximum, at the left (<c>MaxWidth</c> alone would put a child that fills its place into the middle).</summary>
internal sealed class MatFormWidth(double maximum) : Decorator
{
    protected override Size MeasureOverride(Size availableSize)
    {
        Child?.Measure(availableSize.WithWidth(Math.Min(availableSize.Width, maximum)));
        return Child?.DesiredSize ?? default;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Child?.Arrange(new Rect(0, 0, Math.Min(finalSize.Width, maximum), finalSize.Height));
        return finalSize;
    }
}

/// <summary>The line below a page: the first child at the left, the second at the right; when the two do not fit beside each other, the second goes to a line of its own, still at the right.</summary>
internal sealed class MatPageFooter : Panel
{
    private const double Gap = MatTokens.Size.Space4;
    private const double LineGap = MatTokens.Size.Space3;

    /// <summary>False when the only child belongs to the right.</summary>
    public bool HasActions { get; set; }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (left, right) = Parts();
        right?.Measure(availableSize);
        left?.Measure(availableSize);
        if (left is null || right is null || Fits(left, right, availableSize.Width))
        {
            return new Size((left?.DesiredSize.Width ?? 0) + (right is null ? 0 : right.DesiredSize.Width + (left is null ? 0 : Gap)), Math.Max(left?.DesiredSize.Height ?? 0, right?.DesiredSize.Height ?? 0));
        }

        return new Size(Math.Max(left.DesiredSize.Width, right.DesiredSize.Width), left.DesiredSize.Height + LineGap + right.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (left, right) = Parts();
        var isOneLine = left is null || right is null || Fits(left, right, finalSize.Width);
        var y = isOneLine ? 0 : left!.DesiredSize.Height + LineGap;
        left?.Arrange(new Rect(0, 0, Math.Min(finalSize.Width, left.DesiredSize.Width), isOneLine ? finalSize.Height : left.DesiredSize.Height));
        if (right is not null)
        {
            var width = Math.Min(finalSize.Width, right.DesiredSize.Width);
            right.Arrange(new Rect(finalSize.Width - width, y, width, isOneLine ? finalSize.Height : right.DesiredSize.Height));
        }

        return finalSize;
    }

    /// <summary>A hidden pager takes no room: the actions have the line for themselves.</summary>
    private (Control? Left, Control? Right) Parts()
    {
        var left = HasActions ? Children.ElementAtOrDefault(0) : null;
        var right = Children.ElementAtOrDefault(HasActions ? 1 : 0);
        return (left is { IsVisible: true } ? left : null, right is { IsVisible: true } ? right : null);
    }

    // the actions were measured with the whole width; when they wrapped there, their width is the one of the longest line
    private static bool Fits(Control left, Control right, double width) => left.DesiredSize.Width + Gap + right.DesiredSize.Width <= width + 0.5;
}
