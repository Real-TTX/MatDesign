using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>What draws in the colours of a chart: the inks come from the tokens and follow a switch between light and dark.</summary>
internal abstract class MatChartInk : Control
{
    private static readonly StyledProperty<IBrush?> AccentProperty = AvaloniaProperty.Register<MatChartInk, IBrush?>("AccentInk");
    private static readonly StyledProperty<IBrush?> QuietProperty = AvaloniaProperty.Register<MatChartInk, IBrush?>("QuietInk");
    private static readonly StyledProperty<IBrush?> InfoProperty = AvaloniaProperty.Register<MatChartInk, IBrush?>("InfoInk");
    private static readonly StyledProperty<IBrush?> WarningProperty = AvaloniaProperty.Register<MatChartInk, IBrush?>("WarningInk");
    private static readonly StyledProperty<IBrush?> SurfaceProperty = AvaloniaProperty.Register<MatChartInk, IBrush?>("SurfaceInk");
    private static readonly StyledProperty<IBrush?> TextProperty = AvaloniaProperty.Register<MatChartInk, IBrush?>("TextInk");

    static MatChartInk()
    {
        AffectsRender<MatChartInk>(AccentProperty, QuietProperty, InfoProperty, WarningProperty, SurfaceProperty, TextProperty);
    }

    protected MatChartInk()
    {
        this.Use(AccentProperty, "Mat.Accent").Use(QuietProperty, "Mat.BorderStrong").Use(InfoProperty, "Mat.Info").Use(WarningProperty, "Mat.Warning").Use(SurfaceProperty, "Mat.Surface").Use(TextProperty, "Mat.Text");
    }

    protected IBrush Surface => GetValue(SurfaceProperty) ?? Brushes.Transparent;

    /// <summary>
    /// The ink of a series or a part: the accent, the quiet one of a comparison, the one of a notice, the one of a warning, and two tints of the accent. What is still running
    /// (<paramref name="isPartial"/>) is its tint. A program whose accent looks like the ink of a notice (blue) or of a warning (orange) gets a dark accent in its place: two parts of
    /// a ring never look the same. An accent cannot look like both of them.
    /// </summary>
    protected IBrush InkOf(int ink, bool isPartial = false)
    {
        var surface = ColourOf(Surface);
        MatRgba Over(IBrush? brush) // as it looks on the card: no line of the grid shows through a bar
        {
            var above = ColourOf(brush);
            double Channel(double one, double below) => (one * above.A) + (below * (1 - above.A));
            return new MatRgba(Channel(above.R, surface.R), Channel(above.G, surface.G), Channel(above.B, surface.B));
        }

        var accent = Over(GetValue(AccentProperty));
        MatRgba Apart(IBrush? brush) => Over(brush) is var own && !LooksLike(own, accent) ? own : MatColor.Mix(accent, Over(GetValue(TextProperty)), 0.5);
        var colour = ink switch
        {
            0 => accent,
            1 => Over(GetValue(QuietProperty)),
            2 => Apart(GetValue(InfoProperty)),
            3 => Apart(GetValue(WarningProperty)),
            4 => MatColor.Mix(accent, surface, 0.55),
            _ => MatColor.Mix(accent, surface, 0.28) is var pale && !LooksLike(pale, Over(GetValue(QuietProperty)), 70) ? pale : MatColor.Mix(Over(GetValue(TextProperty)), surface, 0.8), // on dark a pale tint is grey
        };
        if (isPartial)
        {
            colour = MatColor.Mix(colour, surface, 0.45);
        }

        return new SolidColorBrush(new Color(colour.A8, colour.R8, colour.G8, colour.B8));
    }

    private static MatRgba ColourOf(IBrush? brush) => brush is ISolidColorBrush { Color: var colour } ? new MatRgba(colour.R, colour.G, colour.B, colour.A / 255d) : new MatRgba(0, 0, 0, 0);

    private static bool LooksLike(MatRgba one, MatRgba other, int below = 150) => Math.Abs(one.R8 - other.R8) + Math.Abs(one.G8 - other.G8) + Math.Abs(one.B8 - other.B8) < below;
}

/// <summary>The square of a series in the legend.</summary>
internal sealed class MatChartKey : MatChartInk
{
    private readonly int _ink;

    public MatChartKey(int ink)
    {
        _ink = ink;
        (Width, Height) = (10, 10);
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
    }

