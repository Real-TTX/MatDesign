using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>A small field with a colour or a gradient; a line across it for none.</summary>
public sealed class MatColorChip : Border
{
    private readonly Avalonia.Controls.Shapes.Line _none = new() { StrokeThickness = 1.5, IsVisible = false };

    /// <summary>A chip that shows none.</summary>
    public MatColorChip()
    {
        (CornerRadius, BorderThickness, ClipToBounds) = (new CornerRadius(5), new Thickness(1), true);
        this.Use(BorderBrushProperty, "Mat.BorderStrong");
        _none.Use(Avalonia.Controls.Shapes.Shape.StrokeProperty, "Mat.Danger");
        Child = _none;
        SizeChanged += (_, e) => (_none.StartPoint, _none.EndPoint) = (new Point(0, e.NewSize.Height - 2), new Point(e.NewSize.Width - 2, 0));
        Show(null);
    }

    /// <summary>What it shows: six digits, a <see cref="MatGradient"/>, or null.</summary>
    public object? Value { get; private set; }

    /// <summary>Another colour.</summary>
    public void Show(object? value)
    {
        Value = value;
        _none.IsVisible = value is null;
        Background = BrushOf(value);
    }

    /// <summary>The brush of a colour or a gradient; null for none and for what is neither.</summary>
    public static IBrush? BrushOf(object? value) => value switch
    {
        string text when MatHsv.Hex(text) is { } hex => new SolidColorBrush(Color.Parse(hex)),
        MatGradient gradient => BrushOf(gradient, gradient.Angle),
        _ => null,
    };

    /// <summary>A gradient in a direction; exact in a square.</summary>
    internal static LinearGradientBrush BrushOf(MatGradient gradient, double angle)
    {
        var turn = angle * Math.PI / 180;
        var (x, y) = (Math.Sin(turn), -Math.Cos(turn));
        var half = (Math.Abs(x) + Math.Abs(y)) / 2;
        var brush = new LinearGradientBrush { StartPoint = new RelativePoint(0.5 - x * half, 0.5 - y * half, RelativeUnit.Relative), EndPoint = new RelativePoint(0.5 + x * half, 0.5 + y * half, RelativeUnit.Relative) };
        foreach (var stop in gradient.Stops.OrderBy(stop => stop.Offset))
        {
            brush.GradientStops.Add(new GradientStop(Color.Parse(stop.Color), stop.Offset));
        }

        return brush;
    }
}
