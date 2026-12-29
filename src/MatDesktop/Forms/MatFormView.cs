using System.Globalization;
using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>
/// The fields of a <see cref="MatForm"/> one below the other: beside what they change, in a flyout, or in a dialog. What stands in them comes with <see cref="Show"/>, what somebody does goes out with
/// <see cref="Filled"/> at once. Every kind of field has one function here; a program adds its own with <see cref="MatFormKinds"/>.
/// </summary>
public sealed class MatFormView : StackPanel
{
    private readonly MatFormKinds? _own;
    private readonly bool _isInDialog;
    private readonly List<Block> _blocks = [];

    /// <summary>Values that are only on their way as something that moves.</summary>
    private readonly Dictionary<string, object?> _moving = [];

    /// <summary>Draws a form.</summary>
    /// <param name="form">What it asks.</param>
    /// <param name="isInDialog">With room, and with the keys in every field; else the keys stay with what is being edited.</param>
    /// <param name="pictures">For tiles and lists with pictures.</param>
    /// <param name="own">The kinds of the program.</param>
    public MatFormView(MatForm form, bool isInDialog = false, MatPictures? pictures = null, MatFormKinds? own = null)
    {
        ArgumentNullException.ThrowIfNull(form);
        (Form, _isInDialog, Pictures, _own, Spacing) = (form, isInDialog, pictures, own, isInDialog ? 16 : 10);
        Draw();
    }

    /// <param name="Field">What it is.</param>
    /// <param name="Node">What stands there.</param>
    /// <param name="Show">Its value; none when nothing is said of it.</param>
    private sealed record Part(MatField Field, Control Node, Action<JsonElement?> Show);

    /// <summary>Fields that stand together: one alone, two beside each other, or what a switch switches.</summary>
    /// <param name="Fields">What they are.</param>
    /// <param name="Mark">The same for the same fields.</param>
    /// <param name="Node">What stands there.</param>
    /// <param name="Parts">The fields as they are drawn.</param>
    /// <param name="Inside">What a switch switches: hidden when nothing of it has a use.</param>
    private sealed record Block(IReadOnlyList<MatField> Fields, string Mark, Control Node, IReadOnlyList<Part> Parts, StackPanel? Inside);

    /// <summary>The form that is drawn.</summary>
    public MatForm Form { get; private set; }

    /// <summary>The pictures of tiles and lists.</summary>
    public MatPictures? Pictures { get; }

    /// <summary>What <see cref="Show"/> said last.</summary>
    public MatFormState? State { get; private set; }

    /// <summary>Somebody has changed a field: its key, the value (a number, words, true, a colour, a <see cref="MatGradient"/>, null), and whether it still moves.</summary>
    public event Action<string, object?, bool>? Filled;

    /// <summary>Somebody has begun to type or is done, or a list or a colour has opened or closed.</summary>
    public event Action? KeysChanged;

    /// <summary>Somebody wants to take the colour of this field from the screen.</summary>
    public event Action<string>? Taking;

    /// <summary>Somebody writes in a field, or a colour is open.</summary>
    public bool HasKeys => IsTyping || Parts.Any(part => MatFormKinds.IsOpenIn(part.Node));

    /// <summary>Somebody writes in a field.</summary>
    public bool IsTyping => Parts.Any(part => part.Node.IsKeyboardFocusWithin && MatFormKinds.IsText(TopLevel.GetTopLevel(part.Node)?.FocusManager?.GetFocusedElement()));

    /// <summary>The first field one can write in.</summary>
    public Control? First => Parts.Select(part => part.Node).SelectMany(node => new[] { node, (node as ContentControl)?.Content as Control }).OfType<TextBox>().FirstOrDefault();

    private IEnumerable<Part> Parts => _blocks.SelectMany(block => block.Parts);

