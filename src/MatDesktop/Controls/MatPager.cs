using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>
/// The pager below a list (LIST-06): "51–100 of 1,204" and, when there is more than one page, the buttons to the previous and the next page around "Page 2 of 25". A click raises
/// <see cref="PageChanged"/>; the program loads that page and calls <see cref="Show"/>. On the first and on the last page the button that leads nowhere looks and
/// reads as disabled and does nothing, but it keeps the focus (A11Y-07). Before the first <see cref="Show"/> the pager says nothing: a list that is still loading is not an empty one (A11Y-10).
/// </summary>
public sealed class MatPager : StackPanel
{
    private readonly TextBlock _range = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _position = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0), TextAlignment = TextAlignment.Center };
    private readonly MatPagerButton _previous = IconButton("chevron-left", MatText.Get("pager.previous"));
    private readonly MatPagerButton _next = IconButton("chevron-right", MatText.Get("pager.next"));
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
        _previous.Click += (_, _) => GoTo(PageIndex - 1);
        _next.Click += (_, _) => GoTo(PageIndex + 1);
        Children.Add(_range);
        Children.Add(_previous);
        Children.Add(_position);
        Children.Add(_next);
        Show(0, 1, 0, 1);
        _range.Text = null;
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
    public Button PreviousButton => _previous;

    /// <summary>The button to the next page.</summary>
    public Button NextButton => _next;

    /// <summary>"Page 2 of 25".</summary>
    public string PositionText => _position.Text ?? string.Empty;

    /// <summary>"51–100 of 1,204"; empty before the first <see cref="Show"/>.</summary>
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
        _previous.IsAtEnd = PageIndex == 0;
        _next.IsAtEnd = PageIndex == PageCount - 1;
        var isPaged = PageCount > 1;
        _previous.IsVisible = _position.IsVisible = _next.IsVisible = isPaged;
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

    private static MatPagerButton IconButton(string icon, string name)
    {
        var button = new MatPagerButton { Content = new MatIcon { Icon = icon } }.Themed("MatButton.Pager");
        AutomationProperties.SetName(button, name);
        ToolTip.SetTip(button, name);
        return button;
    }
}

/// <summary>
/// A button of the pager. Where it leads nowhere it is what <c>aria-disabled</c> is on the web: it looks disabled (the class <c>end</c> in the control theme <c>MatButton.Pager</c>), a screen
/// reader is told that it is, and a press does nothing. With <c>IsEnabled</c> false it would lose the focus, and Tab would start again at the top of the window (A11Y-07, A11Y-09).
/// </summary>
internal sealed class MatPagerButton : Button
{
    private bool _isAtEnd;

    /// <summary>True on the page from which the button leads nowhere.</summary>
    public bool IsAtEnd
    {
        get => _isAtEnd;
        set
        {
            _isAtEnd = value;
            Classes.Set("end", value);
            IsHitTestVisible = !value; // no tint, no hand and no tooltip under the pointer, as with a disabled button
        }
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(Button);

    /// <inheritdoc />
    protected override void OnClick()
    {
        if (!IsAtEnd)
        {
            base.OnClick();
        }
    }

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new PagerButtonPeer(this);

    private sealed class PagerButtonPeer(MatPagerButton owner) : ButtonAutomationPeer(owner)
    {
        protected override bool IsEnabledCore() => !owner.IsAtEnd && base.IsEnabledCore();
    }
}
