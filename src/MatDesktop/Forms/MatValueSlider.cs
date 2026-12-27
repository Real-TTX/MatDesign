using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>A slider as MatUi draws it: a thin line, the way behind the knob in the accent. It only knows its place (<see cref="RangeBase.Value"/>, 0 to 1); <see cref="MatField"/> makes a value of it.</summary>
public sealed class MatValueSlider : MatHeld
{
    /// <summary>The colour of the way and of the ring of the knob.</summary>
    public static readonly StyledProperty<IBrush?> FillProperty = AvaloniaProperty.Register<MatValueSlider, IBrush?>(nameof(Fill));

    /// <summary>The colour inside the knob.</summary>
    public static readonly StyledProperty<IBrush?> KnobBrushProperty = AvaloniaProperty.Register<MatValueSlider, IBrush?>(nameof(KnobBrush));

    /// <summary>Where the way begins, 0 to 1: a value that goes below zero has its zero in the middle.</summary>
    public static readonly StyledProperty<double> OriginProperty = AvaloniaProperty.Register<MatValueSlider, double>(nameof(Origin));

    private const double Knob = 14;
    private const double Line = 4;

    static MatValueSlider() => AffectsRender<MatValueSlider>(ValueProperty, FillProperty, KnobBrushProperty, BackgroundProperty, OriginProperty, IsPointerOverProperty, IsFocusedProperty);

    /// <summary>A slider that takes no keys; a form gives it some.</summary>
    public MatValueSlider()
    {
        (Minimum, Maximum, Focusable, Height, Cursor) = (0, 1, false, 30, new Cursor(StandardCursorType.Hand));
        this.Use(BackgroundProperty, "Mat.Border").Use(FillProperty, "Mat.Accent").Use(KnobBrushProperty, "Mat.Surface");
    }

    /// <summary>The colour of the way and of the ring of the knob.</summary>
    public IBrush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>The colour inside the knob.</summary>
    public IBrush? KnobBrush
    {
        get => GetValue(KnobBrushProperty);
        set => SetValue(KnobBrushProperty, value);
    }

    /// <summary>Where the way begins, 0 to 1.</summary>
    public double Origin
    {
        get => GetValue(OriginProperty);
        set => SetValue(OriginProperty, value);
    }

    /// <inheritdoc />
    protected override bool MoveTo(Point at)
    {
        var place = Math.Clamp((at.X - Knob / 2) / Math.Max(1, Bounds.Width - Knob), 0, 1);
        if (place == Value)
        {
            return false;
        }

        Value = place;
        return true;
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        double At(double place) => Knob / 2 + place * (Bounds.Width - Knob);
        var (middle, x) = (Bounds.Height / 2, At(Value));

        // the whole height can be taken
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        context.DrawRectangle(Background, null, new RoundedRect(new Rect(0, middle - Line / 2, Bounds.Width, Line), Line / 2));
        var from = Origin > 0 ? At(Origin) : 0;
        context.DrawRectangle(Fill, null, new RoundedRect(new Rect(Math.Min(from, x), middle - Line / 2, Math.Abs(x - from), Line), Line / 2));
        var radius = (IsPointerOver || IsHeld || IsFocused ? Knob + 2 : Knob) / 2 - 1;
        context.DrawEllipse(KnobBrush, new Pen(Fill, 2), new Point(x, middle), radius, radius);
    }
}