    public bool IsPartial { get; init; }

    public override void Render(DrawingContext context) => context.DrawRectangle(InkOf(_ink, IsPartial), null, new Rect(Bounds.Size), MatTokens.Size.RadiusXs, MatTokens.Size.RadiusXs);
}

/// <summary>The axis of a chart: always through zero, in steps of 1, 2 or 5 times a power of ten, with three to five lines beside the one of zero.</summary>
/// <param name="Low">The value at the lower end.</param>
/// <param name="High">The value at the upper end.</param>
/// <param name="Step">From one line to the next.</param>
internal readonly record struct MatChartScale(double Low, double High, double Step)
{
    private const int MostLines = 5;

    public static MatChartScale Of(double min, double max)
    {
        (min, max) = (Math.Min(0, min), Math.Max(0, max));
        if (min == 0 && max == 0)
        {
            max = MostLines;
        }

        var power = (int)Math.Floor(Math.Log10(Math.Max(max, -min))) - 1;
        for (var at = 0; ; at++)
        {
            var step = new[] { 1d, 2d, 5d }[at % 3] * Math.Pow(10, power + (at / 3));
            var (up, down) = (Math.Ceiling((max / step) - 1e-9), Math.Ceiling((-min / step) - 1e-9));
            if (up + down <= MostLines)
            {
                return new MatChartScale(-down * step, up * step, step);
            }
        }
    }

    /// <summary>The lines, from below; zero is exactly zero.</summary>
    public IEnumerable<double> Lines()
    {
        var (low, high) = ((int)Math.Round(Low / Step), (int)Math.Round(High / Step));
        for (var at = low; at <= high; at++)
        {
            yield return at == 0 ? 0 : at * Step;
        }
    }

    /// <summary>A mark of the axis. It is no value of the program, so the chart writes it itself: whole and short, from ten thousand on in thousands or millions.</summary>
    public string TextOf(double line)
    {
        var end = Math.Max(High, -Low);
        var (unit, key) = end >= 1e9 ? (1e9, "chart.billion") : end >= 1e6 ? (1e6, "chart.million") : end >= 1e4 ? (1e3, "chart.thousand") : (1d, null);
        var shown = line / unit;
        var digits = Math.Clamp(-(int)Math.Floor(Math.Log10(Step / unit) + 1e-9), 0, 6);
        var isGerman = MatLanguage.Culture.TwoLetterISOLanguageName == "de";
        var number = shown.ToString("N" + digits.ToString(CultureInfo.InvariantCulture), isGerman == MatText.IsGerman ? MatLanguage.Culture : CultureInfo.GetCultureInfo(MatText.IsGerman ? "de-DE" : "en-US")).Replace('-', '−'); // a real minus, as in amounts
        return key is null || line == 0 ? number : MatText.Format(key, number);
    }
}

/// <summary>The drawing of a <see cref="MatChart"/>.</summary>
internal sealed class MatChartPlot : MatChartInk
{
    private const double Edge = 4;
    private const double ThickestBar = 24;
    private const double Gap = 2;

    private static readonly StyledProperty<IBrush?> GridProperty = AvaloniaProperty.Register<MatChartPlot, IBrush?>("Grid");
    private static readonly StyledProperty<IBrush?> BaseProperty = AvaloniaProperty.Register<MatChartPlot, IBrush?>("Base");
    private static readonly StyledProperty<IBrush?> BandProperty = AvaloniaProperty.Register<MatChartPlot, IBrush?>("Band");
    private static readonly StyledProperty<IBrush?> WordsProperty = AvaloniaProperty.Register<MatChartPlot, IBrush?>("Words");
    private static readonly StyledProperty<IBrush?> StrongProperty = AvaloniaProperty.Register<MatChartPlot, IBrush?>("Strong");
    private static readonly StyledProperty<IBrush?> FocusRingProperty = AvaloniaProperty.Register<MatChartPlot, IBrush?>("FocusRing");

    private MatChartData? _data;
    private int? _selected;
    private Rect _area; // of the categories, as it was drawn last
    private bool _isKeyboard;

    static MatChartPlot()
    {
        AffectsRender<MatChartPlot>(GridProperty, BaseProperty, BandProperty, WordsProperty, StrongProperty, FocusRingProperty, BoundsProperty);
    }

