using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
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
