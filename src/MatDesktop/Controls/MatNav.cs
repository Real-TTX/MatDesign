using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MatDesktop;

/// <summary>
/// An item of the menu (DESK-04): an icon of the sprite and a label; the current one is a tint of the accent behind the whole item with the icon in the accent colour, never a bar
/// (COLOR-08). In a folded menu only the icon shows and the tooltip names it. A count (<see cref="Badge"/>) stands at the right end, on the rail it is a dot at the icon (DESK-13); the main
/// action has none (SHELL-19). The look is the control theme in <c>Themes/Controls.axaml</c>.
/// </summary>
[PseudoClasses(":current", ":folded", ":counted", ":warning", ":danger", ":primary")]
public sealed class MatNavItem : Button
{
    /// <summary>The name of the icon in the sprite.</summary>
    public static readonly StyledProperty<string?> IconProperty = AvaloniaProperty.Register<MatNavItem, string?>(nameof(Icon));

    /// <summary>The label.</summary>
    public static readonly StyledProperty<string> LabelProperty = AvaloniaProperty.Register<MatNavItem, string>(nameof(Label), string.Empty);

    /// <summary>The shortcut that opens the page, named in the tooltip (<c>Ctrl+1</c>).</summary>
    public static readonly StyledProperty<string?> ShortcutProperty = AvaloniaProperty.Register<MatNavItem, string?>(nameof(Shortcut));

    /// <summary>True for the page that is shown.</summary>
    public static readonly StyledProperty<bool> IsCurrentProperty = AvaloniaProperty.Register<MatNavItem, bool>(nameof(IsCurrent));

    /// <summary>True while the menu is folded to a rail.</summary>
    public static readonly StyledProperty<bool> IsFoldedProperty = AvaloniaProperty.Register<MatNavItem, bool>(nameof(IsFolded));

    /// <summary>The count at the right end of the item (null or 0 shows none).</summary>
    public static readonly StyledProperty<int?> BadgeProperty = AvaloniaProperty.Register<MatNavItem, int?>(nameof(Badge));

    /// <summary>The tone of the count.</summary>
    public static readonly StyledProperty<MatTone> BadgeToneProperty = AvaloniaProperty.Register<MatNavItem, MatTone>(nameof(BadgeTone));

    /// <summary>The count in words, for a screen reader and the tooltip of the rail.</summary>
    public static readonly StyledProperty<string?> BadgeNameProperty = AvaloniaProperty.Register<MatNavItem, string?>(nameof(BadgeName));

    /// <summary>True for the main action of the program.</summary>
    public static readonly StyledProperty<bool> IsPrimaryActionProperty = AvaloniaProperty.Register<MatNavItem, bool>(nameof(IsPrimaryAction));

    /// <summary>The count as it is drawn.</summary>
    public static readonly DirectProperty<MatNavItem, string?> BadgeTextProperty = AvaloniaProperty.RegisterDirect<MatNavItem, string?>(nameof(BadgeText), item => item.BadgeText);

    private string? _badgeText;

    static MatNavItem()
    {
        BadgeProperty.Changed.AddClassHandler<MatNavItem>((item, _) => item.Refresh());
        BadgeToneProperty.Changed.AddClassHandler<MatNavItem>((item, _) => item.Refresh());
        BadgeNameProperty.Changed.AddClassHandler<MatNavItem>((item, _) => item.Refresh());
        IsPrimaryActionProperty.Changed.AddClassHandler<MatNavItem>((item, _) => item.Refresh());
        IsCurrentProperty.Changed.AddClassHandler<MatNavItem>((item, _) => item.Refresh());
        IsFoldedProperty.Changed.AddClassHandler<MatNavItem>((item, _) => item.Refresh());
        LabelProperty.Changed.AddClassHandler<MatNavItem>((item, _) => item.Refresh());
        ShortcutProperty.Changed.AddClassHandler<MatNavItem>((item, _) => item.Refresh());
    }

    /// <summary>An item without a label.</summary>
    public MatNavItem()
    {
        Refresh();
    }