    public MatChartPlot()
    {
        Focusable = true;
        ClipToBounds = false;
        FocusAdorner = null;
        this.Use(GridProperty, "Mat.Border").Use(BaseProperty, "Mat.BorderStrong").Use(BandProperty, "Mat.AccentSoft").Use(WordsProperty, "Mat.TextMuted").Use(StrongProperty, "Mat.Text").Use(FocusRingProperty, "Mat.Accent");
    }

    public event EventHandler? SelectedChanged;

    public MatChartData? Data
    {
        get => _data;
        set
        {
            _data = value;
            _area = default;
            InvalidateVisual();
        }
    }

    public int? Selected
    {
        get => _selected;
        set
        {
            var next = value is { } at && _data is { } data && at >= 0 && at < data.Labels.Count ? value : null;
            if (next != _selected)
            {
                _selected = next;
                InvalidateVisual();
                SelectedChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>What was drawn last, for the tests: the bars and the dots of the values with their category, and the words of the axis.</summary>
    internal List<(int Category, int Series, Rect Place)> Marks { get; } = [];

    internal List<(string Text, Rect Place)> Words { get; } = [];

    /// <summary>The inks of the series: a comparison is the quiet one, the others take theirs in their order.</summary>
    internal static int[] InksOf(MatChartData data)
    {
        Queue<int> free = new(data.Series.Any(series => series.IsComparison) ? [0, 2, 3, 4] : [0, 1, 2, 3]);
        var isQuietGiven = false;
        return [.. data.Series.Select(series =>
        {
            if (series.IsComparison && !isQuietGiven)
            {
                isQuietGiven = true;
                return 1;
            }

            return free.Dequeue();
        })];
    }

    public override void Render(DrawingContext context)
    {
        Marks.Clear();
        Words.Clear();
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size)); // the pointer is over the chart also between the marks
        if (_data is not { } data || Bounds.Width < 40 || Bounds.Height < 40)
        {
            return;
        }

        if (data.Kind == MatChartKind.Ring)
        {
            DrawRing(context, data);
        }
        else
        {
            DrawPlane(context, data);
        }

        if (IsFocused && _isKeyboard)
        {
            context.DrawRectangle(null, new Pen(GetValue(FocusRingProperty), 2), new Rect(Bounds.Size).Inflate(1), MatTokens.Size.RadiusSm, MatTokens.Size.RadiusSm);
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new PlotPeer(this);

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (CategoryAt(e.GetPosition(this)) is { } at)
        {
            Selected = at;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Selected = CategoryAt(e.GetPosition(this));
        Focus(NavigationMethod.Pointer);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (!IsFocused)
        {
            Selected = null;
        }
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        _isKeyboard = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
        InvalidateVisual();
    }

    protected override void OnLostFocus(Avalonia.Interactivity.RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        Selected = null;
        InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || _data is not { Labels.Count: > 0 and var count })
        {
            return;
        }

        int? next = e.Key switch
        {
            Key.Right => _selected is { } at ? Math.Min(count - 1, at + 1) : 0,
            Key.Left => _selected is { } at ? Math.Max(0, at - 1) : count - 1,
            Key.Home => 0,
            Key.End => count - 1,
            _ => null,
        };
        if (next is not null)
        {
            e.Handled = true;
            _isKeyboard = true;
            Selected = next;
        }
        else if (e.Key == Key.Escape && _selected is not null)
        {
            e.Handled = true;
            Selected = null;
        }
    }

    private FormattedText Text(string text, double size, IBrush? brush, bool isStrong = false, double? room = null) => new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyle.Normal, isStrong ? FontWeight.SemiBold : FontWeight.Normal), size, brush) { MaxLineCount = 1, MaxTextWidth = room is { } width ? Math.Max(8, width) : double.PositiveInfinity, Trimming = TextTrimming.CharacterEllipsis };

    private void Write(DrawingContext context, string whole, FormattedText text, Point at)
    {
        context.DrawText(text, at);
        Words.Add((whole, new Rect(at, new Size(text.Width, text.Height))));
    }

    // ---- bars and lines

