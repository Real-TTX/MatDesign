using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace MatDesktop.Tests;

/// <summary>A form as data and the view that draws it (Forms/): the model, the colours, the orders, and what a person does with the fields.</summary>
public sealed class FormViewTests
{
    private static JsonElement Json(object? value) => JsonSerializer.SerializeToElement(value);

    private static MatForm Form(params MatField[] fields) => new("1", "test", "Test", "sliders", false, fields, []);

    private static MatFormState State(params (string Key, object? Value)[] values) => new("1", values.ToDictionary(one => one.Key, one => Json(one.Value)), []);

    private static (MatFormView View, Window Window, List<(string Key, object? Value, bool IsMoving)> Said) Open(MatForm form, MatPictures? pictures = null, bool isInDialog = false)
    {
        var view = new MatFormView(form, isInDialog, pictures) { Width = 300, Margin = new Thickness(16) };
        var said = new List<(string, object?, bool)>();
        view.Filled += (key, value, isMoving) => said.Add((key, value, isMoving));
        var window = Ui.Show(new Window { Content = view, SizeToContent = SizeToContent.WidthAndHeight });
        return (view, window, said);
    }

    private static void Press(Window window, Visual at, double x = 0.5)
    {
        var place = at.TranslatePoint(new Point(at.Bounds.Width * x, at.Bounds.Height / 2), window)!.Value;
        window.MouseDown(place, MouseButton.Left);
        window.MouseUp(place, MouseButton.Left);
        Ui.Settle(window);
    }

    // ---- the plain part

    [Fact]
    public void A_value_and_its_place_on_the_slider_belong_together()
    {
        var plain = new MatField("slider", "Width", "width", 0, 200, Unit: "px");
        Assert.Equal((100, 0.5, "100 px"), (plain.ValueAt(0.5), plain.PlaceOf(100), plain.Write(100)));
        var share = new MatField("slider", "Opacity", "opacity", 0, 1, 0.01, "%", 100, Signed: true);
        Assert.Equal((0.25, "+25 %"), (share.ValueAt(0.25), share.Write(0.25)));
        Assert.Equal((200, 0, 13), (plain.Fit(1000), plain.Fit(-4), plain.Fit(12.6)));
        var curved = new MatField("slider", "Size", "size", 1, 1000, Power: 3);
        Assert.Equal(400, curved.ValueAt(curved.PlaceOf(400)));
    }

