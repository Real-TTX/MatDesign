using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace MatDesktop.Tests;

/// <summary>
/// The ribbon of a document program (0.3.0): the definition drawn as tabs, groups and items; a change of state that touches only its control; the file tab, contextual tabs, folding,
/// shrinking in a narrow window, key tips and the arrow keys; the backstage, the status bar and the quick access. The sample is <see cref="RibbonSample"/>.
/// </summary>
public sealed class RibbonTests
{
    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    /// <summary>True when the control is in the window and visible (a control of another tab is not in the window).</summary>
    private static bool Shown(Control control) => Avalonia.VisualTree.VisualExtensions.GetVisualRoot(control) is not null && control.IsEffectivelyVisible;

    private static (MatWindow Window, MatRibbon Ribbon, MatBackstage Backstage, MatStatusBar Status) Show(double width = 1320)
    {
        Ui.Theme(false);
        var parts = RibbonSample.Window(width);
        Ui.Show(parts.Window);
        return parts;
    }

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        window.KeyRelease(key, modifiers, PhysicalKey.None, null);
        Ui.Settle(window);
    }

    private static void Alt(Window window)
    {
        window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
        window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);
        Ui.Settle(window);
    }

    // ---------------------------------------------------------------------------------------------------- the definition

    [Fact]
    public void The_sample_definition_has_no_problems_and_finds_every_item_by_its_id()
    {
        var definition = RibbonSample.Definition();
        Assert.Empty(definition.Problems());
        Assert.IsType<MatRibbonToggle>(definition.Find("bold"));
        Assert.IsType<MatRibbonComboBox>(definition.Find("font-size"));
        Assert.IsType<MatRibbonButton>(definition.Find("paste-text")); // inside a menu
        Assert.Null(definition.Find("nothing"));
        Assert.Throws<KeyNotFoundException>(() => definition.Get<MatRibbonToggle>("cut"));
        Assert.Equal(["start", "insert", "layout", "view"], definition.VisibleTabs.Select(t => t.Id));
    }

    [Fact]
    public void A_definition_names_what_is_wrong_with_it()
    {
        var definition = new MatRibbonDefinition();
        definition.Add(
            new MatRibbonTab("one", "One").Add(new MatRibbonGroup("g", "G").Add(
                new MatRibbonButton("twice", "A"),
                new MatRibbonButton("twice", "B"),
                new MatRibbonButton("empty", string.Empty),
                new MatRibbonColorPicker("colour", "Colour", null, ["#123456", "red"]),
                new MatRibbonButton("tip-1", "C") { KeyTip = "X" },
                new MatRibbonButton("tip-2", "D") { KeyTip = "x" })),
            new MatRibbonTab("two", "Two"));
        var problems = definition.Problems();
        Assert.Contains(problems, p => p.Contains("twice is there twice", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("empty has no label", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("red of colour", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("key tip X", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("two has no groups", StringComparison.Ordinal));
    }

    [Fact]
    public void A_toggle_of_a_choice_checks_one_and_stays_checked_and_every_use_is_told()
    {
        var definition = RibbonSample.Definition();
        var used = new List<string>();
        definition.Invoked += (_, item) => used.Add(item.Id);
        var left = definition.Get<MatRibbonToggle>("align-left");
        var center = definition.Get<MatRibbonToggle>("align-center");
        bool? told = null;
        center.Toggled = on => told = on;

        definition.Invoke(center);
        Assert.True(center.IsChecked);
        Assert.False(left.IsChecked);
        Assert.True(told);
        definition.Invoke(center); // the checked one of a choice stays checked
        Assert.True(center.IsChecked);

        var bold = definition.Get<MatRibbonToggle>("bold");
        definition.Invoke(bold);
        definition.Invoke(bold);
        Assert.False(bold.IsChecked);

        bold.IsEnabled = false;
        definition.Invoke(bold); // a turned-off item does nothing
        Assert.False(bold.IsChecked);
        Assert.Equal(["align-center", "align-center", "bold", "bold"], used);

        var size = definition.Get<MatRibbonNumber>("space-after");
        definition.ChangeValue(size, 900);
        Assert.Equal(200, size.Value);
    }

    [Fact]
    public void Groups_shrink_in_rounds_lower_order_first_and_the_same_order_from_the_right()
    {
        double[][] widths = [[200, 150, 100, 60], [300, 300, 200, 70], [250, 180, 120, 60]];
        int[] order = [1, 0, 1];
        Assert.Equal([MatRibbonGroupState.Large, MatRibbonGroupState.Large, MatRibbonGroupState.Large], MatRibbonLayout.Fit(widths, order, 800));

        // the group of order 0 first, then the others of order 1 from the right
        Assert.Equal([MatRibbonGroupState.Large, MatRibbonGroupState.Large, MatRibbonGroupState.Large], MatRibbonLayout.Fit(widths, order, 750)); // exactly the room
        Assert.Equal([MatRibbonGroupState.Large, MatRibbonGroupState.Medium, MatRibbonGroupState.Medium], MatRibbonLayout.Fit(widths, order, 740));
        Assert.Equal([MatRibbonGroupState.Medium, MatRibbonGroupState.Medium, MatRibbonGroupState.Medium], MatRibbonLayout.Fit(widths, order, 650));
        Assert.Equal([MatRibbonGroupState.Small, MatRibbonGroupState.Small, MatRibbonGroupState.Small], MatRibbonLayout.Fit(widths, order, 420));
        Assert.Equal([MatRibbonGroupState.Small, MatRibbonGroupState.Collapsed, MatRibbonGroupState.Small], MatRibbonLayout.Fit(widths, order, 300));
        Assert.All(MatRibbonLayout.Fit(widths, order, 10), s => Assert.Equal(MatRibbonGroupState.Collapsed, s));
    }

    [Fact]
    public void Key_tips_take_the_given_ones_then_a_free_letter_then_two_letters_that_can_be_reached()
    {
        var tips = MatRibbonKeyTips.Assign(
        [
            ("bold", "Bold", "1"), ("bullets", "Bullets", null), ("borders", "Borders", null), ("b", "B", null), ("cut", "Cut", "c"),
        ]);
        Assert.Equal("1", tips["bold"]);
        Assert.Equal("C", tips["cut"]);
        Assert.Equal("B", tips["bullets"]);
        Assert.Equal("O", tips["borders"]);
        Assert.Equal(2, tips["b"].Length);
        Assert.All(tips.Values.Where(t => t.Length == 2), t => Assert.DoesNotContain(tips.Values, one => one.Length == 1 && t.StartsWith(one, StringComparison.Ordinal)));
        Assert.Equal(tips.Count, tips.Values.Distinct().Count());
    }

    // ---------------------------------------------------------------------------------------------------- the ribbon

    [AvaloniaFact]
    public void The_definition_is_drawn_as_the_file_tab_the_tabs_their_groups_and_their_items()
    {
        var (window, ribbon, _, _) = Show();
        Assert.Equal("File", ribbon.FileButton.Content);
        Assert.Equal(["start", "insert", "layout", "view", "table-layout"], ribbon.TabButtons.Keys);
        Assert.False(ribbon.TabButtons["table-layout"].IsVisible);
        Assert.Equal("start", ribbon.SelectedTab?.Id);
        Assert.True(ribbon.TabButtons["start"].IsChecked);

        Assert.IsType<ToggleButton>(ribbon.ViewOf("bold"));
        Assert.IsType<ComboBox>(ribbon.ViewOf("font-name"));
        Assert.IsType<TextBox>(ribbon.ViewOf("space-before"));
        Assert.IsType<Button>(ribbon.ViewOf("paste"));
        Assert.True(Shown(ribbon.ViewOf("paste")!));
        Assert.False(Shown(ribbon.ViewOf("margins")!)); // on the tab Layout
        Assert.Equal(MatRibbonGroupState.Large, ribbon.GroupState("clipboard"));
        Assert.Equal("Bold (Ctrl+Shift+B)", new MatRibbonToggle("x", "Bold") { Shortcut = "Ctrl+Shift+B" }.ToolTipTitle);
        Assert.Equal("Fett (Strg+Umschalt+F)", ToolTip.GetTip(ribbon.ViewOf("bold")!));
        Assert.Equal("Fett", Avalonia.Automation.AutomationProperties.GetName(ribbon.ViewOf("bold")!));

        // a tab shows its own groups
        ribbon.SelectTab("layout");
        Ui.Settle(window);
        Assert.True(Shown(ribbon.ViewOf("margins")!));
        Assert.False(Shown(ribbon.ViewOf("paste")!));
        window.Close();
    }

    [AvaloniaFact]
    public void A_change_of_state_touches_only_its_control_and_measures_nothing_again()
    {
        var (window, ribbon, _, _) = Show();
        var definition = ribbon.Definition;
        var bold = ribbon.ViewOf("bold");
        var cut = ribbon.ViewOf("cut");
        var size = (ComboBox)ribbon.ViewOf("font-size")!;
        Ui.Settle(window);
        var measures = WidthMeasures(ribbon);

        definition.SetEnabled("cut", false);
        definition.SetChecked("bold", true);
        definition.SetText("font-size", "14");
        definition.Get<MatRibbonColorPicker>("font-color").Color = "#0070c0";
        definition.Get<MatRibbonGallery>("style-gallery").SelectedId = "heading-1";
        Ui.Settle(window);

        Assert.False(cut!.IsEnabled);
        Assert.True(((ToggleButton)bold!).IsChecked);
        Assert.Equal("14", size.SelectedItem);
        Assert.Same(bold, ribbon.ViewOf("bold")); // nothing was built again
        Assert.Same(cut, ribbon.ViewOf("cut"));
        Assert.Equal(measures, WidthMeasures(ribbon));

        // a label measures its group again (and only then)
        definition.Get<MatRibbonButton>("cut").Label = "Ausschneiden und mehr";
        Ui.Settle(window);
        Assert.Equal(measures + 1, WidthMeasures(ribbon));

        // a press of the toggle goes to the definition
        definition.SetEnabled("cut", true);
        ((ToggleButton)bold).IsChecked = false;
        Assert.False(definition.Get<MatRibbonToggle>("bold").IsChecked);
        window.Close();
    }

    private static int WidthMeasures(MatRibbon ribbon) => (int)typeof(MatRibbon).GetProperty("WidthMeasures", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(ribbon)!;

    [AvaloniaFact]
    public void The_file_tab_opens_the_backstage_which_escape_and_the_arrow_close()
    {
        var (window, ribbon, backstage, _) = Show();
        var opened = 0;
        var closed = 0;
        backstage.Opened += (_, _) => opened++;
        backstage.Closed += (_, _) => closed++;
        Assert.False(backstage.IsOpen);

        Click(ribbon.FileButton);
        Ui.Settle(window);
        Assert.True(backstage.IsOpen);
        Assert.Equal(1, opened);
        Assert.Equal("Neu", backstage.Current?.Label);
        Assert.NotNull(backstage.CurrentPage);

        Press(window, Key.Escape);
        Assert.False(backstage.IsOpen);
        Assert.Equal(1, closed);

        backstage.Open(backstage.Items[1]);
        Assert.Equal("Öffnen", backstage.Current?.Label);
        Click(backstage.BackButton);
        Assert.False(backstage.IsOpen);

        // a command runs and closes; the lower group is below a line; the version opens About
        var about = 0;
        backstage.AboutRequested += (_, _) => about++;
        backstage.Open();
        Click(backstage.Items.Single(i => i.Label == "Speichern"));
        Assert.False(backstage.IsOpen);
        Assert.Equal(["Konto", "Optionen"], backstage.LowerItems.Select(i => i.Label));
        Assert.Equal("Version 1.0.0 · release", ((TextBlock)backstage.VersionButton.Content!).Text);
        Click(backstage.VersionButton);
        Assert.Equal(1, about);
        window.Close();
    }

    [AvaloniaFact]
    public void A_contextual_tab_shows_with_its_context_marked_in_the_accent()
    {
        var (window, ribbon, _, _) = Show();
        var table = ribbon.TabButtons["table-layout"];
        Assert.False(table.IsVisible);
        ribbon.Definition.ShowContext("table");
        Ui.Settle(window);
        Assert.True(table.IsVisible);
        Assert.Contains("context", table.Classes);
        var palette = MatPalette.For(TestApp.Accent, dark: false);
        Assert.Equal(MatTheme.ToColor(palette.AccentText), Assert.IsAssignableFrom<ISolidColorBrush>(table.Foreground).Color);

        ribbon.SelectTab("table-layout");
        ribbon.Definition.HideContext("table");
        Ui.Settle(window);
        Assert.False(table.IsVisible);
        Assert.Equal("start", ribbon.SelectedTab?.Id); // the chosen tab went away: the first one
        window.Close();
    }

    [AvaloniaFact]
    public void The_ribbon_folds_by_its_button_the_shortcut_and_a_double_click_and_a_tab_then_shows_its_commands_until_one_is_used()
    {
        var (window, ribbon, _, _) = Show();
        var changes = new List<bool>();
        ribbon.CollapsedChanged += (_, collapsed) => changes.Add(collapsed);
        var open = ribbon.Bounds.Height;

        Click(ribbon.CollapseButton);
        Ui.Settle(window);
        Assert.True(ribbon.IsCollapsed);
        Assert.True(ribbon.Bounds.Height < open - 60, $"{ribbon.Bounds.Height} of {open}");
        Assert.True(ribbon.ExpandButton.IsVisible);
        Assert.Equal("Pin the ribbon (Ctrl+F1)", ToolTip.GetTip(ribbon.ExpandButton));

        // a tab shows the commands over the document; a command closes them
        Click(ribbon.TabButtons["start"]);
        Ui.Settle(window);
        Assert.True(ribbon.IsPageOpen);
        Click((Button)ribbon.ViewOf("cut")!);
        Ui.Settle(window);
        Assert.False(ribbon.IsPageOpen);

        Press(window, Key.F1, RawInputModifiers.Control);
        Assert.False(ribbon.IsCollapsed);
        Assert.Equal("Collapse the ribbon (Ctrl+F1)", ToolTip.GetTip(ribbon.CollapseButton));

        ribbon.TabButtons["insert"].RaiseEvent(new TappedEventArgs(InputElement.DoubleTappedEvent, null!));
        Assert.True(ribbon.IsCollapsed);
        Assert.Equal([true, false, true], changes);
        window.Close();
    }

    [AvaloniaFact]
    public void In_a_narrow_window_the_groups_shrink_in_their_order_and_a_collapsed_one_is_a_button()
    {
        var (wide, wideRibbon, _, _) = Show();
        Assert.All(new[] { "clipboard", "font", "paragraph", "styles", "editing" }, g => Assert.Equal(MatRibbonGroupState.Large, wideRibbon.GroupState(g)));
        wide.Close();

        var (window, ribbon, _, _) = Show(width: 780);
        Ui.Settle(window);
        Assert.Equal(MatRibbonGroupState.Collapsed, ribbon.GroupState("editing"));   // order 0: first
        Assert.Equal(MatRibbonGroupState.Collapsed, ribbon.GroupState("styles"));    // order 1
        Assert.NotEqual(MatRibbonGroupState.Collapsed, ribbon.GroupState("font")); // order 3: still whole (its rows are small in every state)
        Assert.False(ribbon.ViewOf("style-gallery")!.IsEffectivelyVisible);

        // the commands fit in the window
        var page = ribbon.FindDescendantOfTypeName("RibbonPagePanel");
        Assert.True(page.DesiredSize.Width <= window.Bounds.Width, $"{page.DesiredSize.Width}");

        // a collapsed group has a key tip of its own and opens in a flyout, its commands with it; a command closes it and the group is a button again
        ribbon.ShowKeyTips();
        ribbon.TypeKeyTip("S");
        var tip = ribbon.ShownKeyTips.Single(t => t.Value == "group:editing").Key;
        Assert.DoesNotContain("replace", ribbon.ShownKeyTips.Values);
        foreach (var letter in tip)
        {
            ribbon.TypeKeyTip(letter.ToString());
        }

        Ui.Settle(window);
        var replace = (Button)ribbon.ViewOf("replace")!;
        Assert.True(Shown(replace), "the group did not open");
        Assert.Equal(MatRibbonGroupState.Collapsed, ribbon.GroupState("editing"));
        Click(replace);
        Ui.Settle(window);
        Assert.Equal(MatRibbonGroupState.Collapsed, ribbon.GroupState("editing"));
        Assert.False(Shown(replace));

        // wider again: the groups grow back
        window.Width = 1320;
        Ui.Settle(window);
        Assert.Equal(MatRibbonGroupState.Large, ribbon.GroupState("editing"));
        window.Close();
    }

    [AvaloniaFact]
    public void Alt_shows_the_key_tips_of_the_tabs_a_letter_those_of_the_commands_and_escape_goes_back()
    {
        var (window, ribbon, backstage, _) = Show();
        Assert.Equal(MatRibbonKeyTipMode.None, ribbon.KeyTipMode);

        Alt(window);
        Assert.Equal(MatRibbonKeyTipMode.Tabs, ribbon.KeyTipMode);
        Assert.Equal(MatRibbon.FileId, ribbon.ShownKeyTips["F"]);
        Assert.Equal("start", ribbon.ShownKeyTips["S"]);
        Assert.Equal("insert", ribbon.ShownKeyTips["E"]);

        Press(window, Key.S);
        Assert.Equal(MatRibbonKeyTipMode.Items, ribbon.KeyTipMode);
        Assert.Equal("bold", ribbon.ShownKeyTips["1"]);
        Assert.Contains("paste", ribbon.ShownKeyTips.Values);
        Assert.NotNull(Avalonia.Controls.Primitives.AdornerLayer.GetAdorner(ribbon.ViewOf("bold")!));

        Press(window, Key.Escape);
        Assert.Equal(MatRibbonKeyTipMode.Tabs, ribbon.KeyTipMode);
        Press(window, Key.Escape);
        Assert.Equal(MatRibbonKeyTipMode.None, ribbon.KeyTipMode);
        Assert.Null(Avalonia.Controls.Primitives.AdornerLayer.GetAdorner(ribbon.ViewOf("bold")!));

        // Alt, S, 1: bold
        Alt(window);
        Press(window, Key.S);
        Press(window, Key.D1);
        Assert.True(ribbon.Definition.Get<MatRibbonToggle>("bold").IsChecked);
        Assert.Equal(MatRibbonKeyTipMode.None, ribbon.KeyTipMode);

        // Alt and F: the backstage
        Alt(window);
        Press(window, Key.F);
        Assert.True(backstage.IsOpen);
        window.Close();
    }

    [AvaloniaFact]
    public void The_arrow_keys_walk_the_tabs_and_the_commands_and_the_wheel_changes_the_tab()
    {
        var (window, ribbon, _, _) = Show();
        ribbon.TabButtons["start"].Focus(NavigationMethod.Tab);
        Press(window, Key.Right);
        Assert.Equal("insert", ribbon.SelectedTab?.Id);
        Assert.True(ribbon.TabButtons["insert"].IsFocused);

        Press(window, Key.Down);
        var first = window.FocusManager!.GetFocusedElement() as Control;
        Assert.Same(ribbon.ViewOf("page-break"), first);
        Press(window, Key.Right);
        Assert.Same(ribbon.ViewOf("table"), window.FocusManager.GetFocusedElement());
        Press(window, Key.Escape);
        Assert.True(ribbon.TabButtons["insert"].IsFocused);

        var strip = ribbon.TabButtons["insert"].TranslatePoint(new Point(5, 5), window)!.Value;
        window.MouseWheel(strip, new Vector(0, -1));
        Ui.Settle(window);
        Assert.Equal("layout", ribbon.SelectedTab?.Id);
        window.Close();
    }

    [AvaloniaFact]
    public void A_menu_button_opens_its_menu_and_a_launcher_names_its_group()
    {
        var (window, ribbon, _, _) = Show();
        var spacing = (Button)ribbon.ViewOf("line-spacing")!;
        Click(spacing);
        Ui.Settle(window);
        Assert.Contains("open", spacing.Classes);
        Assert.Equal("Zeilen- und Absatzabstand", ToolTip.GetTip(spacing));
        window.Close();
    }

    // ---------------------------------------------------------------------------------------------------- the status bar and the quick access

    [AvaloniaFact]
    public void The_zoom_of_the_status_bar_steps_by_ten_and_its_slider_has_100_in_the_middle()
    {
        var (window, _, _, status) = Show();
        var zooms = new List<double>();
        status.ZoomChanged += (_, zoom) => zooms.Add(zoom);
        Assert.Equal("100%", status.ZoomButton.Content);
        Assert.Equal(50, status.ZoomSlider.Value, 3);

        Click(status.ZoomInButton);
        Click(status.ZoomInButton);
        Click(status.ZoomOutButton);
        Assert.Equal([110d, 120d, 110d], zooms);
        Assert.Equal(0, status.ToSlider(10), 3);
        Assert.Equal(100, status.ToSlider(500), 3);
        Assert.Equal(55, status.FromSlider(25), 3);

        status.Zoom = 900;
        Assert.Equal(500, status.Zoom);
        Assert.False(status.ZoomInButton.IsEnabled);
        Assert.Equal("Zoom in", ToolTip.GetTip(status.ZoomInButton));

        var asked = 0;
        status.ZoomLevelRequested += (_, _) => asked++;
        Click(status.ZoomButton);
        Assert.Equal(1, asked);
        window.Close();
    }

    [AvaloniaFact]
    public void The_quick_access_shares_the_state_of_its_items_and_names_their_shortcuts()
    {
        Ui.Theme(false);
        var definition = RibbonSample.Definition();
        var used = new List<string>();
        definition.Invoked += (_, item) => used.Add(item.Id);
        var quick = new MatQuickAccess(definition, "cut", "copy");
        var window = Ui.Show(new MatWindow { Width = 300, Height = 100, Content = quick });
        var cut = quick.Buttons["cut"];
        Assert.Equal("Ausschneiden (Strg+X)", ToolTip.GetTip(cut));
        definition.SetEnabled("cut", false);
        Assert.False(cut.IsEnabled);
        Click(quick.Buttons["copy"]);
        Assert.Equal(["copy"], used);
        Assert.Equal(28, cut.Bounds.Height);
        window.Close();
    }

    // ---------------------------------------------------------------------------------------------------- the look

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_window_of_a_document_program_draws_in_light_and_dark_without_a_warning(bool dark)
    {
        Ui.Theme(dark);
        AvaloniaLog.Instance.Clear();
        var (window, ribbon, backstage, _) = RibbonSample.Window();
        Ui.Show(window);
        ribbon.Definition.ShowContext("table");
        backstage.Open();
        backstage.Close();
        using var frame = Ui.Frame(window);
        var lines = AvaloniaLog.Instance.Lines;

        // the ribbon is the surface of the mode, the chosen toggle the tint of the accent
        var palette = MatPalette.For(TestApp.Accent, dark);
        var at = ribbon.TranslatePoint(new Point(ribbon.Bounds.Width - 45, MatRibbon.TabStripHeight + 6), window)!.Value;
        Assert.True(ThemeTests.Near(ThemeTests.Pixel(frame, (int)at.X, (int)at.Y), MatTheme.ToColor(palette.Surface)), $"{ThemeTests.Pixel(frame, (int)at.X, (int)at.Y)}");
        var left = (ToggleButton)ribbon.ViewOf("align-left")!;
        Assert.Equal(MatTheme.ToColor(palette["--mat-accent-soft-strong"]), ((ISolidColorBrush)Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(left).OfType<Border>().First(b => b.Name == "Frame").Background!).Color);
        window.Close();
        Ui.Theme(false);
        Assert.True(lines.Count == 0, string.Join("\n", lines));
    }
}

/// <summary>Finds a control of MatDesktop's own by the name of its type (the internal parts of the ribbon).</summary>
internal static class TreeSearch
{
    public static Control FindDescendantOfTypeName(this Visual root, string typeName) =>
        Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(root).OfType<Control>().First(c => c.GetType().Name == typeName);
}