    /// <summary>An item with an icon and a label.</summary>
    public MatNavItem(string icon, string label, string? shortcut = null)
    {
        Icon = icon;
        Label = label;
        Shortcut = shortcut;
        Refresh();
    }

    /// <summary>The key of the entry the item was drawn from (<see cref="MatNav.Model"/>), or null.</summary>
    public string? Key { get; init; }

    /// <summary>The name of the icon in the sprite.</summary>
    public string? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>The label.</summary>
    public string Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>The shortcut, for the tooltip.</summary>
    public string? Shortcut
    {
        get => GetValue(ShortcutProperty);
        set => SetValue(ShortcutProperty, value);
    }

    /// <summary>True for the page that is shown.</summary>
    public bool IsCurrent
    {
        get => GetValue(IsCurrentProperty);
        set => SetValue(IsCurrentProperty, value);
    }

    /// <summary>True while the menu is folded.</summary>
    public bool IsFolded
    {
        get => GetValue(IsFoldedProperty);
        set => SetValue(IsFoldedProperty, value);
    }

    /// <summary>The count at the right end of the item, on the rail a dot at the icon; null or 0 shows none, and the main action never shows one (SHELL-19).</summary>
    public int? Badge
    {
        get => GetValue(BadgeProperty);
        set => SetValue(BadgeProperty, value);
    }

    /// <summary>The tone of the count: <see cref="MatTone.Warning"/> and <see cref="MatTone.Danger"/> are tinted, every other is grey.</summary>
    public MatTone BadgeTone
    {
        get => GetValue(BadgeToneProperty);
        set => SetValue(BadgeToneProperty, value);
    }

    /// <summary>The count in words (<c>3 overdue</c>): the item is read as "Invoices, 3 overdue". Null reads the number.</summary>
    public string? BadgeName
    {
        get => GetValue(BadgeNameProperty);
        set => SetValue(BadgeNameProperty, value);
    }

    /// <summary>True fills the item with the accent: the main action of the program, the first item of its menu (SHELL-19).</summary>
    public bool IsPrimaryAction
    {
        get => GetValue(IsPrimaryActionProperty);
        set => SetValue(IsPrimaryActionProperty, value);
    }

    /// <summary>The count as it is drawn, above 99 <c>99+</c> (SHELL-14), or null when there is none. The name and the tooltip say the whole number.</summary>
    public string? BadgeText
    {
        get => _badgeText;
        private set => SetAndRaise(BadgeTextProperty, ref _badgeText, value);
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(MatNavItem);

    private void Refresh()
    {
        BadgeText = Badge switch
        {
            _ when IsPrimaryAction => null, // SHELL-19: it carries no badge, and a tint could not be read on the accent
            null or <= 0 => null,
            > 99 => "99+", // as in the menu of the web (SHELL-14)
            _ => Badge.Value.ToString(CultureInfo.InvariantCulture),
        };
        PseudoClasses.Set(":current", IsCurrent);
        PseudoClasses.Set(":folded", IsFolded);
        PseudoClasses.Set(":counted", BadgeText is not null);
        PseudoClasses.Set(":warning", BadgeText is not null && BadgeTone == MatTone.Warning);
        PseudoClasses.Set(":danger", BadgeText is not null && BadgeTone == MatTone.Danger);
        PseudoClasses.Set(":primary", IsPrimaryAction);

        // a dot says nothing on its own (COLOR-04): the name and the tooltip of the rail have the count in words
        var name = BadgeText is null ? Label : $"{Label}, {(string.IsNullOrWhiteSpace(BadgeName) ? MatText.Number(Badge ?? 0) : BadgeName)}";
        AutomationProperties.SetName(this, name);
        var tip = IsFolded ? name : Label;
        ToolTip.SetTip(this, string.IsNullOrEmpty(Shortcut) ? (IsFolded ? tip : null) : $"{tip} ({Shortcut})");
    }
}

/// <summary>A group of the menu of a <see cref="MatNavModel"/>: its title and its items. On the rail the title is a line. A screen reader hears the title when it comes into the group.</summary>
internal sealed class MatNavGroup : StackPanel
{
    private readonly TextBlock _title = new TextBlock().Themed("MatNav.GroupTitle");
    private readonly Border _line = new Border { Height = 1, Margin = new Thickness(12, 8), IsVisible = false }.Use(Border.BackgroundProperty, "Mat.Border");

