using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>
/// The pager below a list (LIST-06): "51–100 of 1,204" and, when there is more than one page, the buttons to the previous and the next page around "Page 2 of 25". A click raises
/// <see cref="PageChanged"/>; the program loads that page and calls <see cref="Show"/>.
/// </summary>
public sealed class MatPager : StackPanel
{
    private readonly TextBlock _range = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _position = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0), TextAlignment = TextAlignment.Center };
    private readonly bool _hideWhenSingle;

    /// <summary>A pager; <paramref name="hideWhenSingle"/> hides it as long as everything stands on one page.</summary>
    public MatPager(bool hideWhenSingle = false)
    {
        _hideWhenSingle = hideWhenSingle;
        Orientation = Orientation.Horizontal;
        Spacing = 4;
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Center;
        _range.Themed("MatText.Muted").TextWrapping = TextWrapping.NoWrap;
        _range.Margin = new Thickness(0, 0, 8, 0);
        _position.Themed("MatText.Muted").TextWrapping = TextWrapping.NoWrap;
        PreviousButton = IconButton("chevron-left", MatText.Get("pager.previous"));
        NextButton = IconButton("chevron-right", MatText.Get("pager.next"));
        PreviousButton.Click += (_, _) => GoTo(PageIndex - 1);
        NextButton.Click += (_, _) => GoTo(PageIndex + 1);
        Children.Add(_range);
        Children.Add(PreviousButton);
        Children.Add(_position);
        Children.Add(NextButton);
        Show(0, 1, 0, 1);
    }

    /// <summary>The person chose another page: its index, from 0.</summary>
    public event EventHandler<int>? PageChanged;

    /// <summary>The page shown, from 0.</summary>
    public int PageIndex { get; private set; }

    /// <summary>How many pages there are, at least 1.</summary>
    public int PageCount { get; private set; } = 1;

    /// <summary>How many entries there are on all pages.</summary>
    public int TotalCount { get; private set; }

    /// <summary>The button to the previous page.</summary>
    public Button PreviousButton { get; }

    /// <summary>The button to the next page.</summary>
    public Button NextButton { get; }

    /// <summary>"Page 2 of 25".</summary>
    public string PositionText => _position.Text ?? string.Empty;

    /// <summary>"51–100 of 1,204".</summary>
    public string RangeText => _range.Text ?? string.Empty;

    /// <summary>Shows where the list is: the page from 0, how many pages, how many entries on all of them, and how many on one.</summary>
    public void Show(int pageIndex, int pageCount, int totalCount, int pageSize)
    {
        PageCount = Math.Max(1, pageCount);
        PageIndex = Math.Clamp(pageIndex, 0, PageCount - 1);
        TotalCount = Math.Max(0, totalCount);
        var from = ((long)PageIndex * pageSize) + 1;
        var to = Math.Min(TotalCount, ((long)PageIndex + 1) * pageSize);
        _range.Text = TotalCount == 0 ? MatText.Get("list.empty") : MatText.Format("pager.range", MatText.Number(from), MatText.Number(to), MatText.Number(TotalCount));
        _position.Text = MatText.Format("pager.position", MatText.Number(PageIndex + 1), MatText.Number(PageCount));
        PreviousButton.IsEnabled = PageIndex > 0;
        NextButton.IsEnabled = PageIndex < PageCount - 1;
        var isPaged = PageCount > 1;
        PreviousButton.IsVisible = _position.IsVisible = NextButton.IsVisible = isPaged;
        IsVisible = isPaged || !_hideWhenSingle;
    }

    private void GoTo(int pageIndex)
    {
        var index = Math.Clamp(pageIndex, 0, PageCount - 1);
        if (index != PageIndex)
        {
            PageChanged?.Invoke(this, index);
        }
    }

    private static Button IconButton(string icon, string name)
    {
        var button = new Button { Content = new MatIcon { Icon = icon } }.Themed("MatButton.Icon");
        AutomationProperties.SetName(button, name);
        ToolTip.SetTip(button, name);
        return button;
    }
}
