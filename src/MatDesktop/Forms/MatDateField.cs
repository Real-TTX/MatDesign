using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace MatDesktop;

/// <summary>A day, or none: a click opens its month. The arrows go from day to day, Page Up and Page Down from month to month.</summary>
public sealed class MatDateField : Button
{
    private const int Weeks = 6, WeekDays = 7;

    private readonly TextBlock _words = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _month = new() { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeight.SemiBold };
    private readonly Button[] _days = new Button[Weeks * WeekDays];
    private readonly Button? _none;
    private readonly string _label;
    private readonly Flyout _flyout;
    private DateOnly _shown;

    /// <summary>The field of the kind "date".</summary>
    /// <param name="label">What day it is.</param>
    /// <param name="none">There may be no day, and what that is called.</param>
    public MatDateField(string label, string? none = null)
    {
        (_label, None) = (label, none);
        (HorizontalContentAlignment, HorizontalAlignment, MinWidth) = (HorizontalAlignment.Left, HorizontalAlignment.Left, 180);
        Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { new MatIcon { Icon = "calendar", Size = 16, VerticalAlignment = VerticalAlignment.Center }, _words } };
        var back = Turn("chevron-left", "month.previous", -1);
        var on = Turn("chevron-right", "month.next", 1);
        AutomationProperties.SetLiveSetting(_month, AutomationLiveSetting.Polite);
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { back, _month.Cell(0, 1), on.Cell(0, 2) } };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(',', Enumerable.Repeat("36", WeekDays))), RowDefinitions = new RowDefinitions("24" + string.Concat(Enumerable.Repeat(",32", Weeks))) };
        for (var at = 0; at < WeekDays; at++)
        {
            var name = new TextBlock { Text = Culture.DateTimeFormat.ShortestDayNames[((int)Culture.DateTimeFormat.FirstDayOfWeek + at) % WeekDays], HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            grid.Children.Add(name.Use(TextBlock.FontSizeProperty, "Mat.FontSizeXs").Use(TextBlock.ForegroundProperty, "Mat.TextMuted").Cell(0, at));
        }

        for (var at = 0; at < _days.Length; at++)
        {
            var day = new Button { MinHeight = 0, MinWidth = 0, Width = 34, Height = 30, Padding = default, HorizontalAlignment = HorizontalAlignment.Center, HorizontalContentAlignment = HorizontalAlignment.Center };
            day.Click += (_, _) => Take((DateOnly)day.Tag!);
            _days[at] = day;
            grid.Children.Add(day.Cell((at / WeekDays) + 1, at % WeekDays));
        }

        var pane = new StackPanel { Spacing = 8, Children = { head, grid } };
        if (none is not null)
        {
            _none = new Button { Content = none, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center }.Themed("MatButton.Ghost");
            _none.Click += (_, _) => Take(null);
            pane.Children.Add(_none);
        }

        pane.AddHandler(KeyDownEvent, OnPaneKey, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        _flyout = new Flyout { Content = pane, Placement = PlacementMode.BottomEdgeAlignedLeft };
        _flyout.Opened += (_, _) =>
        {
            MatChoiceBox.Watch(isOpen: true);
            Turn(Value ?? Today, isKeyed: false);
            // The flyout takes the keys itself once it is there.
            Dispatcher.UIThread.Post(() => Turn(_shown, isKeyed: true), DispatcherPriority.Input);
        };
        _flyout.Closed += (_, _) => MatChoiceBox.Watch(isOpen: false);
        Flyout = _flyout;
        Write();
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(Button);

    /// <summary>What no day is called; null when there has to be one.</summary>
    public string? None { get; }

    /// <summary>The day; null for none.</summary>
    public DateOnly? Value { get; private set; }

    /// <summary>The days that are shown while it is open, six weeks of them.</summary>
    public IReadOnlyList<Button> Days => _days;

    /// <summary>By somebody, not by <see cref="Show"/>.</summary>
    public event Action<DateOnly?>? Chosen;

    private static CultureInfo Culture => MatLanguage.Culture;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    /// <summary>The day as others see it.</summary>
    public void Show(DateOnly? value)
    {
        Value = value;
        Write();
    }

    private void Write()
    {
        _words.Text = Value?.ToString("d", Culture) ?? None ?? "–";
        _words.Use(TextBlock.ForegroundProperty, Value is null ? "Mat.TextMuted" : "Mat.Text");
        AutomationProperties.SetName(this, _label + ": " + _words.Text);
        ToolTip.SetTip(this, _label);
    }

    private void Take(DateOnly? day)
    {
        _flyout.Hide();
        if (day == Value)
        {
            return;
        }

        Show(day);
        Chosen?.Invoke(day);
    }

    private Button Turn(string icon, string text, int by)
    {
        var button = new Button { Content = new MatIcon { Icon = icon, Size = 16 } }.Themed("MatButton.Icon");
        AutomationProperties.SetName(button, MatText.Get(text));
        ToolTip.SetTip(button, MatText.Get(text));
        button.Click += (_, _) => Turn(Far(_shown, months: by), isKeyed: false);
        return button;
    }

    /// <summary>The month of a day; what lies beyond the calendar stays where it was.</summary>
    private static DateOnly Far(DateOnly from, int days = 0, int months = 0)
    {
        var place = ((from.Year * 12) + from.Month - 1 + months) / 12;
        return place < 1900 || place > 2200 ? from : from.AddMonths(months).AddDays(days);
    }

    private void Turn(DateOnly day, bool isKeyed)
    {
        _shown = day;
        _month.Text = day.ToString("MMMM yyyy", Culture);
        var first = new DateOnly(day.Year, day.Month, 1);
        var from = first.AddDays(-(((int)first.DayOfWeek - (int)Culture.DateTimeFormat.FirstDayOfWeek + WeekDays) % WeekDays));
        for (var at = 0; at < _days.Length; at++)
        {
            var (button, one) = (_days[at], from.AddDays(at));
            (button.Tag, button.Content) = (one, one.Day.ToString(Culture));
            button.Themed(one == Value ? "MatButton.Primary" : "MatButton.Ghost");
            button.Opacity = one.Month == day.Month ? 1 : 0.45;
            button.FontWeight = one == Today ? FontWeight.Bold : FontWeight.Normal;
            // one stop for the Tab key
            button.IsTabStop = one == day;
            AutomationProperties.SetName(button, one.ToString("D", Culture));
        }

        if (isKeyed)
        {
            _days.First(button => (DateOnly)button.Tag! == day).Focus(NavigationMethod.Directional);
        }
    }

    private void OnPaneKey(object? sender, KeyEventArgs e)
    {
        if (e.Source is not Button { Tag: DateOnly day })
        {
            return;
        }

        DateOnly? to = e.Key switch
        {
            Key.Left => Far(day, -1),
            Key.Right => Far(day, 1),
            Key.Up => Far(day, -WeekDays),
            Key.Down => Far(day, WeekDays),
            Key.PageUp => Far(day, months: -1),
            Key.PageDown => Far(day, months: 1),
            _ => null,
        };
        if (to is { } wanted)
        {
            e.Handled = true;
            Turn(wanted, isKeyed: true);
        }
    }
}