    private void DrawPlane(DrawingContext context, MatChartData data)
    {
        var values = data.Series.SelectMany(series => series.Values.Take(data.Labels.Count)).Select(value => (double)value).ToList();
        var scale = MatChartScale.Of(values.Min(), values.Max());
        var lines = scale.Lines().Select(line => (At: line, Whole: scale.TextOf(line), Text: Text(scale.TextOf(line), MatTokens.Type.FsXs, GetValue(WordsProperty)))).ToList();
        var (top, bottom) = (8d, Bounds.Height - 24);
        var left = Math.Min(Bounds.Width / 2, Math.Ceiling(lines.Max(line => line.Text.Width)) + 8 + Edge);
        _area = new Rect(left, top, Math.Max(1, Bounds.Width - Edge - left), Math.Max(1, bottom - top));
        var band = _area.Width / data.Labels.Count;
        double Y(double value) => bottom - ((value - scale.Low) / (scale.High - scale.Low) * (bottom - top));

        if (_selected is { } chosen)
        {
            var width = Math.Max(2, band);
            context.DrawRectangle(GetValue(BandProperty), null, new Rect(_area.X + ((chosen + 0.5) * band) - (width / 2), top, width, _area.Height), MatTokens.Size.RadiusSm, MatTokens.Size.RadiusSm);
        }

        foreach (var (at, whole, text) in lines)
        {
            var y = Math.Round(Y(at)) + 0.5;
            Write(context, whole, text, new Point(_area.X - 8 - text.Width, y - (text.Height / 2)));
            if (at != 0)
            {
                context.DrawLine(new Pen(GetValue(GridProperty)), new Point(_area.X, y), new Point(_area.Right, y));
            }
        }

        if (data.Kind == MatChartKind.Line)
        {
            DrawLines(context, data, band, Y);
        }
        else
        {
            DrawBars(context, data, band, Y);
        }

        var zero = Math.Round(Y(0)) + 0.5;
        context.DrawLine(new Pen(GetValue(BaseProperty)), new Point(_area.X, zero), new Point(_area.Right, zero));
        DrawCategories(context, data, band);
    }

    /// <summary>
    /// The categories whose marks are drawn: all of them, and where several share a pixel the lowest and the highest one of each. The shape of thousands of values stays, and none of the ends is lost.
    /// </summary>
    internal static IEnumerable<int> Drawn(MatChartSeries series, int count, double band)
    {
        count = Math.Min(count, series.Values.Count);
        if (band >= 1)
        {
            return Enumerable.Range(0, count);
        }

        List<int> drawn = [];
        for (var from = 0; from < count;)
        {
            var column = Math.Floor(from * band);
            var (low, high, to) = (from, from, from);
            for (; to < count && Math.Floor(to * band) == column; to++)
            {
                low = series.Values[to] < series.Values[low] ? to : low;
                high = series.Values[to] > series.Values[high] ? to : high;
            }

            drawn.Add(Math.Min(low, high));
            if (low != high)
            {
                drawn.Add(Math.Max(low, high));
            }

            from = to;
        }

        return drawn;
    }

    private void DrawBars(DrawingContext context, MatChartData data, double band, Func<double, double> y)
    {
        var (inks, sides, zero) = (InksOf(data), data.Series.Count, y(0));
        var gap = Math.Min(Gap, band * 0.3 / Math.Max(1, sides - 1));
        var thick = Math.Max(1, Math.Min(ThickestBar, ((band * 0.7) - (gap * (sides - 1))) / sides));
        for (var side = 0; side < sides; side++)
        {
            var (full, partial) = (InkOf(inks[side]), InkOf(inks[side], isPartial: !data.Series[side].IsComparison)); // what it is compared with is over
            foreach (var at in Drawn(data.Series[side], data.Labels.Count, band))
            {
                var value = (double)data.Series[side].Values[at];
                if (value == 0)
                {
                    continue;
                }

                var x = _area.X + (at * band) + ((band - (thick * sides) - (gap * (sides - 1))) / 2) + (side * (thick + gap));
                var height = Math.Max(1, Math.Abs(y(value) - zero));
                var bar = new Rect(x, value > 0 ? zero - height : zero, thick, height);
                var radius = Math.Min(MatTokens.Size.RadiusSm, Math.Min(thick / 2, height));
                // round where the value ends, straight where it stands on the line of zero
                context.DrawRectangle(data.Partial == at ? partial : full, null, new RoundedRect(bar, value > 0 ? new CornerRadius(radius, radius, 0, 0) : new CornerRadius(0, 0, radius, radius)));
                Marks.Add((at, side, bar));
            }
        }
    }

