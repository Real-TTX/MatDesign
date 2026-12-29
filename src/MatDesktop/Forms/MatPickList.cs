using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MatDesktop;

/// <summary>A long list to choose from, with a search and headings: fonts in their own letters. Only what is in view is made, and only its pictures are asked for.</summary>
public sealed class MatPickList : StackPanel
{
    private const double RowHeight = 34;
    private readonly MatPictures? _pictures;
    private readonly TextBox _search;
    private readonly ListBox _list = new() { SelectionMode = SelectionMode.Single, Background = Brushes.Transparent, Padding = default };
    private readonly TextBlock _nothing;
    private IReadOnlyList<MatChoice> _all = [];
    private string? _current;
    private bool _isSettled;

    /// <summary>The list of a field of the kind "pick".</summary>
    public MatPickList(MatField field, MatPictures? pictures = null, double height = 280)
    {
        ArgumentNullException.ThrowIfNull(field);
        (_pictures, _all, Spacing) = (pictures, field.Options ?? [], 8);
        _search = new TextBox { Watermark = field.Placeholder, VerticalContentAlignment = VerticalAlignment.Center, InnerLeftContent = new MatIcon { Icon = "search", Size = 15, Margin = new Thickness(10, 0, 0, 0) }.Use(MatIcon.ForegroundProperty, "Mat.TextMuted") };
        AutomationProperties.SetName(_search, field.Placeholder ?? field.Label);
        _nothing = new TextBlock { Text = MatText.Get("form.nothing"), IsVisible = false, Margin = new Thickness(10, 8) }.Themed("MatText.Muted");
        _list.Height = height;
        _list.ItemTemplate = new FuncDataTemplate<Row>((row, _) => row is null ? null : Draw(row), supportsRecycling: false);
        AutomationProperties.SetName(_list, field.Label);
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        _list.ContainerPrepared += (_, e) =>
        {
            if (e.Container is ListBoxItem item && _list.Items[e.Index] is Row row)
            {
                (item.MinHeight, item.Padding, item.IsEnabled, item.Focusable) = (0, new Thickness(10, 0), row.Choice is not null, row.Choice is not null);
                AutomationProperties.SetName(item, row.Text);
            }
        };

        // a press chooses; the arrows only go through the list, Enter chooses then
        _list.AddHandler(PointerReleasedEvent, OnReleased, RoutingStrategies.Bubble, handledEventsToo: true);
        _list.AddHandler(KeyDownEvent, OnListKey, RoutingStrategies.Tunnel);
        _search.AddHandler(KeyDownEvent, OnSearchKey, RoutingStrategies.Tunnel);
        _search.TextChanged += (_, _) => Fill();
        Children.Add(_search);
        Children.Add(new Panel { Children = { _list, _nothing } });
        Fill();
        AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() => _search.Focus(), DispatcherPriority.Loaded);
        _list.LayoutUpdated += (_, _) => Settle();
    }

    /// <summary>Somebody has chosen one.</summary>
    public event Action<string>? Chosen;

    /// <summary>What can be chosen now: without the headings, as the search leaves it.</summary>
    public IReadOnlyList<MatChoice> Shown => [.. _list.Items.OfType<Row>().Select(row => row.Choice).OfType<MatChoice>()];

    /// <summary>Where one searches.</summary>
    public TextBox Search => _search;

    /// <summary>The one that is chosen, as others see it.</summary>
    public void Show(string? value)
    {
        if (_current == value)
        {
            return;
        }

        _current = value;
        foreach (var row in _list.Items.OfType<Row>())
        {
            row.Check?.SetValue(IsVisibleProperty, row.Choice?.Value == value);
        }

        _isSettled = false;
    }

    /// <summary>Chooses one, as a press on it does.</summary>
    public void Choose(string value)
    {
        Show(value);
        _isSettled = true;
        Chosen?.Invoke(value);
    }

    /// <param name="Text">What stands there.</param>
    /// <param name="Choice">Null for a heading.</param>
    private sealed record Row(string Text, MatChoice? Choice)
    {
        public Control? Check { get; set; }
    }

    private void Fill()
    {
        var words = (_search.Text ?? string.Empty).Trim();
        var rows = new List<Row>();
        string? group = null;
        foreach (var choice in _all.Where(choice => words.Length == 0 || choice.Text.Contains(words, StringComparison.CurrentCultureIgnoreCase)))
        {
            // who searches wants the names, not where they come from
            if (words.Length == 0 && !string.IsNullOrEmpty(choice.Group) && choice.Group != group)
            {
                rows.Add(new Row(group = choice.Group, null));
            }

            rows.Add(new Row(choice.Text, choice));
        }

        _list.ItemsSource = rows;
        _nothing.IsVisible = rows.Count == 0;
        _isSettled = words.Length > 0;
    }

    /// <summary>The chosen one stands in the middle when the list opens.</summary>
    private void Settle()
    {
        if (_isSettled || _list.Scroll is not ScrollViewer { Viewport.Height: > 0 } scroll || scroll.Extent.Height <= 0)
        {
            return;
        }

        _isSettled = true;
        var at = _list.Items.OfType<Row>().ToList().FindIndex(row => row.Choice?.Value == _current && _current is not null);
        if (at >= 0)
        {
            scroll.Offset = scroll.Offset.WithY(Math.Max(0, (at + 0.5) * RowHeight - scroll.Viewport.Height / 2));
        }
    }

    private Grid Draw(Row row)
    {
        if (row.Choice is not { } choice)
        {
            var heading = MatOptions.Words(row.Text);
            (heading.FontWeight, heading.VerticalAlignment) = (FontWeight.SemiBold, VerticalAlignment.Bottom);
            return new Grid { Height = RowHeight, Children = { heading.Use(TextBlock.FontSizeProperty, "Mat.FontSizeXs") } };
        }

        Control name;
        if (choice.Picture is { } picture && _pictures is not null)
        {
            var shown = new MatPicture(_pictures, 26) { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
            shown.Show(picture, choice.Text);
            name = shown;
        }
        else
        {
            name = new TextBlock { Text = choice.Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        }

        if (choice.Icon is { } icon)
        {
            // a column for all of them, so the names stand below each other
            var mark = new MatIcon { Icon = icon, Size = 16, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center }.Use(MatIcon.ForegroundProperty, "Mat.TextMuted");
            Grid.SetColumn(name, 1);
            name = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { mark, name } };
        }

        var note = MatOptions.Words(choice.Detail ?? string.Empty);
        row.Check = new MatIcon { Icon = "check", Size = 15, IsVisible = choice.Value == _current }.Use(MatIcon.ForegroundProperty, "Mat.AccentText");
        Grid.SetColumn(note, 1);
        Grid.SetColumn(row.Check, 2);
        return new Grid { Height = RowHeight, ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 8, Background = Brushes.Transparent, Children = { name, note, row.Check } };
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Left && (e.Source as StyledElement)?.DataContext is Row { Choice: { } choice })
        {
            Choose(choice.Value);
        }
    }

    private void OnListKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _list.SelectedItem is Row { Choice: { } choice })
        {
            Choose(choice.Value);
            e.Handled = true;
        }
    }

    private void OnSearchKey(object? sender, KeyEventArgs e)
    {
        var rows = _list.Items.OfType<Row>().ToList();
        if (e.Key == Key.Down && rows.Count > 0)
        {
            // without a search the arrow begins at the chosen one
            var from = rows.FindIndex(row => row.Choice is not null && row.Choice.Value == _current);
            var at = string.IsNullOrWhiteSpace(_search.Text) && from >= 0 ? from : rows.FindIndex(row => row.Choice is not null);
            _list.SelectedIndex = at;
            _list.ScrollIntoView(at);
            _list.ContainerFromIndex(at)?.Focus(NavigationMethod.Directional);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            if (!string.IsNullOrWhiteSpace(_search.Text) && rows.FirstOrDefault(row => row.Choice is not null) is { } first)
            {
                Choose(first.Choice!.Value);
            }

            e.Handled = true;
        }
    }
}