    /// <summary>The same form with other fields: those that stay keep what somebody has typed, held or scrolled in them.</summary>
    public void Change(MatForm form)
    {
        ArgumentNullException.ThrowIfNull(form);
        Form = form;
        Draw();
        if (State is { } state)
        {
            Show(state);
        }
    }

    /// <summary>What stands in the fields.</summary>
    public void Show(MatFormState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        State = state;
        foreach (var part in Parts)
        {
            part.Node.IsVisible = part.Field.Key.Length == 0 || !state.Hidden.Contains(part.Field.Key);
            part.Node.IsEnabled = part.Field.Key.Length == 0 || state.Off?.Contains(part.Field.Key) != true;
            part.Show(state.Values.TryGetValue(part.Field.Key, out var value) ? value : null);
        }

        foreach (var block in _blocks)
        {
            if (block.Inside is { } inside)
            {
                inside.IsVisible = inside.Children.Any(node => node.IsVisible);
            }
            else if (block.Parts.Count > 1)
            {
                block.Node.IsVisible = block.Parts.Any(part => part.Node.IsVisible);
            }
        }
    }

    /// <summary>What was only on its way arrives for good: before a button that takes all of it.</summary>
    public void Flush()
    {
        foreach (var (key, value) in _moving.ToList())
        {
            Fill(key, value);
        }
    }

    /// <summary>For the kinds of a program: a field has another value.</summary>
    public void Fill(string key, object? value, bool isMoving = false)
    {
        if (isMoving)
        {
            _moving[key] = value;
        }
        else
        {
            _moving.Remove(key);
        }

        Filled?.Invoke(key, value, isMoving);
    }

    /// <summary>For the kinds of a program: what was on its way is not meant any more.</summary>
    public void Drop(string key) => _moving.Remove(key);

    /// <summary>For the kinds of a program: they have taken the keys or given them back.</summary>
    public void ChangeKeys() => KeysChanged?.Invoke();

    // ---------------------------------------------------------------------------------------- the blocks

    private void Draw()
    {
        var wanted = Sort(Form.Fields.Where(field => field.IsWhole && Knows(field.Kind)).ToList()).Select(fields => (Fields: fields, Mark: JsonSerializer.Serialize(fields))).ToList();
        var old = _blocks.ToList();
        _blocks.Clear();
        foreach (var (fields, mark) in wanted)
        {
            var kept = old.FirstOrDefault(block => block.Mark == mark);
            if (kept is not null)
            {
                old.Remove(kept);
            }

            _blocks.Add(kept ?? Make(fields, mark));
        }

        // only what has gone or come is touched: a field that is taken out loses the keys
        Children.RemoveAll(old.Select(block => block.Node));
        for (var at = 0; at < _blocks.Count; at++)
        {
            var node = _blocks[at].Node;
            var from = Children.IndexOf(node);
            if (from < 0)
            {
                Children.Insert(at, node);
            }
            else if (from != at)
            {
                Children.Move(from, at);
            }
        }
    }

    private bool Knows(string kind) => _own?.Find(kind) is not null || Kinds.Contains(kind);

    private static List<IReadOnlyList<MatField>> Sort(List<MatField> fields)
    {
        var all = new List<List<MatField>>();
        var isInSwitch = false;
        foreach (var field in fields)
        {
            if (field.Kind == "switch")
            {
                isInSwitch = true;
                all.Add([field]);
            }
            else if (field.Kind == "heading")
            {
                // something else begins, also below a switch
                isInSwitch = false;
                all.Add([field]);
            }
            else if (isInSwitch)
            {
                all[^1].Add(field);
            }
            else if (field.Pair && all.Count > 0 && all[^1] is [{ Pair: true }])
            {
                all[^1].Add(field);
            }
            else
            {
                all.Add([field]);
            }
        }

        return [.. all];
    }

