using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace MatDesktop.Tests;

/// <summary>
/// What 0.5.0 changed after a look at the programs on a Mac (2026-12-11): the text of an editable combo box sat at the top of the field (Schriftart, Schriftgrad), the traffic lights sat at
/// the top of the 68 px title bar while the name stood in its middle, and the menu of the program said "About Avalonia" and "Hide Avalonia Application". The traffic lights are AppKit's and
/// were checked on the Mac mini (MacApp.PlaceTrafficLights: centred at 34 after opening, resizing, maximising and restoring; clicks beside them reach the window); here the parts that
/// headless Avalonia can see.
/// </summary>
public sealed class ReleaseFiveTests
{
    [AvaloniaTheory]
    [InlineData("font-name")]
    [InlineData("font-size")]
    public void The_text_of_an_editable_combo_box_of_the_ribbon_is_in_the_middle_of_the_field(string id)
    {
        Ui.Theme(false);
        var parts = RibbonSample.Window();
        Ui.Show(parts.Window);
        var combo = (ComboBox)parts.Ribbon.ViewOf(id)!;
        var box = combo.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "PART_EditableTextBox");
        Assert.Equal(VerticalAlignment.Center, box.VerticalContentAlignment);

        var text = box.GetVisualDescendants().OfType<TextPresenter>().Single();
        var top = text.TranslatePoint(default, combo)!.Value.Y;
        var middle = top + (text.Bounds.Height / 2);
        Assert.InRange(middle, (combo.Bounds.Height / 2) - 1.5, (combo.Bounds.Height / 2) + 1.5);
    }

    [AvaloniaFact]
    public void A_combo_box_of_a_program_gets_the_text_in_the_middle_too()
    {
        Ui.Theme(false);
        var combo = new ComboBox { IsEditable = true, Text = "Helvetica Neue", Width = 180, Height = 24, Padding = new Thickness(8, 0, 0, 0) };
        var window = Ui.Show(new MatWindow { Width = 300, Height = 120, Content = combo });
        var box = combo.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "PART_EditableTextBox");
        Assert.Equal(VerticalAlignment.Center, box.VerticalContentAlignment);
        window.Close();
    }

    [AvaloniaFact]
    public void The_theme_leaves_no_About_Avalonia_in_the_menu_of_the_program()
    {
        var menu = NativeMenu.GetMenu(Application.Current!);
        Assert.NotNull(menu);
        var headers = menu.Items.OfType<NativeMenuItem>().Select(i => i.Header ?? "").ToList();
        Assert.DoesNotContain(headers, h => h.Contains("Avalonia", StringComparison.Ordinal));
        Assert.NotEqual(MatAppMenu.AvaloniaDefaultName, Application.Current!.Name);
    }

    [AvaloniaFact]
    public void The_menu_has_About_and_the_settings_and_with_its_own_standard_items_hide_and_quit_in_the_language_of_the_program()
    {
        var calls = new List<string>();
        var menu = MatAppMenu.Build("ThixWrite", () => calls.Add("about"), () => calls.Add("settings"), standardItems: true);
        var items = menu.Items.Select(i => i is NativeMenuItemSeparator ? "—" : ((NativeMenuItem)i).Header).ToList();
        Assert.Equal(["About ThixWrite", "—", "Settings …", "—", "Hide ThixWrite", "Hide Others", "Show All", "—", "Quit ThixWrite"], items);

        var gestures = menu.Items.OfType<NativeMenuItem>().Where(i => i is not NativeMenuItemSeparator).ToDictionary(i => i.Header!, i => i.Gesture);
        Assert.Equal(new KeyGesture(Key.OemComma, KeyModifiers.Meta), gestures["Settings …"]);
        Assert.Equal(new KeyGesture(Key.H, KeyModifiers.Meta), gestures["Hide ThixWrite"]);
        Assert.Equal(new KeyGesture(Key.H, KeyModifiers.Meta | KeyModifiers.Alt), gestures["Hide Others"]);
        Assert.Equal(new KeyGesture(Key.Q, KeyModifiers.Meta), gestures["Quit ThixWrite"]);

        MatText.Language = "de";
        try
        {
            var german = MatAppMenu.Build("ThixWrite", () => { }, () => { }, standardItems: true).Items.OfType<NativeMenuItem>().Where(i => i is not NativeMenuItemSeparator).Select(i => i.Header).ToList();
            Assert.Equal(["Über ThixWrite", "Einstellungen …", "ThixWrite ausblenden", "Andere ausblenden", "Alle einblenden", "ThixWrite beenden"], german);
        }
        finally
        {
            MatText.Language = "en";
        }
    }

    [AvaloniaFact]
    public void Quit_runs_the_programs_own_way_to_end_when_it_gives_one()
    {
        var quits = 0;
        var menu = MatAppMenu.Build("ThixBar", null, null, standardItems: true, quit: () => quits++);
        var quit = menu.Items.OfType<NativeMenuItem>().Single(i => i.Header == "Quit ThixBar");
        ((Avalonia.Controls.INativeMenuItemExporterEventsImplBridge)quit).RaiseClicked();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, quits);
    }

    [AvaloniaFact]
    public void Without_its_own_standard_items_the_menu_has_only_what_the_program_gives_and_Avalonia_adds_the_rest()
    {
        Assert.Empty(MatAppMenu.Build("ThixWrite", about: null, settings: null, standardItems: false).Items);
        Assert.Equal(["About ThixWrite"], MatAppMenu.Build("ThixWrite", () => { }, null, standardItems: false).Items.OfType<NativeMenuItem>().Where(i => i is not NativeMenuItemSeparator).Select(i => i.Header));
        Assert.Equal(["Settings …"], MatAppMenu.Build("ThixWrite", null, () => { }, standardItems: false).Items.Select(i => (i as NativeMenuItem)?.Header));
    }

    [AvaloniaFact]
    public void Install_names_the_program_and_sets_its_menu()
    {
        var app = Application.Current!;
        var before = (app.Name, NativeMenu.GetMenu(app));
        try
        {
            var menu = MatAppMenu.Install(app, "ThixWrite", () => { }, () => { });
            Assert.Equal("ThixWrite", app.Name);
            Assert.Same(menu, NativeMenu.GetMenu(app));
        }
        finally
        {
            app.Name = before.Name;
            NativeMenu.SetMenu(app, before.Item2!);
        }
    }

    [Fact]
    public void The_bar_leaves_room_for_the_traffic_lights_where_the_window_puts_them()
    {
        // three buttons of 14 with 6 between them from the left of the lights, and the 18 that the bar of Windows has before the logo
        Assert.Equal(MatTitleBar.MacTrafficLightsLeft + (3 * 14) + (2 * 6) + 18, MatTitleBar.MacTrafficLights);
    }

    [AvaloniaFact]
    public void Placing_the_traffic_lights_does_nothing_where_there_are_none()
    {
        var window = Ui.Show(new MatWindow { Width = 400, Height = 200 });
        window.UseOwnTitleBar();
        var place = typeof(MatWindow).Assembly.GetType("MatDesktop.MacApp")!.GetMethod("PlaceTrafficLights")!;
        Assert.False((bool)place.Invoke(null, [window, MatTitleBar.DefaultHeight, MatTitleBar.MacTrafficLightsLeft])!);
        window.Close();
    }
}
