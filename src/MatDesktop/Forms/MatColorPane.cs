using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace MatDesktop;

/// <summary>
/// A colour to choose: the wheel, its light and its digits, the colours somebody has ready, none, and a gradient where the field has one. A value is six digits (<c>ff5470</c> with its
/// sign), a <see cref="MatGradient"/>, or null for none.
/// </summary>
public sealed class MatColorPane : StackPanel
{
    private readonly MatColorWheel _wheel = new();
    private readonly MatValueSlider _light = new() { Height = 24 };
    private readonly MatHexField _hex = new();
    private readonly ToggleButton? _none;
    private readonly List<ToggleButton> _swatches = [];
    private readonly StackPanel _plain = new() { Spacing = 10 };
    private readonly GradientPart? _graded;
    private readonly ToggleButton[] _tabs = [];
    private MatHsv _color = new(0, 0, 1);
    private bool _hasColor;

    /// <summary>The pane of a field: its <see cref="MatField.None"/>, <see cref="MatField.Sets"/>, <see cref="MatField.Gradients"/> and <see cref="MatField.Takes"/>.</summary>
    public MatColorPane(MatField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        (Spacing, Width) = (10, 268);
        AutomationProperties.SetName(_wheel, MatText.Get("form.wheel"));
        AutomationProperties.SetName(_light, MatText.Get("form.light"));
        _wheel.Moved += isMoving => Paint(_wheel.Color, isMoving);
        _light.Moved += isMoving => Paint(_color with { Light = _light.Value }, isMoving);
        _hex.Changed += color => Paint(MatHsv.From(color, _color.Hue), isMoving: false);
        _hex.Typing += () => Typing?.Invoke();

        var digits = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 4, Children = { _hex } };
        if (field.Takes)
        {
            var take = MatOptions.IconButton("pipette", MatText.Get("form.take"));
            take.Click += (_, _) => Taking?.Invoke();
            Grid.SetColumn(take, 1);
            digits.Children.Add(take);
        }

        var side = new StackPanel { Spacing = 10, VerticalAlignment = VerticalAlignment.Center, Children = { digits, _light } };
        if (field.None is { } none)
        {
            _none = MatOptions.Chip(none);
            _none.HorizontalAlignment = HorizontalAlignment.Left;
            _none.Click += (_, _) => Choose(null);
            side.Children.Add(_none);
        }

