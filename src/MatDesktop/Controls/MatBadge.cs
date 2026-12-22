using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;

namespace MatDesktop;

/// <summary>
/// What the control themes <c>MatBadge</c> and <c>MatBadge.Soft</c> cannot say in a setter: a badge is at least 20 high, and its word stands in the middle of that height.
/// Without it a text fills the badge and is drawn at its top, which shows most on macOS, where the line of the font is lower than on Windows.
/// </summary>
public static class MatBadge
{
    /// <summary>Puts the child of a border in the middle of its height; a <c>VerticalAlignment</c> set on the child itself wins.</summary>
    public static readonly AttachedProperty<bool> CentresChildProperty = AvaloniaProperty.RegisterAttached<Border, bool>("CentresChild", typeof(MatBadge));

    /// <summary>
    /// The room around the word. The fonts do not draw their capitals in the middle of the line: at 12 px Helvetica (macOS) stands 1 px above it and Segoe UI (Windows) 1 px below it; the padding evens that out.
    /// </summary>
    public static Thickness Padding { get; } = OperatingSystem.IsMacOS() ? new Thickness(6, 2, 6, 0) : OperatingSystem.IsWindows() ? new Thickness(6, 0, 6, 2) : new Thickness(6, 0);

    static MatBadge()
    {
        CentresChildProperty.Changed.AddClassHandler<Border>((border, _) => Centre(border));
        Decorator.ChildProperty.Changed.AddClassHandler<Border>((border, _) => Centre(border));
    }

    public static bool GetCentresChild(Border border)
    {
        ArgumentNullException.ThrowIfNull(border);
        return border.GetValue(CentresChildProperty);
    }

    public static void SetCentresChild(Border border, bool value)
    {
        ArgumentNullException.ThrowIfNull(border);
        border.SetValue(CentresChildProperty, value);
    }

    private static void Centre(Border border)
    {
        if (GetCentresChild(border))
        {
            border.Child?.SetValue(Layoutable.VerticalAlignmentProperty, VerticalAlignment.Center, BindingPriority.Style);
        }
    }
}
