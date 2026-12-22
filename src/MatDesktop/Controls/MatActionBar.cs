using Avalonia;
using Avalonia.Controls;

namespace MatDesktop;

/// <summary>
/// The row of buttons below a list or a form (LIST-05, FORM-03): at the left, from positive to negative, 8 apart. A button with <c>MatActionBar.Separated="True"</c> (Delete) stands 32 away from
/// the ones before it. In a narrow window the buttons go on in the next line, in the same order.
/// </summary>
public sealed class MatActionBar : Panel
{
    /// <summary>True for a button that stands away from the ones before it: Delete.</summary>
    public static readonly AttachedProperty<bool> SeparatedProperty = AvaloniaProperty.RegisterAttached<MatActionBar, Control, bool>("Separated");

    /// <summary>The room between two buttons and between two lines.</summary>
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<MatActionBar, double>(nameof(Spacing), MatTokens.Size.Space2);

    /// <summary>The room before a separated button.</summary>
    public static readonly StyledProperty<double> SeparationProperty = AvaloniaProperty.Register<MatActionBar, double>(nameof(Separation), MatTokens.Size.Space8);

    static MatActionBar()
    {
        AffectsParentMeasure<MatActionBar>(SeparatedProperty);
        AffectsMeasure<MatActionBar>(SpacingProperty, SeparationProperty);
    }

    /// <summary>The room between two buttons and between two lines.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>The room before a separated button.</summary>
    public double Separation
    {
        get => GetValue(SeparationProperty);
        set => SetValue(SeparationProperty, value);
    }

    public static bool GetSeparated(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        return control.GetValue(SeparatedProperty);
    }

    public static void SetSeparated(Control control, bool value)
    {
        ArgumentNullException.ThrowIfNull(control);
        control.SetValue(SeparatedProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(Size.Infinity);
        }

        var lines = Lines(availableSize.Width);
        return new Size(lines.Select(l => l.Width).DefaultIfEmpty().Max(), lines.Sum(l => l.Height) + (Math.Max(0, lines.Count - 1) * Spacing));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var y = 0.0;
        foreach (var line in Lines(finalSize.Width))
        {
            foreach (var (child, x) in line.Items)
            {
                child.Arrange(new Rect(x, y, child.DesiredSize.Width, line.Height));
            }

            y += line.Height + Spacing;
        }

        return finalSize;
    }

    private List<Line> Lines(double width)
    {
        var lines = new List<Line>();
        foreach (var child in Children.Where(c => c.IsVisible))
        {
            var line = lines.LastOrDefault();
            var gap = line is null ? 0 : GetSeparated(child) ? Separation : Spacing;

            // half a pixel: what fits exactly must not break because of the rounding of the layout
            if (line is null || line.Width + gap + child.DesiredSize.Width > width + 0.5)
            {
                line = new Line();
                lines.Add(line);
                gap = 0;
            }

            line.Items.Add((child, line.Width + gap));
            line.Width += gap + child.DesiredSize.Width;
            line.Height = Math.Max(line.Height, child.DesiredSize.Height);
        }

        return lines;
    }

    private sealed class Line
    {
        public List<(Control Child, double X)> Items { get; } = [];

        public double Width { get; set; }

        public double Height { get; set; }
    }
}