    private void DrawLines(DrawingContext context, MatChartData data, double band, Func<double, double> y)
    {
        var inks = InksOf(data);
        var hasDots = band >= 14;
        for (var side = data.Series.Count - 1; side >= 0; side--) // the first series lies on top
        {
            var points = Drawn(data.Series[side], data.Labels.Count, band).Select(at => (At: at, Point: new Point(_area.X + ((at + 0.5) * band), y((double)data.Series[side].Values[at])))).ToList();
            var dash = inks[side] switch { 2 => new DashStyle([3, 1.5], 0), 3 => new DashStyle([1, 1], 0), _ => null };
            var runs = !data.Series[side].IsComparison; // what it is compared with is over
            Pen PenOf(bool isPartial) => new(InkOf(inks[side], isPartial && runs), 2, dash, PenLineCap.Flat, PenLineJoin.Round);
            var (full, partial) = (PenOf(false), PenOf(true));
            var solid = points.TakeWhile(point => point.At != data.Partial).Select(point => point.Point).ToList();
            if (solid.Count > 1)
            {
                context.DrawGeometry(null, full, new PolylineGeometry(solid, isFilled: false));
            }

            for (var at = Math.Max(1, solid.Count); at < points.Count; at++) // the way to what is still running, and what comes after it
            {
                context.DrawLine(points[at].At == data.Partial || points[at - 1].At == data.Partial ? partial : full, points[at - 1].Point, points[at].Point);
            }

            foreach (var (at, point) in points)
            {
                var isChosen = at == _selected;
                if (hasDots || isChosen || points.Count == 1)
                {
                    var radius = isChosen ? 5 : 4;
                    context.DrawEllipse(InkOf(inks[side], runs && data.Partial == at), new Pen(Surface, 2), point, radius, radius);
                }

                Marks.Add((at, side, new Rect(point.X - 4, point.Y - 4, 8, 8)));
            }
        }
    }

    /// <summary>The words below the axis: all of them, or every second, third … with the first and the last; one that is too long ends in dots. The whole word stands in the line below the chart and in the table.</summary>
    private void DrawCategories(DrawingContext context, MatChartData data, double band)
    {
        var count = data.Labels.Count;
        // hundreds of categories need not all be measured to see that they do not fit: a word takes at least 20 px
        var every = Math.Max(1, (int)Math.Floor(20 / band));
        // a few long names are cut to the room of their own, so that each stands below its mark
        var room = band >= 64 ? band - 8 : (_area.Width / Math.Min(count, 2)) - 8;
        var left = _area.X - 4; // clear of the lowest mark of the axis
        Dictionary<int, (FormattedText Text, double X)> boxes = [];
        (FormattedText Text, double X) Box(int at)
        {
            if (!boxes.TryGetValue(at, out var box))
            {
                var text = Text(data.Labels[at], MatTokens.Type.FsXs, GetValue(at == _selected ? StrongProperty : WordsProperty), at == _selected, room);
                var middle = _area.X + ((at + 0.5) * band);
                box = boxes[at] = (text, Math.Clamp(middle - (text.Width / 2), left, Math.Max(left, Bounds.Width - Edge - text.Width)));
            }

            return box;
        }

        bool IsClear(int first, int second) => Box(first).X + Box(first).Text.Width + 8 <= Box(second).X;
        List<int> shown;
        while (true)
        {
            shown = [.. Enumerable.Range(0, ((count - 1) / every) + 1).Select(at => at * every)];
            if (shown[^1] != count - 1)
            {
                if (shown.Count > 1 && !IsClear(shown[^1], count - 1))
                {
                    shown.RemoveAt(shown.Count - 1);
                }

                shown.Add(count - 1);
            }

            if (every >= count || shown.Zip(shown.Skip(1)).All(pair => IsClear(pair.First, pair.Second)))
            {
                break;
            }

            every++;
        }

        if (shown.Count > 1 && !IsClear(shown[0], shown[^1]))
        {
            shown.RemoveRange(1, shown.Count - 1);
        }

        foreach (var at in shown)
        {
            var (text, x) = Box(at);
            Write(context, data.Labels[at], text, new Point(x, Bounds.Height - 6 - text.Height + 2));
        }
    }

    // ---- the ring

    private (Point Middle, double Outer, double Inner) Ring => (new Point(Bounds.Width / 2, Bounds.Height / 2), (Math.Min(Bounds.Width, Bounds.Height) / 2) - 5, ((Math.Min(Bounds.Width, Bounds.Height) / 2) - 5) * 0.68);

