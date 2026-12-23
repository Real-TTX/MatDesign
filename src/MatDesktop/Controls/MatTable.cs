using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace MatDesktop;

/// <summary>The cells of a <see cref="MatTable{T}"/>. A cell is any control; these are the usual ones. The program formats amounts, dates and numbers.</summary>
public static class MatTable
{
    /// <summary>
    /// A text in one line, with an ellipsis where the column ends; while it is cut the whole text is its tooltip. <paramref name="colour"/> is the key of a resource (<c>Mat.TextMuted</c>).
    /// </summary>
    public static TextBlock TextCell(string? text, string? colour = null, bool isStrong = false)
    {
        var block = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        if (colour is not null)
        {
            block.Use(TextBlock.ForegroundProperty, colour);
        }

        if (isStrong)
        {
            block.FontWeight = FontWeight.SemiBold;
        }

        // the width of the column decides, and it changes with the window: asked when the pointer comes
        block.PointerEntered += (_, _) => ToolTip.SetTip(block, block.TextLayout.TextLines.Any(line => line.HasCollapsed) ? block.Text : null);
        return block;
    }

    /// <summary>Two lines: what names the entry (its number), and below it a muted line (its subject). Without a second line it is the first alone.</summary>
    public static StackPanel TwoLineCell(string title, string? sub)
    {
        var cell = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { TextCell(title) } };
        if (!string.IsNullOrWhiteSpace(sub))
        {
            var line = TextCell(sub, "Mat.TextMuted");
            line.FontSize = MatTokens.Type.FsXs;
            cell.Children.Add(line);
        }

        return cell;
    }

    /// <summary>A number or an amount, as the program formatted it, at the right with figures of one width, so that they stand under each other. Its column is right-aligned too.</summary>
    public static TextBlock NumberCell(string text, bool isStrong = false)
    {
        var block = TextCell(text, isStrong: isStrong);
        block.HorizontalAlignment = HorizontalAlignment.Right;
        block.FontFeatures = [FontFeature.Parse("tnum")];
        return block;
    }

    /// <summary>True when the text contains the search, without regard to case: what the search of a list asks of each of its fields.</summary>
    public static bool Has(string? text, string search) => text?.Contains(search, StringComparison.CurrentCultureIgnoreCase) == true;

    /// <summary>The words of a cell, for a screen reader: the name it was given, its text, or the words of its parts.</summary>
    internal static string WordsOf(Control cell)
    {
        if (AutomationProperties.GetName(cell) is { Length: > 0 } name)
        {
            return name;
        }

        return cell switch
        {
            { IsVisible: false } => string.Empty,
            TextBlock block => block.Text ?? string.Empty,
            Panel panel => string.Join(", ", panel.Children.Select(WordsOf).Where(w => w.Length > 0)),
            Decorator { Child: { } child } => WordsOf(child),
            ContentControl { Content: Control content } => WordsOf(content),
            ContentControl { Content: string text } => text,
            _ => string.Empty,
        };
    }
}