    [AvaloniaFact]
    public void A_day_is_chosen_from_its_month_or_taken_back()
    {
        var (view, window, said) = Open(Form(new MatField("date", "Until", "until", None: "No date")), isInDialog: true);
        view.Show(State(("until", "2027-01-31")));
        var field = view.GetVisualDescendants().OfType<MatDateField>().Single();
        Assert.Equal(new DateOnly(2027, 1, 31), field.Value);
        Press(window, field);
        Assert.Equal(new DateOnly(2027, 1, 31), field.Days.Single(one => one.IsFocused).Tag);
        void Key(Key key)
        {
            var at = field.Days.First(one => one.IsFocused);
            at.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, Source = at });
            Ui.Settle(window);
        }

        Key(Avalonia.Input.Key.Right);
        Assert.Equal(new DateOnly(2027, 2, 1), field.Days.Single(one => one.IsFocused).Tag);
        Key(Avalonia.Input.Key.PageDown);
        Key(Avalonia.Input.Key.Up);
        var chosen = field.Days.Single(one => one.IsFocused);
        Assert.Equal(new DateOnly(2027, 2, 22), chosen.Tag);
        Assert.Equal(1, field.Days.Count(one => one.IsTabStop));
        chosen.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Ui.Settle(window);
        Assert.Equal(("until", "2027-02-22", false), said.Single());
        view.Show(State(("until", "")));
        Assert.Null(field.Value);
        Assert.Single(said);
    }

    [AvaloniaTheory]
    [InlineData("pick")]
    [InlineData("choice")]
    public void An_icon_stands_before_the_words(string kind)
    {
        var (view, window, _) = Open(Form(new MatField(kind, "Format", "format", Placeholder: "Search", Options: [new("a5", "Flyer", Icon: "file-text", Detail: "148 × 210 mm"), new("post", "Post", Icon: "image")])), isInDialog: true);
        view.Show(State(("format", "a5")));
        Ui.Settle(window);
        var icons = view.GetVisualDescendants().OfType<MatIcon>().Where(icon => icon.Icon is "file-text" or "image").ToList();
        Assert.Equal(["file-text", "image"], icons.Select(icon => icon.Icon));
        foreach (var (icon, words) in icons.Zip(["Flyer", "Post"]))
        {
            var text = view.GetVisualDescendants().OfType<TextBlock>().Single(one => one.Text == words);
            Assert.Equal(16, icon.Bounds.Width);
            Assert.True(icon.TranslatePoint(new Point(icon.Bounds.Width, 0), view)!.Value.X < text.TranslatePoint(default, view)!.Value.X);
        }
    }

    [Fact]
    public void What_cannot_be_drawn_is_not_whole()
    {
        Assert.False(new MatField("slider", "a", "a").IsWhole);
        Assert.False(new MatField("tiles", "a", "a", Options: []).IsWhole);
        Assert.False(new MatField("button", "a").IsWhole);
        Assert.True(new MatField("hint", "a").IsWhole);
        Assert.True(new MatField("pick", "a", "a", Options: [new MatChoice("1", "One")]).IsWhole);
    }

    [Theory]
    [InlineData("ff5470", "#ff5470")]
    [InlineData("#ABC", "#aabbcc")]
    [InlineData(" #123456 ", "#123456")]
    [InlineData("#12345", null)]
    [InlineData("red", null)]
    [InlineData(null, null)]
    public void Digits_are_a_colour_or_none(string? text, string? hex) => Assert.Equal(hex, MatHsv.Hex(text));

    [Fact]
    public void A_colour_survives_the_wheel()
    {
        foreach (var hex in new[] { "#ff5470", "#00b4d8", "#123456", "#ffffff", "#000000", "#7f7f7f" })
        {
            Assert.Equal(hex, MatHsv.From(hex, 0).ToHex());
        }

        // a grey has no hue: the wheel keeps the one it had
        Assert.Equal(210, MatHsv.From("#808080", 210).Hue);
    }

    [Fact]
    public void A_gradient_is_read_and_knows_the_colours_between()
    {
        var read = MatGradient.Read(Json(new { angle = 45, stops = new[] { new { offset = 0.0, color = "#000000" }, new { offset = 1.0, color = "#ffffff" } } }))!;
        Assert.Equal((45, 2, "#808080"), (read.Angle, read.Stops.Count, read.ColorAt(0.5)));
        Assert.Null(MatGradient.Read(Json(new { angle = 45, stops = Array.Empty<object>() })));
        Assert.Null(MatGradient.Read(Json("#000000")));
        Assert.True(MatGradient.From("#3366cc").Stops.Count >= MatGradient.Least);
    }

    // ---- what a person does

    [AvaloniaFact]
    public void A_slider_says_every_step_and_the_end_and_is_nobody_elses_while_it_is_held()
    {
        var (view, window, said) = Open(Form(new MatField("slider", "Width", "width", 0, 100, Unit: "px", Exact: true)));
        view.Show(State(("width", 20)));
        var slider = view.GetVisualDescendants().OfType<MatValueSlider>().Single();
        Assert.Equal(0.2, slider.Value, 3);
        var from = slider.TranslatePoint(new Point(slider.Bounds.Width / 2, slider.Bounds.Height / 2), window)!.Value;
        window.MouseDown(from, MouseButton.Left);
        Ui.Settle(window);
        Assert.Equal(("width", (object?)50d, true), said.Single());
        view.Show(State(("width", 20)));
        Assert.Equal(0.5, slider.Value, 2);
        window.MouseMove(from.WithX(from.X + 30));
        window.MouseUp(from.WithX(from.X + 30), MouseButton.Left);
        Ui.Settle(window);
        Assert.True(said.Count >= 3);
        Assert.False(said[^1].IsMoving);
        Assert.All(said.SkipLast(1), one => Assert.True(one.IsMoving));
        window.Close();
    }

    [AvaloniaFact]
    public void A_typed_number_counts_at_once_and_enter_gives_the_keys_back()
    {
        var (view, window, said) = Open(Form(new MatField("slider", "Opacity", "opacity", 0, 1, 0.01, "%", 100, Exact: true)));
        view.Show(State(("opacity", 1)));
        var number = view.GetVisualDescendants().OfType<MatNumberField>().Single();
        Assert.Equal("100", number.Text);
        number.Focus();
        number.SelectAll();
        window.KeyTextInput("40");
        Ui.Settle(window);
        Assert.True(view.HasKeys);
        Assert.Equal(("opacity", (object?)0.4d, true), said[^1]);
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Ui.Settle(window);
        Assert.False(view.HasKeys);
        Assert.Equal(("opacity", (object?)0.4d, false), said[^1]);
        window.Close();
    }

    [AvaloniaFact]
    public void Several_lines_have_room_and_count_while_somebody_types()
    {
        var (view, window, said) = Open(Form(new MatField("text", "Name", "name"), new MatField("lines", "Text", "text", Most: 200)));
        view.Show(State(("name", "one"), ("text", "first")));
        var boxes = view.GetVisualDescendants().OfType<MatTextField>().ToList();
        Ui.Settle(window);
        Assert.Equal((false, true, "first"), (boxes[0].AcceptsReturn, boxes[1].AcceptsReturn, boxes[1].Text));
        Assert.True(boxes[1].Bounds.Height > boxes[0].Bounds.Height + 10);
        boxes[1].Focus();
        boxes[1].CaretIndex = 5;
        boxes[1].SelectionStart = boxes[1].SelectionEnd = 5;
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        window.KeyTextInput("second");
        Ui.Settle(window);
        Assert.Equal(("text", "first" + Environment.NewLine + "second", true), said[^1]);
        boxes[0].Focus();
        Ui.Settle(window);
        Assert.False(said[^1].IsMoving);
        window.Close();
    }

    [AvaloniaFact]
    public void Choices_switches_and_tiles_say_what_they_are()
    {
        MatChoice[] two = [new("left", "Left"), new("right", "Right")];
        var (view, window, said) = Open(Form(new MatField("choice", "Side", "side", Options: two), new MatField("toggle", "Bold", "bold"),
            new MatField("tiles", "Shape", "shape", Columns: 2, Options: [new("a", "Box", Outline: "M4 4H20V20H4Z"), new("b", "Broken", Outline: "nonsense")]),
            new MatField("buttons", "Order", "order", Columns: 2, Options: [new("up", "Up", "chevron-up"), new("down", "Down", "chevron-down")])));
        view.Show(State(("side", "left"), ("bold", true), ("shape", "a")));
        Control Named(string name) => view.GetVisualDescendants().OfType<Control>().First(node => node is Button && Avalonia.Automation.AutomationProperties.GetName(node) == name);
        Assert.True(((ToggleButton)Named("Left")).IsChecked);
        Assert.True(((ToggleButton)Named("Bold")).IsChecked);
        Press(window, Named("Right"));
        Press(window, Named("Bold"), 0.1);
        Press(window, Named("Broken"));
        Press(window, Named("Down"));
        Assert.Equal([("side", "right", false), ("bold", false, false), ("shape", "b", false), ("order", "down", false)], said);
        Assert.False(((ToggleButton)Named("Left")).IsChecked);
        window.Close();
    }

    [AvaloniaFact]
    public void Hidden_and_locked_fields_and_other_fields_in_the_same_form()
    {
        var (width, height) = (new MatField("slider", "Width", "width", 0, 100, Exact: true), new MatField("slider", "Height", "height", 0, 100, Exact: true));
        var (view, window, _) = Open(Form(width, height));
        view.Show(State(("width", 1), ("height", 2)) with { Hidden = ["height"], Off = ["width"] });
        Assert.Equal((true, false), (view.Children[0].IsVisible, view.Children[0].IsEnabled));
        Assert.False(view.Children[1].IsVisible);

        // what stays is the same control, with what somebody types in it
        view.Show(State(("width", 1), ("height", 2)));
        var kept = view.Children[0];
        view.GetVisualDescendants().OfType<MatNumberField>().First().Focus();
        view.Change(Form(new MatField("hint", "Something new"), width));
        Ui.Settle(window);
        Assert.Same(kept, view.Children[1]);
        Assert.Equal(2, view.Children.Count);
        Assert.True(view.HasKeys);
        window.Close();
    }

    [AvaloniaFact]
    public void A_heading_ends_what_a_switch_switches()
    {
        MatField shadow = new("switch", "Shadow", "shadow"), soft = new("slider", "Soft", "soft", 0, 10), other = new("heading", "Curve"), curve = new("slider", "Curve", "curve", -100, 100);
        var (view, window, _) = Open(Form(shadow, soft, other, curve));
        view.Show(new MatFormState("1", new Dictionary<string, JsonElement> { ["shadow"] = Json(false), ["curve"] = Json(20) }, ["soft"]));
        Ui.Settle(window);
        Assert.Equal(3, view.Children.Count);
        Assert.Equal([false, true], view.GetVisualDescendants().OfType<MatValueSlider>().Select(slider => slider.IsEffectivelyVisible));
        window.Close();
    }

    [AvaloniaFact]
    public void A_pane_gives_a_colour_none_and_a_gradient()
    {
        var field = new MatField("paint", "Fill", "fill", None: "None", Sets: [new MatColorSet("Brand", ["#ff5470", "#00b4d8"])], Gradients: [new MatGradientChoice("Sea", 90, [new(0, "#00b4d8"), new(1, "#123456")])]);
        var (view, window, said) = Open(Form(field));
        view.Show(State(("fill", "#ff5470")));
        var pane = view.GetVisualDescendants().OfType<MatColorPane>().Single();
        Button Named(string name) => pane.GetVisualDescendants().OfType<Button>().First(node => Avalonia.Automation.AutomationProperties.GetName(node) == name);
        Assert.True(((ToggleButton)Named("#ff5470")).IsChecked);
        Press(window, Named("#00b4d8"));
        Assert.Equal(("fill", (object?)"#00b4d8", false), said[^1]);
        Press(window, Named("None"));
        Assert.Equal(("fill", (object?)null, false), said[^1]);
        Press(window, Named("Gradient"));
        Press(window, Named("Sea"));
        Assert.Equal(90, Assert.IsType<MatGradient>(said[^1].Value).Angle);

        // a click between two colours adds one, which can go again
        var bar = pane.GetVisualDescendants().OfType<MatGradientBar>().Single();
        Press(window, bar);
        Assert.Equal(3, Assert.IsType<MatGradient>(said[^1].Value).Stops.Count);
        Assert.False(said[^1].IsMoving);
        Press(window, Named("Remove colour"));
        Assert.Equal(2, Assert.IsType<MatGradient>(said[^1].Value).Stops.Count);
        window.Close();
    }

    [AvaloniaFact]
    public void A_long_list_makes_what_is_in_view_searches_and_asks_for_its_pictures_once()
    {
        var pictures = new MatPictures();
        var asked = new List<string>();
        pictures.Asked += asked.Add;
        var all = Enumerable.Range(0, 200).Select(i => new MatChoice($"f{i}", $"Font {i}", Group: i < 3 ? "In the design" : "All", Picture: $"font:{i}")).ToArray();
        var (view, window, said) = Open(Form(new MatField("pick", "Font", "font", Options: all, Placeholder: "Search")), pictures);
        view.Show(State(("font", "f150")));
        Ui.Settle(window);
        var list = view.GetVisualDescendants().OfType<MatPickList>().Single();
        Assert.InRange(asked.Count, 1, 60);
        Assert.Equal(asked.Distinct(), asked);
        Assert.Contains("font:150", asked);
        Assert.True(list.Search.IsFocused);
        window.KeyTextInput("font 77");
        Ui.Settle(window);
        Assert.Equal(["f77"], list.Shown.Select(one => one.Value));
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.Equal(("font", (object?)"f77", false), said.Single());
        list.Search.Text = "nothing like that";
        Ui.Settle(window);
        Assert.Empty(list.Shown);
        list.Search.Text = "font 19";
        Ui.Settle(window);
        Press(window, list.GetVisualDescendants().OfType<ListBoxItem>().First(), 0.3);
        Assert.Equal(("font", (object?)"f19", false), said[^1]);
        window.Close();
    }

    [AvaloniaFact]
    public void Pictures_nobody_looks_at_go_when_there_are_too_many()
    {
        using var bitmap = new Avalonia.Media.Imaging.WriteableBitmap(new PixelSize(10, 10), new Vector(96, 96));
        using var stream = new MemoryStream();
        bitmap.Save(stream);
        var pictures = new MatPictures { Most = 1000 };
        var asked = new List<string>();
        pictures.Asked += asked.Add;
        foreach (var name in new[] { "a", "b" })
        {
            Assert.Null(pictures.Find(name));
            Assert.True(pictures.Set(name, stream.ToArray()));
        }

        Assert.NotNull(pictures.Find("a"));
        pictures.Set("c", stream.ToArray());
        Assert.NotNull(pictures.Find("a"));
        Assert.NotNull(pictures.Find("c"));
        Assert.Null(pictures.Find("b"));
        Assert.Equal(["a", "b", "b"], asked);
    }

    [AvaloniaFact]
    public void Icons_and_pictures_from_elsewhere_are_taken_or_left()
    {
        Assert.True(MatSprite.Add("test-shape", "<path d='m 5 9 3 3'/><circle cx='12' cy='12' r='4' fill='currentColor'/><rect x='1' y='1' width='5' height='5' rx='1'/>"));
        Assert.True(Application.Current!.TryGetResource("MatIcon.test-shape", null, out _));
        Assert.True(Application.Current.TryGetResource("MatIcon.test-shape.Fill", null, out _));
        Assert.False(MatSprite.Add("test-broken", "<path d='"));
        Assert.False(MatSprite.Add("test-empty", string.Empty));
        Assert.False(new MatPictures().Set("a", [1, 2, 3]));
    }

    [AvaloniaFact]
    public void The_forms_are_drawn_in_light_and_dark()
    {
        if (Environment.GetEnvironmentVariable("MATDESKTOP_SHOTS") is not { } folder)
        {
            return;
        }

        Directory.CreateDirectory(folder);
        MatColorSet[] sets = [new("In the design", ["#123456", "#ff5470", "#f4f1ea"]), new("Colours", [.. Enumerable.Range(0, 30).Select(i => new MatHsv(i % 10 * 36, 0.8, 0.95 - i / 10 * 0.3).ToHex())])];
        MatGradientChoice[] ready = [.. Enumerable.Range(0, 10).Select(i => new MatGradientChoice($"Ready {i}", 90, [new(0, new MatHsv(i * 36, 0.8, 0.9).ToHex()), new(1, new MatHsv(i * 36 + 50, 0.7, 0.6).ToHex())]))];
        var colour = Form(new MatField("paint", "Fill", "fill", None: "None", Sets: sets, Gradients: ready, Takes: true));
        var values = Form(new MatField("heading", "Position"), new MatField("buttons", "Order", "order", Columns: 2, Options: [new("a", "Forwards", "chevron-up"), new("b", "Backwards", "chevron-down")]),
            new MatField("number", "X", "x", 0, 100, Pair: true, Unit: "mm"), new MatField("number", "Y", "y", 0, 100, Pair: true, Unit: "mm"), new MatField("slider", "Opacity", "opacity", 0, 1, 0.01, "%", 100, Exact: true),
            new MatField("choice", "Side", "side", Options: [new("l", "Left"), new("m", "Middle"), new("r", "Right")]), new MatField("toggle", "Keep the proportions", "keep"), new MatField("colour", "Colour", "colour"),
            new MatField("tiles", "Shape", "shape", Columns: 4, Options: [new("1", "Box", Outline: "M4 4H20V20H4Z"), new("2", "Round", Outline: "M12 3A9 9 0 1 1 12 21A9 9 0 1 1 12 3Z"), new("3", "Three", Outline: "M12 3L21 20H3Z"), new("4", "Rhomb", Outline: "M12 3L21 12L12 21L3 12Z")]),
            new MatField("hint", "A short hint."));
        var pick = Form(new MatField("pick", "Font", "font", Placeholder: "Search", Options: [new("a", "Archivo", Group: "In the design", Detail: "2"), .. Enumerable.Range(0, 30).Select(i => new MatChoice("f" + i, "Font " + i, Group: "All"))]));
        var gradient = new { angle = 60, stops = new[] { new { offset = 0.0, color = "#ff5470" }, new { offset = 0.6, color = "#ffd166" }, new { offset = 1.0, color = "#00b4d8" } } };
        (string Name, MatForm Form, MatFormState State)[] all =
        [
            ("colour", colour, State(("fill", "#ff5470"))), ("gradient", colour, State(("fill", gradient))), ("pick", pick, State(("font", "a"))),
            ("values", values, State(("x", 12.5), ("y", 40), ("opacity", 0.6), ("side", "m"), ("keep", true), ("colour", "#00b4d8"), ("shape", "2"))),
        ];
        foreach (var dark in new[] { false, true })
        {
            Ui.Theme(dark);
            foreach (var (name, form, state) in all)
            {
                var (view, window, _) = Open(form);
                view.Show(state);
                using var frame = Ui.Frame(window);
                frame.Save(Path.Combine(folder, $"matdesktop-form-{name}-{(dark ? "dark" : "light")}.png"));
                window.Close();
            }
        }

        Ui.Theme(false);
    }
}
