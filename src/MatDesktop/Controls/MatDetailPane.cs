using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>
/// The details of an entry beside its list (DESK-15, the <see cref="MatMasterDetail.Detail"/> of a <see cref="MatMasterDetail"/>): a head with what it is (<see cref="Kind"/>, "Invoice"), its
/// name (<see cref="Title"/>), Open and Close, and below it sections that scroll (<see cref="AddSection"/>). It only shows: an entry is changed on its own page, which Open leads to. Facts are
/// <see cref="MatFacts"/>, a state is a <see cref="MatStatePill"/>.
/// </summary>
public sealed class MatDetailPane : Border
{
    private readonly TextBlock _kind = new TextBlock { TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, IsVisible = false }.Themed("MatText.Muted").Use(TextBlock.FontSizeProperty, "Mat.FontSizeXs");
    private readonly TextBlock _title = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 2 }.Themed("MatText.SectionTitle");
    private readonly StackPanel _sections = new() { Spacing = MatTokens.Size.Space5 };
    private readonly ScrollViewer _scroll;
    private readonly Action _handFocusOnLater;

    /// <summary>An empty pane.</summary>
    public MatDetailPane()
    {
        AutomationProperties.SetHeadingLevel(_title, 2);
        OpenButton = new Button { Content = new MatIconLabel("edit", MatText.Get("detail.open")), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(MatTokens.Size.Space3, 0, 0, 0) };
        OpenButton.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        CloseButton = new Button { Content = new MatIcon { Icon = "x", Size = 18 }, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(MatTokens.Size.Space1, 0, 0, 0) }.Themed("MatButton.Icon");
        AutomationProperties.SetName(CloseButton, MatText.Get("detail.close"));
        ToolTip.SetTip(CloseButton, $"{MatText.Get("detail.close")} (Esc)\n{MatText.Get("detail.keys")}");
        CloseButton.Click += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);

        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _kind, _title } };
        var head = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"),
            Margin = new Thickness(MatTokens.Size.Space5, MatTokens.Size.Space5, MatTokens.Size.Space3, MatTokens.Size.Space4),
            Children = { words.Cell(0, 0), OpenButton.Cell(0, 1), CloseButton.Cell(0, 2) },
        };
        _sections.Margin = new Thickness(MatTokens.Size.Space5, 0, MatTokens.Size.Space5, MatTokens.Size.Space5);
        _scroll = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _sections };
        Child = new DockPanel { Children = { head.Docked(Dock.Top), _scroll } };
        _handFocusOnLater = _sections.HandFocusOnLater(FocusHead);
    }

    /// <summary>Open was pressed: the program shows the page of the entry.</summary>
    public event EventHandler? OpenRequested;

    /// <summary>Close was pressed: a <see cref="MatMasterDetail"/> closes the details itself.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>The button that leads to the page of the entry. A program without such a page hides it.</summary>
    public Button OpenButton { get; }

    /// <summary>The button that closes the details.</summary>
    public Button CloseButton { get; }

    /// <summary>What the entry is, in small muted letters above its name ("Invoice"); null or empty leaves it out.</summary>
    public string? Kind
    {
        get => _kind.Text;
        set
        {
            _kind.Text = value;
            _kind.IsVisible = !string.IsNullOrEmpty(value);
            RefreshName();
        }
    }

    /// <summary>The name of the entry ("RE-2026-0142"): two lines at most, the tooltip has it whole.</summary>
    public string Title
    {
        get => _title.Text ?? string.Empty;
        set
        {
            _title.Text = value;
            ToolTip.SetTip(_title, string.IsNullOrEmpty(value) ? null : value);
            RefreshName();
        }
    }

    /// <summary>The contents of the sections, in their order.</summary>
    public IReadOnlyList<Control> Sections => [.. _sections.Children.OfType<StackPanel>().Select(s => s.Children[^1])];

    /// <summary>Adds a section below the others: a quiet title (null for none) and its content, which only shows. Returns the pane, so the sections can be written one after the other.</summary>
    public MatDetailPane AddSection(string? title, Control content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var section = new StackPanel { Spacing = MatTokens.Size.Space1 };
        if (!string.IsNullOrEmpty(title))
        {
            var heading = new TextBlock { Text = title, FontWeight = FontWeight.SemiBold }.Themed("MatText.Muted");
            AutomationProperties.SetHeadingLevel(heading, 3);
            section.Children.Add(heading);
        }

        section.Children.Add(content);
        _sections.Children.Add(section);
        return this;
    }

    /// <summary>Takes the sections away, for another entry: the pane is at its top again. The focus that was in a section goes to the head.</summary>
    public void ClearSections()
    {
        var focus = _sections.FocusWithin();
        foreach (var section in _sections.Children.OfType<StackPanel>())
        {
            section.Children.Clear(); // a control of the program may come back in another section
        }

        _sections.Children.Clear();
        _scroll.Offset = default;
        if (focus is { } method)
        {
            FocusHead(method);
        }
        else
        {
            _handFocusOnLater();
        }
    }

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new PanePeer(this);

    private void FocusHead(NavigationMethod method) => (OpenButton is { IsVisible: true, IsEffectivelyEnabled: true } ? OpenButton : CloseButton).Focus(method);

    private void RefreshName() => AutomationProperties.SetName(this, string.IsNullOrEmpty(Kind) ? Title : $"{Kind} {Title}".TrimEnd());

    private sealed class PanePeer(MatDetailPane owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;
    }
}