        Grid.SetColumn(side, 1);
        _plain.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 20, Margin = new Thickness(6, 6, 0, 6), Children = { _wheel, side } });
        foreach (var set in field.Sets?.Where(set => set.Colors.Count > 0) ?? [])
        {
            _plain.Children.Add(Heading(set.Text));
            _plain.Children.Add(Swatches(set));
        }

        if (field.Gradients is { } ready)
        {
            _graded = new GradientPart(ready) { IsVisible = false };
            _graded.Changed += (value, isMoving) =>
            {
                Value = value;
                Changed?.Invoke(value, isMoving);
            };
            _graded.Typing += () => Typing?.Invoke();
            _tabs = [MatOptions.Segment(MatText.Get("form.color")), MatOptions.Segment(MatText.Get("form.gradient"))];
            for (var i = 0; i < _tabs.Length; i++)
            {
                var isGradient = i == 1;
                _tabs[i].Click += (_, _) => Turn(isGradient);
            }

            Children.Add(MatOptions.Segments(MatText.Get("form.fill"), _tabs));
            Turn(isGradient: false);
            Children.Add(_plain);
            Children.Add(_graded);
        }
        else
        {
            Children.Add(_plain);
        }
    }

    /// <summary>Another value; true while it still moves.</summary>
    public event Action<object?, bool>? Changed;

    /// <summary>Somebody begins to type or is done with it.</summary>
    public event Action? Typing;

    /// <summary>Somebody wants to take a colour from the screen: the program has to do that.</summary>
    public event Action? Taking;

    /// <summary>What is chosen.</summary>
    public object? Value { get; private set; }

    /// <summary>Somebody holds something: what others say has to wait.</summary>
    public bool IsHeld => _wheel.IsHeld || _light.IsHeld || _graded?.IsHeld == true;

    /// <summary>The value as others see it.</summary>
    public void Show(object? value)
    {
        if (IsHeld)
        {
            return;
        }

        var isOther = value is MatGradient != Value is MatGradient;
        Value = value;
        if (value is MatGradient gradient)
        {
            _graded?.Show(gradient);
        }
        else if (MatHsv.Hex(value as string) is { } hex)
        {
            // the hue of a grey is not in its numbers: the wheel keeps the one it had
            Take(_color.ToHex() == hex ? _color : MatHsv.From(hex, _color.Hue));
            _graded?.Offer(hex);
        }

        ShowChosen();
        if (isOther)
        {
            Turn(value is MatGradient);
        }
    }

    private void Turn(bool isGradient)
    {
        if (_graded is null)
        {
            return;
        }

        (_plain.IsVisible, _graded.IsVisible) = (!isGradient, isGradient);
        (_tabs[0].IsChecked, _tabs[1].IsChecked) = (!isGradient, isGradient);
    }

    private void ShowChosen()
    {
        var hex = Value is string text ? MatHsv.Hex(text) : null;
        _hasColor = hex is not null;
        _hex.Show(hex ?? string.Empty);
        (_wheel.Opacity, _light.Opacity) = _hasColor ? (1, 1) : (0.45, 0.45);
        if (_none is not null)
        {
            _none.IsChecked = Value is null;
        }

        foreach (var swatch in _swatches)
        {
            swatch.IsChecked = swatch.Tag as string == hex;
        }
    }

    private void Paint(MatHsv next, bool isMoving)
    {
        Take(next);
        Value = next.ToHex();
        ShowChosen();
        Changed?.Invoke(Value, isMoving);
    }

    private void Choose(string? color)
    {
        if (color is not null)
        {
            Take(MatHsv.From(color, _color.Hue));
        }

        Value = color;
        ShowChosen();
        Changed?.Invoke(color, false);
    }

    private void Take(MatHsv next)
    {
        (_color, _wheel.Color) = (next, next);
        if (!_light.IsHeld)
        {
            _light.Value = next.Light;
        }
    }

    private WrapPanel Swatches(MatColorSet set)
    {
        var row = new WrapPanel { ItemSpacing = 4, LineSpacing = 4 };
        AutomationProperties.SetName(row, set.Text);
        foreach (var color in set.Colors.Select(MatHsv.Hex).OfType<string>())
        {
            var chip = new MatColorChip();
            chip.Show(color);
            var swatch = new ToggleButton { Content = chip, Tag = color, Focusable = false, Width = 23, Height = 23, MinHeight = 0, Padding = new Thickness(1), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch }.Themed("MatRibbon.Toggle");
            AutomationProperties.SetName(swatch, color);
            ToolTip.SetTip(swatch, color);
            swatch.Click += (_, _) => Choose(color);
            _swatches.Add(swatch);
            row.Children.Add(swatch);
        }

        return row;
    }

    private static TextBlock Heading(string text) => MatOptions.Words(text);

    /// <summary>The second page: the bar with the colours, the chosen one, the direction, and the ready ones.</summary>
    private sealed class GradientPart : StackPanel
    {
        private readonly MatGradientBar _bar = new();
        private readonly MatColorChip _preview = new() { Width = 44, Height = 44, CornerRadius = new CornerRadius(8) };
        private readonly MatColorButton _stop = new(new MatField("colour", MatText.Get("form.stop"), "stop"));
        private readonly MatField _placeField = new("number", MatText.Get("form.stopPlace"), "place", 0, 100);
        private readonly MatField _angleField = new("slider", MatText.Get("form.angle"), "angle", 0, 360, Unit: "°");
        private readonly MatNumberField _place;
        private readonly MatNumberField _angle;
        private readonly MatValueSlider _turn = new() { Height = 24 };
        private readonly Button _remove = MatOptions.IconButton("trash", MatText.Get("form.stopRemove"));
        private MatGradient _value = MatGradient.From(new MatHsv(200, 0.7, 0.8).ToHex());

        public GradientPart(IReadOnlyList<MatGradientChoice> ready)
        {
            Spacing = 10;
            (_place, _angle) = (new MatNumberField(_placeField), new MatNumberField(_angleField));
            AutomationProperties.SetName(_turn, _angleField.Label);
            _bar.Changed += (stops, isMoving) => Send(_value with { Stops = stops }, isMoving);
            _bar.Chosen += ShowAll;
            _stop.Changed += (color, isMoving) =>
            {
                if (color is string hex)
                {
                    Send(_value with { Stops = [.. _value.Stops.Select((stop, i) => i == _bar.ChosenIndex ? stop with { Color = hex } : stop)] }, isMoving);
                }
            };
            _place.Changed += (value, isMoving) => Send(_value with { Stops = [.. _value.Stops.Select((stop, i) => i == _bar.ChosenIndex ? stop with { Offset = Math.Round(value / 100, 3) } : stop)] }, isMoving);
            _place.Typing += () => Typing?.Invoke();
            _angle.Changed += (value, isMoving) => Send(_value with { Angle = Math.Round(value) }, isMoving);
            _angle.Typing += () => Typing?.Invoke();
            _turn.Moved += isMoving => Send(_value with { Angle = _angleField.ValueAt(_turn.Value) }, isMoving);
            _remove.Click += (_, _) => _bar.Remove();

            Children.Add(Row("*,Auto", 10, _bar, _preview));
            Children.Add(Row("Auto,*,Auto,Auto,Auto", 8, _stop, new Panel(), _place, MatOptions.Words("%"), _remove));
            Children.Add(Row("Auto,*,Auto,Auto", 8, MatOptions.Words(_angleField.Label), _turn, _angle, MatOptions.Words("°")));
            Children.Add(new TextBlock { Text = MatText.Get("form.gradientHint") }.Themed("MatText.Faint").Use(TextBlock.FontSizeProperty, "Mat.FontSizeXs"));
            if (ready.Count > 0)
            {
                Children.Add(Heading(MatText.Get("form.ready")));
                var tiles = new UniformGrid { Columns = 5, ColumnSpacing = 6, RowSpacing = 6 };
                foreach (var one in ready.Where(one => one.Stops.Count >= MatGradient.Least && one.Stops.All(stop => MatHsv.Hex(stop.Color) is not null)))
                {
                    var gradient = new MatGradient(one.Angle, one.Stops);
                    var chip = new MatColorChip { Height = 30 };
                    chip.Show(gradient);
                    var tile = new Button { Content = chip, Focusable = false, MinHeight = 0, Padding = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch }.Themed("MatButton.Ghost");
                    AutomationProperties.SetName(tile, one.Text);
                    ToolTip.SetTip(tile, one.Text);
                    tile.Click += (_, _) => Send(gradient, isMoving: false);
                    tiles.Children.Add(tile);
                }

                Children.Add(tiles);
            }

            Take(_value);
        }

        public event Action<MatGradient, bool>? Changed;

        public event Action? Typing;

        public bool IsHeld => _bar.IsHeld || _turn.IsHeld || _stop.IsHeld;

        public void Show(MatGradient gradient)
        {
            // it comes back sorted: the colour that is chosen stays the same one
            var isSame = _value.Angle == gradient.Angle && _value.Stops.OrderBy(stop => stop.Offset).SequenceEqual(gradient.Stops.OrderBy(stop => stop.Offset));
            if (!isSame)
            {
                Take(gradient);
            }
        }

        /// <summary>Somebody has a plain colour: a gradient begins with it.</summary>
        public void Offer(string hex) => Take(MatGradient.From(hex));

        private static Grid Row(string columns, double spacing, params Control[] parts)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions(columns), ColumnSpacing = spacing };
            for (var i = 0; i < parts.Length; i++)
            {
                Grid.SetColumn(parts[i], i);
                row.Children.Add(parts[i]);
            }

            return row;
        }

        private void Send(MatGradient next, bool isMoving)
        {
            Take(next);
            Changed?.Invoke(next with { Stops = [.. next.Stops.OrderBy(stop => stop.Offset)] }, isMoving);
        }

        private void Take(MatGradient next)
        {
            _value = next;
            _bar.Show(next.Stops);
            ShowAll();
        }

        private void ShowAll()
        {
            var stop = _value.Stops[_bar.ChosenIndex];
            _stop.Show(stop.Color);
            _place.Show(stop.Offset * 100);
            _angle.Show(_value.Angle);
            if (!_turn.IsHeld)
            {
                _turn.Value = _angleField.PlaceOf(_value.Angle);
            }

            _preview.Show(_value);
            _remove.IsEnabled = _value.Stops.Count > MatGradient.Least;
        }
    }
}
