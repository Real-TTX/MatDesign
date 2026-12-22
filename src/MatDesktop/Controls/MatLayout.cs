using Avalonia;
using Avalonia.Controls;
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