/// <summary>
/// A table in a card (LIST-02, TABLE-01): a row of headings on the second surface, then the entries. Only the rows that are seen are made. A row is chosen by a click or the arrow keys and
/// drawn as a tint with a line of the accent all around (COLOR-08); a double click or Enter opens it (<see cref="ItemActivated"/>). The toolbar above and the actions and the pager below belong
/// to the page (<see cref="MatPage"/>). Before the first <see cref="SetItems"/> it is blank: a list that is still loading is not an empty one (A11Y-10). The look is the control themes <c>MatTable</c>, <c>MatTableHead</c>, <c>MatTableHeading</c> and <c>MatTableRow</c>.
/// </summary>
public sealed class MatTable<T> : Border
    where T : class
{
    private readonly List<Column> _columns = [];
    private readonly Grid _headings = new();
    private readonly TextBlock _empty = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        TextAlignment = TextAlignment.Center,
        Margin = new Thickness(MatTokens.Size.Space5, MatTokens.Size.Space8),
        IsVisible = false,
    };

    private readonly Action _handFocusOnLater;
    private bool _isSetting;

    /// <summary>An empty table; <paramref name="name"/> is what a screen reader calls it ("Invoices").</summary>
    public MatTable(string name)
    {
        this.Themed("MatTable");
        List = new ListBox { Padding = new Thickness(6), ItemTemplate = new FuncDataTemplate<T>((item, _) => item is null ? new Panel() : Row(item), supportsRecycling: false) };
        List.Themed("MatList").Use(ItemsControl.ItemContainerThemeProperty, "MatTableRow");
        AutomationProperties.SetName(List, name);
        List.SelectionChanged += (_, _) =>
        {
            if (!_isSetting)
            {
                List.AutoScrollToSelectedItem = true; // SetItems may have turned it off
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        };
        List.DoubleTapped += (_, e) =>
        {
            // not on the scroll bar or below the last row
            if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null)
            {
                Activate(e);
            }
        };
        List.KeyDown += (_, e) =>
        {
            if (e is { Key: Key.Enter, KeyModifiers: KeyModifiers.None })
            {
                Activate(e);
            }
        };
        _empty.Themed("MatText.Muted");
        _empty.Text = MatText.Get("list.empty");
        var head = new Border { Child = _headings }.Themed("MatTableHead");
        Child = new DockPanel { Children = { head.Docked(Dock.Top), new Panel { Children = { List, _empty } } } };
        _handFocusOnLater = this.HandFocusOnLater(method => FocusInPlace(method, PlaceAwayFromChosen()));
    }

    /// <summary>
    /// Another entry is chosen, or none. <see cref="SetItems"/> raises it once, and only when the chosen entry is another one than before: the same entry (the same key, or the same object when it was
    /// given no <c>keyOf</c>) loaded again raises nothing, so a page that shows its details draws them again itself.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>An entry was opened: a double click on its row, or Enter.</summary>
    public event EventHandler<T>? ItemActivated;

    /// <summary>The list of the rows (to set the focus into it, for tests).</summary>
    public ListBox List { get; }

    /// <summary>The chosen entry, or null.</summary>
    public T? SelectedItem
    {
        get => List.SelectedItem as T;
        set => List.SelectedItem = value;
    }

    /// <summary>How many rows there are.</summary>
    public int ItemCount => List.ItemCount;

    /// <summary>What the table says when it has no rows ("No invoices in this quarter"); "No entries" when the page says nothing.</summary>
    public string EmptyText
    {
        get => _empty.Text ?? string.Empty;
        set => _empty.Text = value;
    }

    /// <summary>True while the table has no rows and says so; false before the first <see cref="SetItems"/>.</summary>
    public bool IsEmptyTextVisible => _empty.IsVisible;

    /// <summary>
    /// Adds a column: its heading, its width (<c>2*</c>, <c>120</c>; never <c>Auto</c>, every row is measured on its own) and the cell of an entry. A right-aligned column is for numbers. The
    /// columns are added once, before the first <see cref="SetItems"/>.
    /// </summary>
    public MatTable<T> AddColumn(string header, string width, Func<T, Control> cell, bool alignRight = false)
    {
        var column = new Column(GridLength.Parse(width), cell, alignRight);
        if (column.Width.IsAuto)
        {
            throw new ArgumentException("A column has a width of its own or a share (120, 2*): the rows are measured one by one and would not stand under each other.", nameof(width));
        }

        _columns.Add(column);
        _headings.ColumnDefinitions.Add(new ColumnDefinition(column.Width));
        var heading = new TextBlock { Text = header, Margin = Gap(_columns.Count - 1), HorizontalAlignment = alignRight ? HorizontalAlignment.Right : HorizontalAlignment.Left };
        _headings.Children.Add(heading.Themed("MatTableHeading").Cell(0, _columns.Count - 1));
        return this;
    }

    /// <summary>
    /// The entries. The one of <paramref name="preferredKey"/> is chosen when it is there; else the chosen one stays chosen when it is still there (found by <paramref name="keyOf"/>, so a list
    /// that was loaded again keeps it; without it the object itself is looked for); else the first, or none without <paramref name="selectFirst"/>. The table takes a copy of the list, so a program
    /// may change its own and give it again. When the focus was in the table, it is on the chosen row afterwards. While the same entry stays chosen and the person has scrolled away from its row,
    /// the list stays where it is.
    /// </summary>
    public void SetItems(IReadOnlyList<T> items, Func<T, object>? keyOf = null, bool selectFirst = true, object? preferredKey = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        var before = SelectedItem;
        var key = before is null ? null : keyOf?.Invoke(before);
        bool IsBefore(T? item) => keyOf is null || item is null || before is null ? ReferenceEquals(item, before) : Equals(keyOf(item), key);
        var preferred = preferredKey is null || keyOf is null ? null : items.FirstOrDefault(item => Equals(keyOf(item), preferredKey));
        var chosen = preferred ?? items.FirstOrDefault(IsBefore) ?? (selectFirst ? items.FirstOrDefault() : null);
        var isAnother = !IsBefore(chosen);
        var place = isAnother ? null : PlaceAwayFromChosen();
        var focus = this.FocusWithin();
        List.Focusable = false; // its rows take the focus, the list itself only while it has none (FocusChosen)
        _isSetting = true;
        try
        {
            if (place is not null)
            {
                List.AutoScrollToSelectedItem = false; // an entry above the chosen one would be enough to go there
            }

            List.ItemsSource = items.ToArray(); // the same list again would change nothing
            List.SelectedItem = chosen;
        }
        finally
        {
            _isSetting = false;
        }

        if (place is null)
        {
            List.AutoScrollToSelectedItem = true;
        }

        _empty.IsVisible = items.Count == 0;
        if (focus is { } method)
        {
            FocusInPlace(method, place);
        }
        else
        {
            _handFocusOnLater();
        }

        if (isAnother)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Gives the focus to the chosen row (to the first one when none is chosen, to the list itself when it has no rows): where the focus belongs when the control that had it goes away, a pager for
    /// example whose list has only one page left (A11Y-09).
    /// </summary>
    public void FocusChosen(NavigationMethod method = NavigationMethod.Unspecified)
    {
        if (ItemCount == 0)
        {
            List.Focusable = true;
            List.Focus(method);
            return;
        }

        var index = Math.Max(0, List.SelectedIndex);
        List.UpdateLayout(); // the rows are made there
        List.ScrollIntoView(index);
        List.ContainerFromIndex(index)?.Focus(method);
    }

    /// <summary>Where the list is scrolled to while the chosen row cannot be seen as a whole, else null: the place that a refresh keeps.</summary>
    private Vector? PlaceAwayFromChosen()
    {
        if (List.Scroll is not ScrollViewer scroll)
        {
            return null; // not drawn yet
        }

        var row = List.ContainerFromIndex(List.SelectedIndex);
        var isSeen = row?.TranslatePoint(default, scroll) is { } top && top.Y > -0.5 && top.Y + row.Bounds.Height < scroll.Viewport.Height + 0.5;
        return isSeen ? null : scroll.Offset;
    }

    /// <summary>Gives the focus to the chosen row; with a <paramref name="place"/> the list stays there instead of going to the row.</summary>
    private void FocusInPlace(NavigationMethod method, Vector? place)
    {
        FocusChosen(method);
        if (place is { } offset && List.Scroll is { } scroll)
        {
            scroll.Offset = offset;
        }
    }

    private Grid Row(T item)
    {
        var row = new Grid();
        for (var index = 0; index < _columns.Count; index++)
        {
            var column = _columns[index];
            row.ColumnDefinitions.Add(new ColumnDefinition(column.Width));
            var cell = column.Cell(item);
            cell.Margin = Gap(index);
            cell.VerticalAlignment = VerticalAlignment.Center;
            if (column.AlignRight)
            {
                cell.HorizontalAlignment = HorizontalAlignment.Right;
            }

            row.Children.Add(cell.Cell(0, index));
        }

        // a row is one item for a screen reader: it hears the words of its cells
        row.AttachedToVisualTree += (_, _) =>
        {
            if (row.FindAncestorOfType<ListBoxItem>() is { } container)
            {
                AutomationProperties.SetName(container, MatTable.WordsOf(row));
            }
        };
        return row;
    }

    /// <summary>The room between two columns: at the left of every column but the first, so that the last one ends at the edge.</summary>
    private static Thickness Gap(int column) => new(column == 0 ? 0 : MatTokens.Size.Space4, 0, 0, 0);

    private void Activate(RoutedEventArgs e)
    {
        if (SelectedItem is { } item)
        {
            e.Handled = true;
            ItemActivated?.Invoke(this, item);
        }
    }

    private sealed record Column(GridLength Width, Func<T, Control> Cell, bool AlignRight);
}