    /// <summary>Where each part begins and ends, in turns from the top.</summary>
    private static List<(double From, double To)> Turns(MatChartData data)
    {
        var values = data.Series[0].Values.Take(data.Labels.Count).Select(value => (double)value).ToList();
        var (whole, from) = (values.Sum(), 0d);
        return [.. values.Select(value =>
        {
            var begin = from;
            from += value / whole;
            return (begin, from);
        })];
    }

    private void DrawRing(DrawingContext context, MatChartData data)
    {
        var (middle, outer, inner) = Ring;
        var parts = Turns(data);
        for (var at = 0; at < parts.Count; at++)
        {
            var (from, to) = parts[at];
            if (to <= from)
            {
                continue;
            }

            var end = at == _selected ? outer + 4 : outer;
            var geometry = to - from > 0.9999
                ? (Geometry)new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Rect(middle.X - end, middle.Y - end, end * 2, end * 2)), new EllipseGeometry(new Rect(middle.X - inner, middle.Y - inner, inner * 2, inner * 2)))
                : Part(middle, end, inner, from, to);
            context.DrawGeometry(InkOf(at, data.Partial == at), parts.Count(part => part.To > part.From) > 1 ? new Pen(Surface, 2) : null, geometry);
            Marks.Add((at, 0, geometry.Bounds));
        }

        if (data.Total is not { Length: > 0 } total)
        {
            return;
        }

        var word = data.TotalLabel is { Length: > 0 } label ? Text(label, MatTokens.Type.FsXs, GetValue(WordsProperty), room: inner * 1.4) : null;
        var size = MatTokens.Type.FsLg;
        var sum = Text(total, size, GetValue(StrongProperty), isStrong: true);
        if (sum.Width > inner * 1.6)
        {
            sum = Text(total, Math.Max(8, size * inner * 1.6 / sum.Width), GetValue(StrongProperty), isStrong: true); // a long sum is written smaller, never cut
        }

        if (sum.Width > inner * 1.8)
        {
            return; // the ring is too small for it: it would lie across the parts
        }

        var top = middle.Y - (((word?.Height ?? 0) + sum.Height) / 2);
        if (word is not null)
        {
            Write(context, data.TotalLabel!, word, new Point(middle.X - (word.Width / 2), top));
        }

        Write(context, total, sum, new Point(middle.X - (sum.Width / 2), top + (word?.Height ?? 0)));
    }

    private static StreamGeometry Part(Point middle, double outer, double inner, double from, double to)
    {
        Point At(double radius, double turn) => new(middle.X + (radius * Math.Sin(turn * 2 * Math.PI)), middle.Y - (radius * Math.Cos(turn * 2 * Math.PI)));
        var geometry = new StreamGeometry();
        using var draw = geometry.Open();
        draw.BeginFigure(At(outer, from), isFilled: true);
        draw.ArcTo(At(outer, to), new Size(outer, outer), 0, to - from > 0.5, SweepDirection.Clockwise);
        draw.LineTo(At(inner, to));
        draw.ArcTo(At(inner, from), new Size(inner, inner), 0, to - from > 0.5, SweepDirection.CounterClockwise);
        draw.EndFigure(isClosed: true);
        return geometry;
    }

    private int? CategoryAt(Point point)
    {
        if (_data is not { } data)
        {
            return null;
        }

        if (data.Kind != MatChartKind.Ring)
        {
            return _area.Width > 0 && point.X >= _area.X && point.X <= _area.Right ? Math.Clamp((int)((point.X - _area.X) / _area.Width * data.Labels.Count), 0, data.Labels.Count - 1) : null;
        }

        var (middle, outer, inner) = Ring;
        var (x, y) = (point.X - middle.X, middle.Y - point.Y);
        var away = Math.Sqrt((x * x) + (y * y));
        if (away > outer + 6 || away < inner - 6)
        {
            return null;
        }

        var turn = Math.Atan2(x, y) / (2 * Math.PI);
        turn = turn < 0 ? turn + 1 : turn;
        return Turns(data).FindIndex(part => turn >= part.From && turn < part.To) is >= 0 and var at ? at : null;
    }

    private sealed class PlotPeer(MatChartPlot owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

        protected override bool IsContentElementCore() => true;

        protected override bool IsControlElementCore() => true;
    }
}
