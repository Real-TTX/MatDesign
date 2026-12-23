using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MatDesktop;

/// <summary>
/// A list and beside it the details of the chosen entry (DESK-15), the counterpart of <c>mat-split</c> of the web: at the left the page with the list (<see cref="Master"/>), at the right the details
/// (<see cref="Detail"/>, usually a <see cref="MatDetailPane"/>), on the second surface behind a line, <see cref="DetailWidth"/> wide.
/// <para>The details are drawn while they are open (<see cref="IsDetailOpen"/>, the choice of the person, which the program remembers) and there is room for them (<see cref="IsDetailAvailable"/>:
/// this control is at least <see cref="MinWidthForDetail"/> wide). In a narrower window there is the list alone, and the program opens the page of the entry instead.</para>
/// <para>F6 goes between the list and the details, Escape closes the details, and the focus that was in them goes back to the list. The program fills the details when another entry is chosen, and has
/// a button that opens them again.</para>
/// </summary>
public sealed class MatMasterDetail : Decorator
{
    /// <summary>The smallest <see cref="DetailWidth"/>.</summary>
    public const double SmallestDetailWidth = 320;

    /// <summary>The page with the list.</summary>
    public static readonly StyledProperty<Control?> MasterProperty = AvaloniaProperty.Register<MatMasterDetail, Control?>(nameof(Master));

    /// <summary>The details.</summary>
    public static readonly StyledProperty<Control?> DetailProperty = AvaloniaProperty.Register<MatMasterDetail, Control?>(nameof(Detail));

    /// <summary>The width of the details.</summary>
    public static readonly StyledProperty<double> DetailWidthProperty =
        AvaloniaProperty.Register<MatMasterDetail, double>(nameof(DetailWidth), 420, coerce: (_, width) => double.IsFinite(width) ? Math.Max(SmallestDetailWidth, width) : 420);

    /// <summary>The width of this control from which the details are drawn.</summary>
    public static readonly StyledProperty<double> MinWidthForDetailProperty = AvaloniaProperty.Register<MatMasterDetail, double>(nameof(MinWidthForDetail), 1100);

    /// <summary>True while the person wants to see the details.</summary>
    public static readonly StyledProperty<bool> IsDetailOpenProperty = AvaloniaProperty.Register<MatMasterDetail, bool>(nameof(IsDetailOpen), true, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>True while there is room for the details.</summary>
    public static readonly DirectProperty<MatMasterDetail, bool> IsDetailAvailableProperty =
        AvaloniaProperty.RegisterDirect<MatMasterDetail, bool>(nameof(IsDetailAvailable), split => split.IsDetailAvailable);

    private readonly Decorator _master = new();
    private readonly Border _detail = new() { BorderThickness = new Thickness(1, 0, 0, 0), IsVisible = false };
    private readonly Action _handFocusOnLater;
    private bool _isDetailAvailable;
    private Control? _lastInMaster;

    static MatMasterDetail()
    {
        MasterProperty.Changed.AddClassHandler<MatMasterDetail>((split, _) => split._master.Child = split.Master);
        DetailProperty.Changed.AddClassHandler<MatMasterDetail>((split, e) => split.OnDetailChanged(e.OldValue as Control));
        DetailWidthProperty.Changed.AddClassHandler<MatMasterDetail>((split, _) => split._detail.Width = split.DetailWidth);
        MinWidthForDetailProperty.Changed.AddClassHandler<MatMasterDetail>((split, _) => split.RefreshRoom());
        IsDetailOpenProperty.Changed.AddClassHandler<MatMasterDetail>((split, _) =>
        {
            split.Refresh();
            split.DetailOpenChanged?.Invoke(split, EventArgs.Empty);
        });
        BoundsProperty.Changed.AddClassHandler<MatMasterDetail>((split, _) => split.RefreshRoom());
    }

    /// <summary>A list without its details yet.</summary>
    public MatMasterDetail()
    {
        _detail.Width = DetailWidth;
        _detail.Use(Border.BackgroundProperty, "Mat.Surface2").Use(Border.BorderBrushProperty, "Mat.Border");
        Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { _master.Cell(0, 0), _detail.Cell(0, 1) } };
        _master.AddHandler(GotFocusEvent, (_, e) => _lastInMaster = e.Source as Control, RoutingStrategies.Bubble, handledEventsToo: true);
        _handFocusOnLater = _detail.HandFocusOnLater(FocusMaster);
    }

    /// <summary>The details were opened or closed (Escape, the button of the pane, the program): the moment to remember <see cref="IsDetailOpen"/>. A window that becomes narrower raises nothing.</summary>
    public event EventHandler? DetailOpenChanged;

    /// <summary>The page with the list (<see cref="MatPage"/>).</summary>
    public Control? Master
    {
        get => GetValue(MasterProperty);
        set => SetValue(MasterProperty, value);
    }