    public MatNavGroup(string? title)
    {
        Spacing = 2;
        Title = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
        if (Title is not null)
        {
            _title.Text = Title;
            AutomationProperties.SetName(this, Title);
            AutomationProperties.SetAccessibilityView(_title, AccessibilityView.Raw); // the group is named by it: not read a second time
            Children.Add(new Panel { Children = { _title, _line } });
        }
    }

    /// <summary>The title, or null for the entries above the first group.</summary>
    public string? Title { get; }

    /// <summary>True while the title is a line.</summary>
    public bool IsFolded
    {
        get => _line.IsVisible;
        set
        {
            _title.IsVisible = !value;
            _line.IsVisible = value;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new GroupPeer(this);

    private sealed class GroupPeer(MatNavGroup owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    }
}

/// <summary>
/// The menu of a main window (DESK-04, the menu of the web shell SHELL-01): the items with an icon and a label, a line, Settings as an item of its own below them, and at the foot the version
/// (<c>Version 1.4.2 · release</c>, SETUP-07) as a link that opens About (<see cref="AboutRequested"/>) and the button that folds the menu to a rail of 68 px and back
/// (<see cref="IsFolded"/>, <see cref="FoldChanged"/>: the program remembers it; <see cref="FoldShortcut"/> names its key). Above the version the program's own <see cref="Foot"/> and, while an update waits,
/// a link to it (<see cref="UpdateVersion"/>). The open menu is 248 px wide, 210 px in a window narrower than 900 px.
/// <para>A program with many pages gives the menu as data (<see cref="Model"/>, DESK-13): groups with a title and counts (<see cref="SetBadge"/>), and its entries below the line. The groups scroll
/// when the window is low, the entries below the line stay. Then <see cref="EntryInvoked"/> says which entry was chosen, and <see cref="Items"/> and <see cref="Settings"/> are not shown.</para>
/// </summary>
public sealed class MatNav : Border
{
    /// <summary>The width of the open menu.</summary>
    public const double OpenWidth = 248;

    /// <summary>The width of the open menu in a narrow window.</summary>
    public const double NarrowWidth = 210;

    /// <summary>The width of the folded menu, a rail of icons (12 + 44 + 12).</summary>
    public const double RailWidth = 68;

    /// <summary>A window narrower than this narrows the open menu.</summary>
    public const double NarrowWindow = 900;

    /// <summary>True while the menu is folded to a rail of icons.</summary>
    public static readonly StyledProperty<bool> IsFoldedProperty = AvaloniaProperty.Register<MatNav, bool>(nameof(IsFolded));

    /// <summary>The name of the program, for "About &lt;App&gt;".</summary>
    public static readonly StyledProperty<string> AppNameProperty = AvaloniaProperty.Register<MatNav, string>(nameof(AppName), string.Empty);

    /// <summary>The version number.</summary>
    public static readonly StyledProperty<string> VersionProperty = AvaloniaProperty.Register<MatNav, string>(nameof(Version), "0.0.0");

    /// <summary>The channel (release, nightly, local).</summary>
    public static readonly StyledProperty<string> ChannelProperty = AvaloniaProperty.Register<MatNav, string>(nameof(Channel), MatVersion.Release);

    /// <summary>What the program shows at the foot above the version (a card, the state of a connection), or null.</summary>
    public static readonly StyledProperty<Control?> FootProperty = AvaloniaProperty.Register<MatNav, Control?>(nameof(Foot));

    /// <summary>The version of an update that waits (SETUP-06), or null: then a link above the version says so.</summary>
    public static readonly StyledProperty<string?> UpdateVersionProperty = AvaloniaProperty.Register<MatNav, string?>(nameof(UpdateVersion));

    /// <summary>The shortcut that folds and opens the menu (<c>Ctrl+B</c>), named in the tooltip of the fold button (DESK-07), or null.</summary>
    public static readonly StyledProperty<string?> FoldShortcutProperty = AvaloniaProperty.Register<MatNav, string?>(nameof(FoldShortcut));

    /// <summary>The menu as data, or null for a menu of <see cref="Items"/> and <see cref="Settings"/>.</summary>
    public static readonly StyledProperty<MatNavModel?> ModelProperty = AvaloniaProperty.Register<MatNav, MatNavModel?>(nameof(Model));

    private readonly StackPanel _items = new() { Spacing = 2 };
    private readonly Border _line = new() { Height = 1, Margin = new Thickness(12, 8, 12, 8) };
    private readonly ContentControl _settingsHost = new();
    private readonly ContentControl _footHost = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _versionText = new() { TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap };
    private readonly Button _version = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _updateText = new() { TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button _update = new() { HorizontalAlignment = HorizontalAlignment.Left, IsVisible = false, Margin = new Thickness(0, 0, 0, 6) };
    private readonly Button _fold = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Grid _foot = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto") };
    private readonly StackPanel _top;
    private readonly StackPanel _groups = new() { Spacing = 2 };
    private readonly ScrollViewer _groupsHost;
    private readonly StackPanel _bottom = new() { Spacing = 2 };
    private readonly StackPanel _bottomHost;
    private readonly List<MatNavItem> _entries = [];
    private readonly Action _handFocusOnLater;
    private string? _currentKey;
    private string? _focusedKey; // the entry that has the focus, or had it when the focus left the menu; null for another button of the menu
    private TopLevel? _topLevel;
    private MatNavItem? _settings;
    private double _windowWidth = 1180;

    static MatNav()
    {
        IsFoldedProperty.Changed.AddClassHandler<MatNav>((nav, e) => nav.OnFolded(e));
        AppNameProperty.Changed.AddClassHandler<MatNav>((nav, _) => nav.Refresh());
        VersionProperty.Changed.AddClassHandler<MatNav>((nav, _) => nav.Refresh());
        ChannelProperty.Changed.AddClassHandler<MatNav>((nav, _) => nav.Refresh());
        UpdateVersionProperty.Changed.AddClassHandler<MatNav>((nav, _) => nav.Refresh());
        FoldShortcutProperty.Changed.AddClassHandler<MatNav>((nav, _) => nav.Refresh());
        FootProperty.Changed.AddClassHandler<MatNav>((nav, e) => nav._footHost.Content = e.NewValue);
        ModelProperty.Changed.AddClassHandler<MatNav>((nav, _) => nav.RebuildModel());
    }

    /// <summary>An empty menu: add <see cref="Items"/> and <see cref="Settings"/>.</summary>
    public MatNav()
    {
        BorderThickness = new Thickness(0, 0, 1, 0);
        this.Use(BackgroundProperty, "Mat.NavBg");
        this.Use(BorderBrushProperty, "Mat.Border");
        _line.Use(Border.BackgroundProperty, "Mat.Border");
        _version.Themed("MatButton.Link");
        _update.Themed("MatButton.Link");
        _fold.Themed("MatButton.Icon");
        _version.Content = _versionText;
        _update.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { new MatIcon { Icon = "download", Size = 16 }, _updateText },
        };
        _version.Click += (_, _) => AboutRequested?.Invoke(this, EventArgs.Empty);
        _update.Click += (_, _) => UpdateRequested?.Invoke(this, EventArgs.Empty);
        _fold.Click += (_, _) => IsFolded = !IsFolded;
        Grid.SetColumn(_fold, 1);
        _foot.Children.Add(_version);
        _foot.Children.Add(_fold);

        _top = new StackPanel { Children = { _items, _line, _settingsHost } };

        // the menu of a model: its groups scroll (the bar in the margin of the menu, beside the items), its entries below the line stay above the foot
        _groupsHost = new ScrollViewer
        {
            Content = _groups,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Margin = new Thickness(0, 0, -10, 0),
            Padding = new Thickness(0, 0, 10, 0),
            IsVisible = false,
        };
        _bottomHost = new StackPanel { Children = { Line(), _bottom, Line() }, IsVisible = false };

        var bottom = new StackPanel { Children = { _bottomHost, _footHost, _update, _foot } };
        var dock = new DockPanel { Margin = new Thickness(12, 16, 12, 12) };
        DockPanel.SetDock(bottom, Dock.Bottom);
        dock.Children.Add(bottom);
        dock.Children.Add(new Panel { Children = { _top, _groupsHost } });
        Child = dock;

        Items.CollectionChanged += (_, _) => RebuildItems();
        AddHandler(GotFocusEvent, (_, e) => _focusedKey = (e.Source as MatNavItem)?.Key, RoutingStrategies.Bubble, handledEventsToo: true);
        _handFocusOnLater = this.HandFocusOnLater(FocusEntry);
        Refresh();
    }

    /// <summary>An item of <see cref="Items"/> or <see cref="Settings"/> was chosen (by click, Enter or Space); it is the current one now.</summary>
    public event EventHandler<MatNavItem>? ItemInvoked;

    /// <summary>
    /// An entry of the <see cref="Model"/> was chosen (by click, Enter or Space): its key. It is the current one now; a program that did not go there (a form with changes, a page in the browser)
    /// sets <see cref="CurrentKey"/> back.
    /// </summary>
    public event EventHandler<string>? EntryInvoked;

    /// <summary>The version at the foot was chosen: open About (a page of the main window).</summary>
    public event EventHandler? AboutRequested;

    /// <summary>The link of the waiting update was chosen (<see cref="UpdateVersion"/>): show where it is installed (About or the settings of updates).</summary>
    public event EventHandler? UpdateRequested;

    /// <summary>
    /// What the program shows at the foot of the menu above the version: a card with a setting, the state of a connection. It stays while the menu is folded; the program shows
    /// the part of it that fits a rail of 68 px (<see cref="FoldChanged"/>).
    /// </summary>
    public Control? Foot
    {
        get => GetValue(FootProperty);
        set => SetValue(FootProperty, value);
    }

    /// <summary>
    /// The version of an update that waits (SETUP-06), or null. While it is set a link with the download icon stands above the version (<c>Update to 1.5.0</c>; folded the icon with
    /// the words as its tooltip) and raises <see cref="UpdateRequested"/>.
    /// </summary>
    public string? UpdateVersion
    {
        get => GetValue(UpdateVersionProperty);
        set => SetValue(UpdateVersionProperty, value);
    }

    /// <summary>The shortcut that folds and opens the menu (<c>Ctrl+B</c>, on macOS with the command key), named in the tooltip of the fold button (DESK-07); the program handles the key.</summary>
    public string? FoldShortcut
    {
        get => GetValue(FoldShortcutProperty);
        set => SetValue(FoldShortcutProperty, value);
    }

    /// <summary>The menu was folded or opened (the value is <see cref="IsFolded"/>): remember it for the next start.</summary>
    public event EventHandler<bool>? FoldChanged;

    /// <summary>The items of the menu above the line, in their order.</summary>
    public AvaloniaList<MatNavItem> Items { get; } = [];

    /// <summary>The item Settings below the line, or null (DESK-04: Settings is an item of its own below the others).</summary>
    public MatNavItem? Settings
    {
        get => _settings;
        set
        {
            if (_settings is not null)
            {
                _settings.Click -= OnItemClick;
            }

            _settings = value;
            if (_settings is not null)
            {
                _settings.Click += OnItemClick;
                _settings.IsFolded = IsFolded;
            }

            _settingsHost.Content = _settings;
            _line.IsVisible = _settings is not null && Items.Count > 0;
        }
    }

    /// <summary>
    /// The menu as data (DESK-13): the groups with their entries and counts, and the entries below the line. Setting it draws the menu again; the current entry stays the current one by its key
    /// (<see cref="CurrentKey"/>), the focus stays on its entry, and every count is the one of the new model. While it is set, <see cref="Items"/> and <see cref="Settings"/> are not shown; null shows them again.
    /// </summary>
    public MatNavModel? Model
    {
        get => GetValue(ModelProperty);
        set => SetValue(ModelProperty, value);
    }

    /// <summary>
    /// The key of the current entry of the <see cref="Model"/>, or null. A key that the model does not have marks no entry and is kept: a model set later that has it shows it as the current one.
    /// Setting it raises no event; in a low window the groups scroll to the entry.
    /// </summary>
    public string? CurrentKey
    {
        get => _currentKey;
        set
        {
            var isAnother = _currentKey != value;
            _currentKey = value;
            MarkCurrentEntry();
            if (isAnother)
            {
                Reveal(Find(value));
            }
        }
    }

    /// <summary>The items drawn from the <see cref="Model"/>, in the order of the menu (for tests).</summary>
    public IReadOnlyList<MatNavItem> Entries => _entries;

    /// <summary>The title bar whose brand follows the width of the menu (its middle stands over the page) and shows only the logo while the menu is folded.</summary>
    public MatTitleBar? TitleBar { get; set; }

    /// <summary>True while the menu is folded to a rail.</summary>
    public bool IsFolded
    {
        get => GetValue(IsFoldedProperty);
        set => SetValue(IsFoldedProperty, value);
    }

    /// <summary>The name of the program.</summary>
    public string AppName
    {
        get => GetValue(AppNameProperty);
        set => SetValue(AppNameProperty, value);
    }

    /// <summary>The version number.</summary>
    public string Version
    {
        get => GetValue(VersionProperty);
        set => SetValue(VersionProperty, value);
    }

    /// <summary>The channel.</summary>
    public string Channel
    {
        get => GetValue(ChannelProperty);
        set => SetValue(ChannelProperty, value);
    }

    /// <summary>The button with the version (for tests).</summary>
    public Button VersionButton => _version;

    /// <summary>The button that folds and opens the menu (for tests).</summary>
    public Button FoldButton => _fold;

    /// <summary>The link of a waiting update (for tests).</summary>
    public Button UpdateButton => _update;

    /// <summary>The text of the version as it is shown, <c>Version 1.4.2 · release</c> (trimmed with an ellipsis where the menu is too narrow; the tooltip has all of it).</summary>
    public string VersionText => MatVersion.Format(Version, Channel);

    /// <summary>The current item, or null.</summary>
    public MatNavItem? Current => Shown.FirstOrDefault(i => i.IsCurrent);

    /// <summary>The items the menu shows now: the entries of the model, or the items and Settings.</summary>
    private IEnumerable<MatNavItem> Shown => Model is null ? Items.Append(_settings).OfType<MatNavItem>() : _entries;

    /// <summary>Makes <paramref name="item"/> the current item (the others are not).</summary>
    public void Select(MatNavItem? item)
    {
        if (Model is not null)
        {
            _currentKey = item?.Key;
        }

        foreach (var each in Shown)
        {
            each.IsCurrent = each == item;
        }
    }

    /// <summary>The item drawn from the entry of a key of the <see cref="Model"/>, or null.</summary>
    public MatNavItem? Find(string? key) => key is null ? null : _entries.FirstOrDefault(i => string.Equals(i.Key, key, StringComparison.Ordinal));

    /// <summary>
    /// Changes the count of an entry of the <see cref="Model"/> without drawing the menu again: the number (null or 0 takes it away), its tone and the count in words (<c>3 overdue</c>,
    /// <see cref="MatNavEntry.BadgeName"/>; null reads the number). False when the menu has no entry of this key: a count may come late, for a module that is gone.
    /// </summary>
    public bool SetBadge(string key, int? count, MatTone tone = MatTone.Muted, string? name = null)
    {
        if (Find(key) is not { } item)
        {
            return false;
        }

        item.Badge = count;
        item.BadgeTone = tone;
        item.BadgeName = name;
        return true;
    }

    /// <summary>The width of the menu for a window of <paramref name="windowWidth"/>: the rail when folded, 210 in a narrow window, 248 otherwise.</summary>
    public static double WidthFor(bool folded, double windowWidth) => folded ? RailWidth : windowWidth < NarrowWindow ? NarrowWidth : OpenWidth;

    /// <summary>Sets the width for a window of this width (the menu follows its window by itself once it is in one).</summary>
    public void ApplyWindowWidth(double windowWidth)
    {
        _windowWidth = windowWidth;
        Width = WidthFor(IsFolded, windowWidth);
        if (TitleBar is not null)
        {
            TitleBar.BrandWidth = Width;
            TitleBar.IsNameVisible = !IsFolded || OperatingSystem.IsMacOS();
        }
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
        {
            _topLevel.SizeChanged += OnTopLevelSizeChanged;
            ApplyWindowWidth(_topLevel.ClientSize.Width > 0 ? _topLevel.ClientSize.Width : _windowWidth);
        }

        Reveal(Find(_currentKey));
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null)
        {
            _topLevel.SizeChanged -= OnTopLevelSizeChanged;
            _topLevel = null;
        }

        base.OnDetachedFromVisualTree(e);
    }

    private void OnTopLevelSizeChanged(object? sender, SizeChangedEventArgs e) => ApplyWindowWidth(e.NewSize.Width);

    private void OnFolded(AvaloniaPropertyChangedEventArgs e)
    {
        Refresh();
        if (!Equals(e.OldValue, e.NewValue))
        {
            FoldChanged?.Invoke(this, IsFolded);
        }
    }

    private void RebuildItems()
    {
        foreach (var item in _items.Children.OfType<MatNavItem>())
        {
            item.Click -= OnItemClick;
        }

        _items.Children.Clear();
        foreach (var item in Items)
        {
            item.Click += OnItemClick;
            item.IsFolded = IsFolded;
            _items.Children.Add(item);
        }

        _line.IsVisible = _settings is not null && Items.Count > 0;
    }

    private void RebuildModel()
    {
        var focus = _entries.FirstOrDefault(i => i.IsFocused)?.FocusWithin();
        foreach (var item in _entries)
        {
            item.Click -= OnEntryClick;
            item.KeyDown -= OnEntryKeyDown;
        }

        _entries.Clear();
        _groups.Children.Clear();
        _bottom.Children.Clear();
        var model = Model;
        _top.IsVisible = model is null;
        _groupsHost.IsVisible = model is not null;
        _bottomHost.IsVisible = model is { Bottom.Count: > 0 };
        foreach (var section in model?.Sections.Where(s => s.Items.Count > 0) ?? [])
        {
            var group = new MatNavGroup(section.Title) { IsFolded = IsFolded };
            group.Children.AddRange(section.Items.Select(ItemOf));
            _groups.Children.Add(group);
        }

        _bottom.Children.AddRange((model?.Bottom ?? []).Select(ItemOf));
        MarkCurrentEntry();

        if (focus is { } method)
        {
            FocusEntry(method);
        }
        else
        {
            _handFocusOnLater();
            Reveal(Find(_currentKey));
        }
    }

    /// <summary>Gives the focus to the entry that had it, in a menu that was drawn again; when a module took it along, to the current one or the first (A11Y-09).</summary>
    private void FocusEntry(NavigationMethod method)
    {
        if (_focusedKey is not null && (Find(_focusedKey) ?? Current ?? Shown.FirstOrDefault()) is { } next)
        {
            next.Focus(method);
            Reveal(next);
        }
    }

    /// <summary>Scrolls the groups of a low window to an entry, once it is laid out.</summary>
    private static void Reveal(MatNavItem? item)
    {
        if (item is not null)
        {
            Dispatcher.UIThread.Post(item.BringIntoView, DispatcherPriority.Loaded);
        }
    }

    private MatNavItem ItemOf(MatNavEntry entry)
    {
        var item = new MatNavItem(entry.Icon, entry.Label, entry.Shortcut)
        {
            Key = entry.Key,
            Badge = entry.Badge,
            BadgeTone = entry.BadgeTone,
            BadgeName = entry.BadgeName,
            IsPrimaryAction = entry.IsPrimaryAction,
            IsFolded = IsFolded,
        };
        item.Click += OnEntryClick;
        item.KeyDown += OnEntryKeyDown;
        _entries.Add(item);
        return item;
    }

    private void MarkCurrentEntry()
    {
        var current = Find(_currentKey);
        foreach (var item in _entries)
        {
            item.IsCurrent = item == current;
        }
    }

    private void OnEntryClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MatNavItem { Key: { } key } item)
        {
            Select(item);
            EntryInvoked?.Invoke(this, key);
        }
    }

