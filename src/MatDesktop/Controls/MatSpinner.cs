using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace MatDesktop;

/// <summary>
/// A small turning arc in the accent on a ring: something works and nobody knows how long (<c>MatProgress</c> is for what can be counted). It is 16 px and stands beside the words that say what
/// works; it turns only while it is seen.
/// </summary>
public sealed class MatSpinner : Control
{
    /// <summary>The colour of the arc.</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty = AvaloniaProperty.Register<MatSpinner, IBrush?>(nameof(Foreground));

    /// <summary>The colour of the ring under it.</summary>
    public static readonly StyledProperty<IBrush?> TrackProperty = AvaloniaProperty.Register<MatSpinner, IBrush?>(nameof(Track));

    private const double DefaultSize = 16;
    private const double Stroke = 2;

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private double _angle;

    static MatSpinner() => AffectsRender<MatSpinner>(ForegroundProperty, TrackProperty);

    /// <summary>A spinner of 16 px; <c>Width</c> and <c>Height</c> make it larger.</summary>
    public MatSpinner()
    {
        this.Use(ForegroundProperty, "Mat.Accent").Use(TrackProperty, "Mat.Border");
        _timer.Tick += (_, _) =>
        {
            if (IsEffectivelyVisible)
            {
                _angle = (_angle + 12) % 360;
                InvalidateVisual();
            }
        };
        AttachedToVisualTree += (_, _) => _timer.Start();
        DetachedFromVisualTree += (_, _) => _timer.Stop();
    }

    /// <summary>The colour of the arc (the accent).</summary>
    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>The colour of the ring under it (the line of a border).</summary>
    public IBrush? Track
    {
        get => GetValue(TrackProperty);
        set => SetValue(TrackProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var radius = (Math.Min(Bounds.Width, Bounds.Height) - Stroke) / 2;
        if (radius <= 0)
        {
            return;
        }

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        context.DrawEllipse(null, new Pen(Track, Stroke), center, radius, radius);
        var start = _angle * Math.PI / 180;
        var end = start + (Math.PI * 0.6);
        var arc = new StreamGeometry();
        using (var path = arc.Open())
        {
            path.BeginFigure(new Point(center.X + (radius * Math.Cos(start)), center.Y + (radius * Math.Sin(start))), false);
            path.ArcTo(new Point(center.X + (radius * Math.Cos(end)), center.Y + (radius * Math.Sin(end))), new Size(radius, radius), 0, false, SweepDirection.Clockwise);
            path.EndFigure(false);
        }

        context.DrawGeometry(null, new Pen(Foreground, Stroke, lineCap: PenLineCap.Round), arc);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize) => new(DefaultSize, DefaultSize);
}