    private Block Make(IReadOnlyList<MatField> fields, string mark)
    {
        var parts = fields.Select(Make).OfType<Part>().ToList();
        if (fields[0].Kind == "switch")
        {
            return Section(fields, mark, parts);
        }

        if (fields[0].Pair)
        {
            var pair = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 14 };
            for (var i = 0; i < parts.Count; i++)
            {
                Grid.SetColumn(parts[i].Node, i);
                pair.Children.Add(parts[i].Node);
            }

            return new Block(fields, mark, pair, parts, null);
        }

        return new Block(fields, mark, parts[0].Node, parts, null);
    }

    private Block Section(IReadOnlyList<MatField> fields, string mark, List<Part> parts)
    {
        var head = new Panel { Children = { parts[0].Node } };
        var inside = new StackPanel { Spacing = Spacing };
        for (var i = 1; i < parts.Count; i++)
        {
            if (parts[i].Field.Kind == "colour" && head.Children.Count == 1)
            {
                // beside the name of what it belongs to
                var row = (Panel)parts[i].Node;
                var button = row.Children.OfType<MatColorButton>().Single();
                row.Children.Clear();
                button.HorizontalAlignment = HorizontalAlignment.Right;
                head.Children.Add(button);
                parts[i] = parts[i] with { Node = button };
            }
            else
            {
                inside.Children.Add(parts[i].Node);
            }
        }

        var isFirst = Form.Fields.Where(field => field.IsWhole).FirstOrDefault(field => field.Kind == "switch") == fields[0];
        var node = new Border { BorderThickness = new Thickness(0, isFirst ? 0 : 1, 0, 0), Padding = new Thickness(0, isFirst ? 0 : 8, 0, 0), Child = new StackPanel { Spacing = 6, Children = { head, inside } } }.Use(BorderBrushProperty, "Mat.Border");
        return new Block(fields, mark, node, parts, inside);
    }

    // ---------------------------------------------------------------------------------------- the kinds of fields

    private static readonly HashSet<string> Kinds = ["slider", "number", "text", "choice", "list", "toggle", "switch", "colour", "paint", "lines", "steps", "sizes", "anchor", "note", "hint", "heading", "keys", "date", "button", "buttons", "tiles", "pick"];

    /// <returns>Null for a kind this program does not know.</returns>
    private Part? Make(MatField field)
    {
        if (_own?.Find(field.Kind) is { } make)
        {
            var (node, show) = make(field, this);
            return new Part(field, node, show);
        }

        return field.Kind switch
        {
            "slider" => Slider(field),
            "number" => Number(field),
            "text" or "lines" => Text(field),
            "choice" => _isInDialog ? Cards(field) : Tabs(field),
            "list" => List(field),
            "toggle" or "switch" => Toggle(field),
            "colour" => Color(field),
            "paint" => Paint(field),
            "steps" => Steps(field),
            "sizes" => Sizes(field),
            "anchor" => Anchor(field),
            "note" => Note(field),
            "hint" => new Part(field, Wrapped(field.Label, _isInDialog ? null : "MatText.Muted", _isInDialog ? null : "Mat.FontSizeSm"), _ => { }),
            "heading" => new Part(field, Heading(field.Label), _ => { }),
            "keys" => Keys(field),
            "date" => Date(field),
            "button" => Buttons(field with { Options = [new MatChoice(string.Empty, field.Label, field.Icon)] }),
            "buttons" => Buttons(field),
            "tiles" => Tiles(field),
            "pick" => Pick(field),
            _ => null,
        };
    }

    private Part Slider(MatField field)
    {
        var slider = new MatValueSlider { Height = 24, Focusable = _isInDialog, Origin = field.Min < 0 && field.Max > 0 ? field.PlaceOf(0) : 0 };
        AutomationProperties.SetName(slider, field.Title ?? field.Label);
        MatNumberField? number = null;
        var value = MatOptions.Words(string.Empty, isStrong: true);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        void Write(double now)
        {
            value.Text = field.Write(now);
            number?.Show(now * field.Times);
        }

        void Send(bool isMoving)
        {
            var now = field.ValueAt(slider.Value);
            Write(now);
            Fill(field.Key, now, isMoving);
        }

        slider.Moved += Send;
        slider.KeyDown += (_, e) =>
        {
            if (e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down))
            {
                return;
            }

            slider.Value = field.PlaceOf(field.Fit(field.ValueAt(slider.Value) + (e.Key is Key.Right or Key.Up ? field.Step : -field.Step)));
            Send(isMoving: false);
            e.Handled = true;
        };

        Control node;
        if (field.Exact)
        {
            number = new MatNumberField(field with { Min = field.Min * field.Times, Max = field.Max * field.Times, Step = field.Step * field.Times });
            number.Changed += (typed, isMoving) =>
            {
                var now = Math.Clamp(typed / field.Times, field.Min, field.Max);
                slider.Value = field.PlaceOf(now);
                FillTyped(field.Key, now, isMoving);
            };
            number.Typing += ChangeKeys;
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 6, Children = { slider, number } };
            Grid.SetColumn(number, 1);
            (number.Margin, slider.VerticalAlignment) = (new Thickness(6, 0, 0, 0), VerticalAlignment.Center);
            if (field.Unit.Length > 0)
            {
                var unit = MatOptions.Words(field.Unit);
                unit.MinWidth = 20;
                Grid.SetColumn(unit, 2);
                row.Children.Add(unit);
            }

            node = field.Label.Length > 0 ? new StackPanel { Spacing = 2, Children = { MatOptions.Words(field.Label), row } } : row;
        }
        else
        {
            node = new StackPanel { Children = { new Panel { Children = { MatOptions.Words(field.Label), value } }, slider } };
        }

        return new Part(field, node, now =>
        {
            if (slider.IsHeld || NumberOf(now) is not { } shown)
            {
                return;
            }

            slider.Value = field.PlaceOf(shown);
            Write(shown);
        });
    }

    private Part Number(MatField field)
    {
        var box = new MatNumberField(field, _isInDialog);
        box.Changed += (value, isMoving) => FillTyped(field.Key, value, isMoving);
        box.Typing += ChangeKeys;
        if (field.Unit.Length > 0)
        {
            var unit = MatOptions.Words(field.Unit);
            unit.Margin = new Thickness(0, 0, _isInDialog ? 11 : 8, 0);
            box.InnerRightContent = unit;
        }

        box.Width = double.NaN;
        return new Part(field, Labelled(field, box), now =>
        {
            if (NumberOf(now) is { } number)
            {
                box.Show(number);
            }
        });
    }

    /// <summary>Leaving a field says its value a second time: a button may have taken it already.</summary>
    private void FillTyped(string key, double value, bool isMoving)
    {
        if (isMoving || _moving.ContainsKey(key))
        {
            Fill(key, value, isMoving);
        }
    }

    private Part Text(MatField field)
    {
        var box = new MatTextField(field.Title ?? field.Label, field.Most, field.Placeholder);
        if (field.Kind == "lines")
        {
            (box.AcceptsReturn, box.TextWrapping, box.MinHeight, box.MaxHeight, box.VerticalContentAlignment) = (true, TextWrapping.Wrap, 58, 130, VerticalAlignment.Top);
        }

        box.Changed += text => Fill(field.Key, text, isMoving: true);
        box.GotFocus += (_, _) => ChangeKeys();
        box.LostFocus += (_, _) =>
        {
            if (_moving.TryGetValue(field.Key, out var text))
            {
                Fill(field.Key, text);
            }

            ChangeKeys();
        };
        return new Part(field, Labelled(field, box), now => box.Show(TextOf(now) ?? string.Empty));
    }

    /// <summary>A day, as 2027-01-31; empty for none.</summary>
    private Part Date(MatField field)
    {
        var button = new MatDateField(field.Title ?? field.Label, field.None);
        button.Chosen += day => Fill(field.Key, day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty);
        return new Part(field, Labelled(field, button), now => button.Show(DateOnly.TryParseExact(TextOf(now), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null));
    }

    /// <summary>The form keeps the distances, not each field.</summary>
    private static Control Labelled(MatField field, Control content) => field.Label.Length == 0 ? content : new MatFormField { Label = field.Label, Content = content, Margin = default };

    /// <summary>One of a few beside each other, where there is little room.</summary>
    private Part Tabs(MatField field)
    {
        var buttons = field.Options!.Select(option =>
        {
            var button = MatOptions.Segment(option.Text, option.Icon);
            button.Tag = option.Value;
            button.Click += (_, _) =>
            {
                Check(button.Parent as Panel, option.Value);
                Fill(field.Key, option.Value);
            };
            return button;
        }).ToArray();
        return new Part(field, Labelled(field, MatOptions.Segments(field.Title ?? field.Label, buttons)), now => Check(buttons, TextOf(now)));
    }

    /// <summary>The same with room for it.</summary>
    private Part Cards(MatField field)
    {
        var row = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        foreach (var option in field.Options!)
        {
            var words = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            if (option.Swatch is { } swatch)
            {
                words.Children.Add(SwatchOf(swatch));
            }
            else if (option.Icon is { } icon)
            {
                words.Children.Add(new MatIcon { Icon = icon, Size = 16, VerticalAlignment = VerticalAlignment.Center });
            }

            words.Children.Add(new TextBlock { Text = option.Text, VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(Card(option, words, new Thickness(12, 0), 34, value => Fill(field.Key, value)));
        }

        return new Part(field, Labelled(field, row), now => Check(row, TextOf(now)));
    }

    private Part List(MatField field)
    {
        var box = new MatChoiceBox(field.Title ?? field.Label) { HorizontalAlignment = HorizontalAlignment.Stretch };
        box.Fill(field.Options!);
        box.Chosen += value => Fill(field.Key, value);
        box.DropDownClosed += (_, _) => ChangeKeys();
        return new Part(field, Labelled(field, box), now => box.Show(TextOf(now)));
    }

    private ToggleButton Card(MatChoice option, Control content, Thickness padding, double height, Action<string> choose)
    {
        var button = new ToggleButton { Content = content, Tag = option.Value, Height = height, MinHeight = 0, Padding = padding, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center, Focusable = _isInDialog }.Themed("MatRibbon.GalleryEntry");
        AutomationProperties.SetName(button, option.Text);
        button.Click += (_, _) =>
        {
            // the other side says which one it is: until then this one
            Check(button.Parent as Panel, option.Value);
            choose(option.Value);
        };
        return button;
    }

    private static void Check(Panel? all, string? value) => Check(all?.Children.OfType<ToggleButton>() ?? [], value);

    private static void Check(IEnumerable<ToggleButton> all, string? value)
    {
        foreach (var button in all)
        {
            button.IsChecked = value is not null && button.Tag as string == value;
        }
    }

    private static Border SwatchOf(string kind)
    {
        var bright = new SolidColorBrush(MatColorWheel.Parse(new MatHsv(0, 0, 1)));
        var swatch = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center, ClipToBounds = true }.Use(BorderBrushProperty, "Mat.BorderStrong");
        switch (kind)
        {
            case "white":
                swatch.Background = bright;
                break;
            case "none":
                var grey = new SolidColorBrush(MatColorWheel.Parse(new MatHsv(0, 0, 0.79)));
                var squares = new UniformGrid { Columns = 2, Rows = 2 };
                for (var i = 0; i < 4; i++)
                {
                    squares.Children.Add(new Border { Background = i is 0 or 3 ? bright : grey });
                }

                swatch.Child = squares;
                break;
            default:
                // the background colour stands somewhere else; here it is only meant
                swatch.Child = new MatIcon { Icon = "droplet", Size = 11 };
                break;
        }

        return swatch;
    }

    private Part Toggle(MatField field)
    {
        var isSwitch = field.Kind == "switch";
        var box = new CheckBox { Content = new TextBlock { Text = field.Label, TextWrapping = isSwitch ? TextWrapping.NoWrap : TextWrapping.Wrap, FontWeight = isSwitch ? FontWeight.Medium : FontWeight.Normal }, MinHeight = isSwitch ? 28 : 0, Focusable = _isInDialog, HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(box, field.Title ?? field.Label);
        box.Click += (_, _) => Fill(field.Key, box.IsChecked == true);
        return new Part(field, box, now => box.IsChecked = now?.ValueKind == JsonValueKind.True);
    }

    private Part Color(MatField field)
    {
        var button = new MatColorButton(field) { HorizontalAlignment = HorizontalAlignment.Right };
        button.Changed += (color, isMoving) => Fill(field.Key, color, isMoving);
        button.OpenChanged += ChangeKeys;
        button.Taking += () => Taking?.Invoke(field.Key);
        return new Part(field, new Panel { Children = { MatOptions.Words(field.Label), button } }, now => button.Show(ColorOf(now)));
    }

    private Part Paint(MatField field)
    {
        var pane = new MatColorPane(field);
        pane.Changed += (color, isMoving) => Fill(field.Key, color, isMoving);
        pane.Typing += ChangeKeys;
        pane.Taking += () => Taking?.Invoke(field.Key);
        AutomationProperties.SetName(pane, field.Title ?? field.Label);
        return new Part(field, pane, now => pane.Show(ColorOf(now)));
    }

    /// <summary>Six digits, a <see cref="MatGradient"/>, or null.</summary>
    public static object? ColorOf(JsonElement? value) => value is not { } some ? null : some.ValueKind == JsonValueKind.String ? MatHsv.Hex(some.GetString()) : MatGradient.Read(some);

    /// <summary>Buttons that set other fields.</summary>
    private Part Steps(MatField field)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        AutomationProperties.SetName(row, field.Label);
        foreach (var option in field.Options!)
        {
            var button = new Button { Content = option.Text, Height = 28, MinHeight = 0, Padding = new Thickness(10, 0) }.Use(TemplatedControl.FontSizeProperty, "Mat.FontSizeSm");
            AutomationProperties.SetName(button, option.Text);
            button.Click += (_, _) => Fill(field.Key, option.Value);
            row.Children.Add(button);
        }

        return new Part(field, row, _ => { });
    }

    /// <summary>Things to do, or one of several that do not stand in a row: with a value one of them is on.</summary>
    private Part Buttons(MatField field)
    {
        Panel row = field.Columns > 0 ? new UniformGrid { Columns = field.Columns, ColumnSpacing = 8, RowSpacing = 8 } : new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
        AutomationProperties.SetName(row, field.Title ?? field.Label);
        foreach (var option in field.Options!)
        {
            Button button;
            if (option.Icon is { } icon && option.Text.Length > 0 && option.Detail is null)
            {
                button = new Button { Content = new MatIconLabel(icon, option.Text), Height = 32, MinHeight = 0, Padding = new Thickness(10, 0), Focusable = _isInDialog, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left }.Use(TemplatedControl.FontSizeProperty, "Mat.FontSizeSm");
                AutomationProperties.SetName(button, option.Text);
            }
            else if (option.Icon is { } alone)
            {
                // the words are only its name
                button = MatOptions.IconButton(alone, option.Detail ?? option.Text);
            }
            else
            {
                button = MatOptions.Chip(option.Text);
            }

            button.Tag = option.Value;
            button.Click += (_, _) => Fill(field.Key, option.Value);
            row.Children.Add(button);
        }

        return new Part(field, row, now => Check(row, TextOf(now)));
    }

    /// <summary>One of several that one has to see: shapes, looks.</summary>
    private Part Tiles(MatField field)
    {
        var grid = new UniformGrid { Columns = Math.Max(1, field.Columns), ColumnSpacing = 8, RowSpacing = 8 };
        foreach (var option in field.Options!)
        {
            Control sight = new Panel();
            if (option.Outline is { } outline && Outline(outline) is { } shape)
            {
                sight = shape;
            }
            else if (option.Picture is { } name && Pictures is not null)
            {
                var picture = new MatPicture(Pictures, 44, 72) { HorizontalAlignment = HorizontalAlignment.Center };
                picture.Show(name);
                sight = picture;
            }
            else if (option.Icon is { } icon)
            {
                sight = new MatIcon { Icon = icon, Size = 24 };
            }

            var words = new TextBlock { Text = option.Text, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }.Use(TextBlock.FontSizeProperty, "Mat.FontSizeXs");
            sight.VerticalAlignment = VerticalAlignment.Center;
            var height = option.Picture is null ? 58 : 76;
            var tile = Card(option, new StackPanel { Spacing = 4, Children = { new Panel { Height = height - 30, Children = { sight } }, words } }, new Thickness(4, 0), height, value => Fill(field.Key, value));
            ToolTip.SetTip(tile, option.Text);
            grid.Children.Add(tile);
        }

        return new Part(field, Labelled(field, grid), now => Check(grid, TextOf(now)));
    }

    private static Panel? Outline(string data)
    {
        try
        {
            var geometry = StreamGeometry.Parse(data);
            var line = new Avalonia.Controls.Shapes.Path { Data = geometry, StrokeThickness = 1.6, StrokeJoin = PenLineJoin.Round };
            var inside = new Avalonia.Controls.Shapes.Path { Data = geometry, Opacity = 0.18 };
            line.Use(Avalonia.Controls.Shapes.Shape.StrokeProperty, "Mat.Text");
            inside.Use(Avalonia.Controls.Shapes.Shape.FillProperty, "Mat.Text");
            return new Panel { Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Center, Children = { inside, line } };
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or ArgumentException)
        {
            return null;
        }
    }

    private Part Pick(MatField field)
    {
        var list = new MatPickList(field, Pictures);
        list.Chosen += value => Fill(field.Key, value);
        list.Search.GotFocus += (_, _) => ChangeKeys();
        list.Search.LostFocus += (_, _) => ChangeKeys();
        return new Part(field, list, now => list.Show(TextOf(now)));
    }

    private Part Sizes(MatField field)
    {
        var row = new UniformGrid { Rows = 1, ColumnSpacing = 8 };
        AutomationProperties.SetName(row, field.Label);
        foreach (var option in field.Options!)
        {
            var (width, height) = option.Shape switch { "wide" => (30, 20), "tall" => (18, 28), _ => (24, 24) };
            var shape = new Border { Width = width, Height = height, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }.Use(BorderBrushProperty, "Mat.TextMuted");
            var name = new TextBlock { Text = option.Text, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = FontWeight.Medium };
            var size = new TextBlock { Text = option.Detail ?? string.Empty, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center }.Themed("MatText.Faint").Use(TextBlock.FontSizeProperty, "Mat.FontSizeXs");
            row.Children.Add(Card(option, new StackPanel { Spacing = 2, Children = { new Panel { Height = 36, Children = { shape } }, name, size } }, new Thickness(4, 0), 92, value => Fill(field.Key, value)));
        }

        return new Part(field, row, now => Check(row, TextOf(now)));
    }

    private Part Anchor(MatField field)
    {
        var places = new UniformGrid { Columns = 3, Rows = 3, Width = 112, Height = 112, ColumnSpacing = 4, RowSpacing = 4, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var option in field.Options!)
        {
            var dot = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Center }.Use(BackgroundProperty, "Mat.TextMuted");
            var button = Card(option, dot, default, 34, value => Fill(field.Key, value));
            ToolTip.SetTip(button, option.Text);
            places.Children.Add(button);
        }

        return new Part(field, Labelled(field, places), now => Check(places, TextOf(now)));
    }

    private static Part Note(MatField field)
    {
        var text = Wrapped(string.Empty, "MatText.Muted");
        return new Part(field, text, now => text.Text = TextOf(now) ?? string.Empty);
    }

    private static TextBlock Heading(string text)
    {
        var heading = MatOptions.Words(text, isStrong: true);
        (heading.FontWeight, heading.Margin) = (FontWeight.SemiBold, new Thickness(0, 4, 0, 0));
        return heading;
    }

    /// <summary>The list of shortcuts in two columns of about the same height.</summary>
    private static Part Keys(MatField field)
    {
        var (columns, heights) = (new[] { new StackPanel { Spacing = 18 }, new StackPanel { Spacing = 18 } }, new int[2]);
        var most = field.Groups!.Sum(group => group.Rows.Count + 2);
        foreach (var group in field.Groups!)
        {
            var to = heights[0] + (group.Rows.Count + 2) / 2 <= most / 2 ? 0 : 1;
            heights[to] += group.Rows.Count + 2;
            var part = new StackPanel { Children = { new TextBlock { Text = group.Text, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 0, 4) } } };
            foreach (var row in group.Rows)
            {
                var keys = MatOptions.Words(row.Keys);
                Grid.SetColumn(keys, 1);
                part.Children.Add(new Border
                {
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(0, 5),
                    Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12, Children = { Wrapped(row.Text, null, "Mat.FontSizeSm"), keys } },
                }.Use(BorderBrushProperty, "Mat.Border"));
            }

            columns[to].Children.Add(part);
        }

        Grid.SetColumn(columns[1], 1);
        return new Part(field, new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 32, Margin = new Thickness(0, 0, 14, 0), Children = { columns[0], columns[1] } }, _ => { });
    }

    // ---------------------------------------------------------------------------------------- small parts

    private static readonly AvaloniaProperty BorderBrushProperty = Border.BorderBrushProperty;

    private static TextBlock Wrapped(string text, string? theme = null, string? size = null)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, ClipToBounds = false };
        if (theme is not null)
        {
            block.Themed(theme);
        }

        return size is null ? block : block.Use(TextBlock.FontSizeProperty, size);
    }

    /// <summary>The number of a value; null for anything else.</summary>
    public static double? NumberOf(JsonElement? value) => value is { ValueKind: JsonValueKind.Number } number ? number.GetDouble() : null;

    /// <summary>The words of a value; null for anything else.</summary>
    public static string? TextOf(JsonElement? value) => value is { ValueKind: JsonValueKind.String } text ? text.GetString() : null;
}

/// <summary>The kinds of fields a program adds to <see cref="MatFormView"/>, by name: each one makes what stands there and says how its value is shown.</summary>
public sealed class MatFormKinds
{
    private readonly Dictionary<string, Func<MatField, MatFormView, (Control Node, Action<JsonElement?> Show)>> _all = new(StringComparer.Ordinal);

    /// <summary>Adds one, or draws one of MatDesktop in another way.</summary>
    public MatFormKinds Add(string kind, Func<MatField, MatFormView, (Control Node, Action<JsonElement?> Show)> make)
    {
        _all[kind] = make;
        return this;
    }

    internal Func<MatField, MatFormView, (Control Node, Action<JsonElement?> Show)>? Find(string kind) => _all.GetValueOrDefault(kind);

    internal static bool IsText(object? focused) => focused is TextBox;

    internal static bool IsOpenIn(Control node) => node switch
    {
        MatColorButton button => button.IsOpen,
        ComboBox box => box.IsDropDownOpen,
        Panel panel => panel.Children.Any(IsOpenIn),
        Decorator { Child: { } child } => IsOpenIn(child),
        ContentControl { Content: Control content } => IsOpenIn(content),
        _ => false,
    };
}