    /// <summary>The arrow keys walk the entries across the groups and the line, Home and End jump to the first and the last (DESK-07); Enter and Space choose, as on every button.</summary>
    private void OnEntryKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || sender is not MatNavItem item || e.Key is not (Key.Up or Key.Down or Key.Home or Key.End))
        {
            return;
        }

        var reachable = _entries.Where(i => i.IsEffectivelyVisible && i.IsEffectivelyEnabled).ToList();
        var at = reachable.IndexOf(item);
        var target = e.Key switch
        {
            Key.Up => at - 1,
            Key.Down => at + 1,
            Key.Home => 0,
            _ => reachable.Count - 1,
        };
        e.Handled = true; // at the ends too: the key belongs to the menu, not to what lies around it
        reachable.ElementAtOrDefault(target)?.Focus(NavigationMethod.Directional);
    }

    private static Border Line() => new Border { Height = 1, Margin = new Thickness(12, 8) }.Use(Border.BackgroundProperty, "Mat.Border");

    private void OnItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MatNavItem item)
        {
            Select(item);
            ItemInvoked?.Invoke(this, item);
        }
    }

    /// <summary>The foot: open, the version and the fold button side by side; folded, an info icon for About above the button that opens the menu.</summary>
    private void Refresh()
    {
        var folded = IsFolded;
        foreach (var item in Items.Append(_settings).OfType<MatNavItem>().Concat(_entries))
        {
            item.IsFolded = folded;
        }

        foreach (var group in _groups.Children.OfType<MatNavGroup>())
        {
            group.IsFolded = folded;
        }

        // the version: a long one (local-20261115 · local) is trimmed with an ellipsis, and the tooltip always has all of it
        var version = VersionText;
        var about = MatText.Format("nav.about", AppName);
        _versionText.Text = version;
        _version.Content = folded ? new MatIcon { Icon = "info", Size = 18 } : _versionText;
        ToolTip.SetTip(_version, $"{about} – {version}");
        AutomationProperties.SetName(_version, folded ? about : version);
        _version.HorizontalAlignment = folded ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _version.Margin = folded ? new Thickness(0) : new Thickness(8, 0, 0, 0);
        Grid.SetColumnSpan(_version, folded ? 2 : 1);

        // an update that waits: a link above the version (the icon alone on the rail)
        var update = string.IsNullOrWhiteSpace(UpdateVersion) ? null : UpdateVersion.Trim();
        _update.IsVisible = update is not null;
        _updateText.Text = update is null ? string.Empty : MatText.Format("nav.update", update);
        _updateText.IsVisible = !folded;
        var available = update is null ? null : MatText.Format("nav.updateAvailable", update);
        ToolTip.SetTip(_update, available);
        AutomationProperties.SetName(_update, available ?? string.Empty);
        _update.HorizontalAlignment = folded ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _update.Margin = folded ? new Thickness(0, 0, 0, 6) : new Thickness(8, 0, 0, 6);

        _fold.Content = new MatIcon { Icon = "sidebar", Size = 18 };
        var action = MatText.Get(folded ? "nav.unfold" : "nav.fold");
        ToolTip.SetTip(_fold, string.IsNullOrWhiteSpace(FoldShortcut) ? action : $"{action} ({FoldShortcut.Trim()})");
        AutomationProperties.SetName(_fold, action);
        Grid.SetRow(_fold, folded ? 1 : 0);
        Grid.SetColumn(_fold, folded ? 0 : 1);
        Grid.SetColumnSpan(_fold, folded ? 2 : 1);
        _fold.HorizontalAlignment = folded ? HorizontalAlignment.Center : HorizontalAlignment.Right;
        _fold.Margin = folded ? new Thickness(0, 8, 0, 0) : new Thickness(0);
        ApplyWindowWidth(_windowWidth);
    }
}