    /// <summary>The details of the chosen entry (<see cref="MatDetailPane"/>, whose close button closes them here). Null draws the list alone.</summary>
    public Control? Detail
    {
        get => GetValue(DetailProperty);
        set => SetValue(DetailProperty, value);
    }

    /// <summary>The width of the details, the line to the list included: 420, never under 320. The person does not change it.</summary>
    public double DetailWidth
    {
        get => GetValue(DetailWidthProperty);
        set => SetValue(DetailWidthProperty, value);
    }

    /// <summary>The width from which there is room for the details: 1100. It is the width of this control, without the menu of the window beside it.</summary>
    public double MinWidthForDetail
    {
        get => GetValue(MinWidthForDetailProperty);
        set => SetValue(MinWidthForDetailProperty, value);
    }

    /// <summary>True (as at the start) while the person wants to see the details. It stays true in a window that is too narrow for them, so they are back when it is wide again.</summary>
    public bool IsDetailOpen
    {
        get => GetValue(IsDetailOpenProperty);
        set => SetValue(IsDetailOpenProperty, value);
    }

    /// <summary>True while there is room for the details. When it is false, the program opens the page of an entry. False before the control has a size.</summary>
    public bool IsDetailAvailable
    {
        get => _isDetailAvailable;
        private set => SetAndRaise(IsDetailAvailableProperty, ref _isDetailAvailable, value);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !_detail.IsVisible)
        {
            return;
        }

        if (e.Key == Key.F6 && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift)
        {
            e.Handled = true;
            if (_detail.IsKeyboardFocusWithin)
            {
                FocusMaster(NavigationMethod.Tab);
            }
            else
            {
                FirstStop(_detail)?.Focus(NavigationMethod.Tab);
            }
        }
        else if (e is { Key: Key.Escape, KeyModifiers: KeyModifiers.None })
        {
            e.Handled = true;
            SetCurrentValue(IsDetailOpenProperty, false);
        }
    }

    private static Control? FirstStop(Control root) => root.GetVisualDescendants().OfType<Control>().FirstOrDefault(IsStop);

    private static bool IsStop(Control control) => control is { Focusable: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true } && KeyboardNavigation.GetIsTabStop(control);

    private void OnDetailChanged(Control? before)
    {
        if (before is MatDetailPane old)
        {
            old.CloseRequested -= OnCloseRequested;
        }

        if (Detail is MatDetailPane pane)
        {
            pane.CloseRequested += OnCloseRequested;
        }

        var focus = _detail.FocusWithin();
        _detail.Child = Detail;
        Refresh();
        if (focus is { } method && _detail.IsVisible)
        {
            _detail.UpdateLayout(); // its parts are made there
            (FirstStop(_detail) ?? FirstStop(_master))?.Focus(method);
        }
        else if (focus is { } gone)
        {
            FocusMaster(gone);
        }
    }

    private void OnCloseRequested(object? sender, EventArgs e) => SetCurrentValue(IsDetailOpenProperty, false);

    /// <summary>The control or the limit has another width. This runs while the window is laid out, so the focus follows after that.</summary>
    private void RefreshRoom()
    {
        IsDetailAvailable = Bounds.Width > 0 && Bounds.Width + 0.5 >= MinWidthForDetail;
        Refresh(isInLayout: true);
    }

    private void Refresh(bool isInLayout = false)
    {
        var isShown = Detail is not null && IsDetailOpen && IsDetailAvailable;
        if (isShown == _detail.IsVisible)
        {
            return;
        }

        var focus = isShown ? null : _detail.FocusWithin();
        if (focus is { } method && !isInLayout)
        {
            FocusMaster(method);
        }

        _detail.IsVisible = isShown;
        if (focus is { } later && isInLayout)
        {
            Dispatcher.UIThread.Post(() => FocusMaster(later), DispatcherPriority.Input);
        }
        else if (!isShown && focus is null)
        {
            _handFocusOnLater(); // the person is in another window: the list has the focus when they are back
        }
    }

    /// <summary>Gives the focus to the list, or to what had it there last (the search): a list means its chosen row, because its rows are made again when it is filled.</summary>
    private void FocusMaster(NavigationMethod method)
    {
        if (_lastInMaster is { } last && last.FindAncestorOfType<ListBox>(includeSelf: true) is null && _master.IsVisualAncestorOf(last) && IsStop(last))
        {
            last.Focus(method);
            return;
        }

        if (_master.GetVisualDescendants().OfType<ListBox>().FirstOrDefault(l => l.IsEffectivelyVisible && l.ItemCount > 0) is { } list)
        {
            var index = Math.Max(0, list.SelectedIndex);
            list.ScrollIntoView(index);
            if (list.ContainerFromIndex(index)?.Focus(method) == true)
            {
                return;
            }
        }

        FirstStop(_master)?.Focus(method);
    }
}
