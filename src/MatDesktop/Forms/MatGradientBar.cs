using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>The colours of a gradient on a bar: a click between them adds one, a drag moves one, Delete takes the chosen one away.</summary>
public sealed class MatGradientBar : MatHeld
{
    private const double Knob = 16;
    private IReadOnlyList<MatGradientStop> _stops = [];
    private int _chosen;
    private bool _isChanged;

    /// <summary>Where on the knob it was taken: it does not jump under the pointer.</summary>
    private double _grip;

    /// <summary>An empty bar.</summary>
    public MatGradientBar()
    {
        (Focusable, Height, MinWidth, Cursor) = (true, 34, 120, new Cursor(StandardCursorType.Hand));
        FocusAdorner = null;
        this.Use(BorderBrushProperty, "Mat.BorderStrong").Use(ForegroundProperty, "Mat.Accent").Use(BackgroundProperty, "Mat.Surface");
        AutomationProperties.SetName(this, MatText.Get("form.stops"));
        Moved += isMoving =>
        {
            // a click on a colour only chooses it
            if (_isChanged)
            {
                _isChanged = isMoving;
                Changed?.Invoke(_stops, isMoving);
            }
        };
    }

    /// <summary>Another place of a colour, a colour more or one less; true while it is being dragged.</summary>
    public event Action<IReadOnlyList<MatGradientStop>, bool>? Changed;

    /// <summary>Another colour is chosen.</summary>
    public event Action? Chosen;

    /// <summary>The colours, in the order they were made.</summary>
    public IReadOnlyList<MatGradientStop> Stops => _stops;

    /// <summary>The place of the chosen one in <see cref="Stops"/>.</summary>
    public int ChosenIndex => _chosen;

    /// <summary>The colours as others see them.</summary>
    public void Show(IReadOnlyList<MatGradientStop> stops)
    {
        ArgumentNullException.ThrowIfNull(stops);
        _stops = stops;
        _chosen = Math.Clamp(_chosen, 0, Math.Max(0, stops.Count - 1));
        InvalidateVisual();
    }

    /// <summary>Takes the chosen colour away, as long as two stay.</summary>
    public void Remove()
    {
        if (_stops.Count <= MatGradient.Least)
        {
            return;
        }

        Show([.. _stops.Where((_, i) => i != _chosen)]);
        Changed?.Invoke(_stops, false);
        Chosen?.Invoke();
    }

    private double At(double offset) => Knob / 2 + offset * (Bounds.Width - Knob);

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && _stops.Count > 0)
        {
            Focus(NavigationMethod.Pointer);
            var x = e.GetPosition(this).X;
            var near = _stops.Select((stop, i) => (Away: Math.Abs(At(stop.Offset) - x), i)).OrderBy(one => one.Away).ThenBy(one => one.i == _chosen ? 0 : 1).First();
            if (near.Away <= Knob / 2 + 2)
            {
                _chosen = near.i;
            }
            else if (_stops.Count < MatGradient.Most)
            {
                var offset = Place(x);
                _stops = [.. _stops, new MatGradientStop(offset, new MatGradient(0, _stops).ColorAt(offset))];
                _chosen = _stops.Count - 1;
                _isChanged = true;
                Changed?.Invoke(_stops, true);
            }
            else
            {
                e.Handled = true;
                return;
            }

            _grip = x - At(_stops[_chosen].Offset);
            InvalidateVisual();
            Chosen?.Invoke();
        }

        base.OnPointerPressed(e);
    }

    private double Place(double x) => Math.Round(Math.Clamp((x - Knob / 2) / Math.Max(1, Bounds.Width - Knob), 0, 1), 3);

    /// <inheritdoc />
    protected override bool MoveTo(Point at) => _chosen < _stops.Count && Put(Place(at.X - _grip));

    private bool Put(double offset)
    {
        if (_stops[_chosen].Offset == offset)
        {
            return false;
        }

        _stops = [.. _stops.Select((stop, i) => i == _chosen ? stop with { Offset = offset } : stop)];
        InvalidateVisual();
        return _isChanged = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        switch (e.Key)
        {
            case Key.Left or Key.Right when _stops.Count > 0:
                var by = (e.Key == Key.Right ? 1 : -1) * (e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 0.1 : 0.01);
                if (Put(Math.Round(Math.Clamp(_stops[_chosen].Offset + by, 0, 1), 3)))
                {
                    _isChanged = false;
                    Changed?.Invoke(_stops, false);
                    Chosen?.Invoke();
                }

                break;
            case Key.Delete or Key.Back:
                Remove();
                break;
            default:
                base.OnKeyDown(e);
                return;
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (_stops.Count == 0)
        {
            return;
        }

        var bar = new Rect(Knob / 2, 8, Math.Max(0, Bounds.Width - Knob), Bounds.Height - 16);
        context.DrawRectangle(MatColorChip.BrushOf(new MatGradient(90, _stops), 90), new Pen(BorderBrush), new RoundedRect(bar, 5));
        foreach (var i in Enumerable.Range(0, _stops.Count).OrderBy(i => i == _chosen))
        {
            var middle = new Point(At(_stops[i].Offset), Bounds.Height / 2);
            context.DrawEllipse(Background, new Pen(i == _chosen ? Foreground : BorderBrush, i == _chosen ? 2 : 1), middle, Knob / 2, Knob / 2);
            context.DrawEllipse(MatColorChip.BrushOf(_stops[i].Color), null, middle, Knob / 2 - 3, Knob / 2 - 3);
        }
    }
}
