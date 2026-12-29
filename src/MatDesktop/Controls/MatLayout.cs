using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace MatDesktop;

/// <summary>The few steps of building a control in code that the pages share.</summary>
internal static class MatLayout
{
    /// <summary>Docks a child of a <see cref="DockPanel"/>.</summary>
    public static T Docked<T>(this T control, Dock dock)
        where T : Control
    {
        DockPanel.SetDock(control, dock);
        return control;
    }

    /// <summary>Puts a child of a <see cref="Grid"/> into its cell.</summary>
    public static T Cell<T>(this T control, int row, int column)
        where T : Control
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        return control;
    }

    /// <summary>
    /// How the focus came to the element inside the control that has it, or null when it is not in there. An element that goes away hands the focus on in the same way (A11Y-09): a ring stays, and
    /// none appears where a click had put the focus.
    /// </summary>
    public static NavigationMethod? FocusWithin(this Control control)
    {
        if (!control.IsKeyboardFocusWithin)
        {
            return null;
        }

        var focused = TopLevel.GetTopLevel(control)?.FocusManager?.GetFocusedElement() as Control;
        return focused?.Classes.Contains(":focus-visible") == true ? NavigationMethod.Directional : NavigationMethod.Unspecified;
    }

    /// <summary>
    /// For a control whose parts are made again while the person is in another window. The focus is nowhere in this window then, but the window remembers the element that had it and gives it back
    /// on return: to a row that shows another entry by now, or to nothing when the element is gone. Returns what to call when the parts were made again without the focus: when it was in the
    /// control as the person left, <paramref name="handOn"/> puts it where it belongs on the way back, before the window does.
    /// </summary>
    public static Action HandFocusOnLater(this Control control, Action<NavigationMethod> handOn)
    {
        Window? window = null;
        NavigationMethod? left = null; // how the focus stood in the control when the person left its window
        var isDue = false;
        control.AttachedToVisualTree += (_, _) =>
        {
            window = TopLevel.GetTopLevel(control) as Window;
            if (window is not null)
            {
                window.Deactivated += OnLeft;
                window.Activated += OnBack;
                window.AddHandler(InputElement.GotFocusEvent, OnFocusMoved, RoutingStrategies.Bubble, handledEventsToo: true);
            }
        };
        control.DetachedFromVisualTree += (_, _) =>
        {
            if (window is not null)
            {
                window.Deactivated -= OnLeft;
                window.Activated -= OnBack;
                window.RemoveHandler(InputElement.GotFocusEvent, OnFocusMoved);
            }

            (window, left, isDue) = (null, null, false);
        };
        return () => isDue = left is not null;

        void OnLeft(object? sender, EventArgs e) => left = control.FocusWithin() ?? left;

        // the program put the focus somewhere in this window meanwhile: there it stays
        void OnFocusMoved(object? sender, GotFocusEventArgs e) => left = null;

        void OnBack(object? sender, EventArgs e)
        {
            var method = isDue ? left : null;
            (left, isDue) = (null, false);
            if (method is { } how)
            {
                handOn(how);
            }
        }
    }

    /// <summary>An icon in the middle of a tinted square (a tile) or circle (an empty state), in the colours of a tone.</summary>
    public static Border IconTile(string icon, double size, double iconSize, MatTone tone, bool isRound = false)
    {
        var tile = new Border
        {
            Width = size,
            Height = size,
            Child = new MatIcon { Icon = icon, Size = iconSize, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }.Use(MatIcon.ForegroundProperty, MatTones.Text(tone)),
        };
        return tile.Use(Border.CornerRadiusProperty, isRound ? "Mat.RadiusPill" : "Mat.Radius").Use(Border.BackgroundProperty, MatTones.Background(tone));
    }
}
