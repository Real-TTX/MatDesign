using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>The hue goes around, the saturation outwards; it gets darker with the light of the colour. <see cref="RangeBase.Value"/> is the hue.</summary>
public sealed class MatColorWheel : MatHeld
{
    // no colours of a theme: the ends of the light, which every colour is made between
    private static readonly Color Bright = Parse(new MatHsv(0, 0, 1));
    private static readonly Color Dark = Parse(new MatHsv(0, 0, 0));
    private static readonly IBrush Hues = Around().ToImmutable();
    private static readonly IBrush Middle = Inside().ToImmutable();
    private MatHsv _color;

    static MatColorWheel() => AffectsRender<MatColorWheel>(ValueProperty);

    /// <summary>A wheel of 112 px.</summary>
    public MatColorWheel()
    {
        // at the rim half of the knob lies outside
        (Minimum, Maximum, Focusable, Width, Height, ClipToBounds, Cursor) = (0, 360, false, 112, 112, false, new Cursor(StandardCursorType.Cross));
    }

    /// <summary>The colour the knob stands on.</summary>
    public MatHsv Color
    {
        get => _color;
        set
        {
            if (_color == value)
            {
                return;
            }

            _color = value;
            Value = value.Hue;
            InvalidateVisual();
        }
    }

    /// <summary>A colour of this toolkit as one of Avalonia.</summary>
    internal static Color Parse(MatHsv color) => Avalonia.Media.Color.Parse(color.ToHex());

    /// <inheritdoc />
    protected override bool MoveTo(Point at)
    {
        var (x, y) = (at.X / Bounds.Width * 2 - 1, at.Y / Bounds.Height * 2 - 1);

        // black has no hue one could see: turning the wheel means a colour
        var next = new MatHsv((Math.Atan2(x, -y) * 180 / Math.PI + 360) % 360, Math.Min(1, Math.Sqrt(x * x + y * y)), _color.Light > 0 ? _color.Light : 1);
        if (next == _color)
        {
            return false;
        }

        Color = next;
        return true;
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        var (middle, radius) = (new Point(Bounds.Width / 2, Bounds.Height / 2), Bounds.Width / 2);
        context.DrawEllipse(Hues, null, middle, radius, radius);
        context.DrawEllipse(Middle, null, middle, radius, radius);
        if (_color.Light < 1)
        {
            context.DrawEllipse(new SolidColorBrush(Dark, 1 - _color.Light), null, middle, radius + 0.5, radius + 0.5);
        }

        var angle = _color.Hue * Math.PI / 180;
        var knob = new Point(middle.X + Math.Sin(angle) * _color.Saturation * radius, middle.Y - Math.Cos(angle) * _color.Saturation * radius);
        context.DrawEllipse(new SolidColorBrush(Parse(_color)), new Pen(new SolidColorBrush(Bright), 2), knob, 7, 7);
        context.DrawEllipse(null, new Pen(new SolidColorBrush(Dark, 0.45)), knob, 8.5, 8.5);
    }

    private static ConicGradientBrush Around()
    {
        var brush = new ConicGradientBrush { Center = RelativePoint.Center };
        for (var i = 0; i <= 6; i++)
        {
            brush.GradientStops.Add(new GradientStop(Parse(new MatHsv(i * 60 % 360, 1, 1)), i / 6.0));
        }

        return brush;
    }

    private static RadialGradientBrush Inside() => new() { GradientStops = { new GradientStop(Bright, 0), new GradientStop(new Color(byte.MinValue, Bright.R, Bright.G, Bright.B), 1) } };
}
