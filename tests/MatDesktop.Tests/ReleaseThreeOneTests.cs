using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace MatDesktop.Tests;

/// <summary>
/// What 0.3.1 fixed after the first program used the ribbon (ThixOffice): the definition knows no language (the ribbon gives the word of the file tab), the ribbon can leave only its
/// collapse key to the program, the backstage shows the focus ring only after the keyboard, a page without an entry, and the state setters reach every item of an id (ribbon and quick access).
/// </summary>
public sealed class ReleaseThreeOneTests
{
    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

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

    private static (MatWindow Window, MatRibbon Ribbon, MatBackstage Backstage) Show()
    {
        Ui.Theme(false);
        var (window, ribbon, backstage, _) = RibbonSample.Window();
        Ui.Show(window);
        return (window, ribbon, backstage);
    }

    private static bool FocusVisible(Control control) => control.Classes.Contains(":focus-visible");

    // ---------------------------------------------------------------------------------------------------- 1. the definition knows no language

    [Fact]
    public void The_definition_of_a_ribbon_names_nothing_of_MatDesktop_but_itself()
    {
        var text = File.ReadAllText(Path.Combine(Paths.Package, "Ribbon", "MatRibbonModel.cs"));
        var code = string.Join('\n', text.Split('\n').Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)));
        var foreign = Regex.Matches(code, @"\bMat(?!Ribbon|Desktop;)[A-Z]\w*").Select(m => m.Value).Distinct().ToList();
        Assert.True(foreign.Count == 0, "MatRibbonModel.cs uses " + string.Join(", ", foreign));
        Assert.Null(typeof(MatRibbonDefinition).GetProperty("FileText"));

        // what the definition says, it says without a language
        var definition = new MatRibbonDefinition { FileLabel = "Datei", FileKeyTip = "d" };
        Assert.Equal("Datei", definition.FileLabel);
    }

    [AvaloniaFact]
    public void The_ribbon_gives_the_word_of_the_file_tab_when_the_definition_has_none()
    {
        Ui.Theme(false);
        var ribbon = new MatRibbon(RibbonSample.Definition());
        Assert.Null(ribbon.Definition.FileLabel);
        Assert.Equal(MatText.Get("ribbon.file"), ribbon.FileText);
        Assert.Equal(MatText.Get("ribbon.file"), ribbon.FileButton.Content);
        Assert.Equal(MatText.Get("ribbon.fileKeyTip"), ribbon.FileKeyTip);

        var own = RibbonSample.Definition();
        own.FileLabel = "Dokument";
        own.FileKeyTip = "k";
        ribbon.Definition = own;
        Assert.Equal("Dokument", ribbon.FileButton.Content);
        Assert.Equal("K", ribbon.FileKeyTip);

        var window = Ui.Show(new MatWindow { Width = 1320, Height = 300, Content = ribbon });
        ribbon.ShowKeyTips();
        Assert.Equal(MatRibbon.FileId, ribbon.ShownKeyTips["K"]);
        window.Close();
    }

    // ---------------------------------------------------------------------------------------------------- 2. the collapse key alone

    [AvaloniaFact]
    public void A_program_that_owns_the_collapse_key_keeps_the_key_tips_of_the_ribbon()
    {
        var (window, ribbon, _) = Show();
        ribbon.HandlesCollapseKey = false;
        Press(window, Key.F1, RawInputModifiers.Control);
        Assert.False(ribbon.IsCollapsed);
        Alt(window);
        Assert.Equal(MatRibbonKeyTipMode.Tabs, ribbon.KeyTipMode);
        Press(window, Key.Escape);
        Assert.Equal(MatRibbonKeyTipMode.None, ribbon.KeyTipMode);

        // the old switch still gives up all of the window's keys
        ribbon.HandlesCollapseKey = true;
        ribbon.HandlesWindowKeys = false;
        Press(window, Key.F1, RawInputModifiers.Control);
        Assert.False(ribbon.IsCollapsed);
        Alt(window);
        Assert.Equal(MatRibbonKeyTipMode.None, ribbon.KeyTipMode);

        ribbon.HandlesWindowKeys = true;
        Press(window, Key.F1, RawInputModifiers.Control);
        Assert.True(ribbon.IsCollapsed);
        window.Close();
    }

    // ---------------------------------------------------------------------------------------------------- 3. the focus ring only after the keyboard

    [AvaloniaFact]
    public void The_backstage_shows_the_focus_ring_only_when_the_keyboard_opened_it()
    {
        var (window, ribbon, backstage) = Show();
        var told = new List<bool>();
        ribbon.FileRequested += (_, e) => told.Add(e.ByKeyboard);

        // the mouse: the entry has the focus (Escape works) but no ring
        var file = ribbon.FileButton;
        var at = file.TranslatePoint(new Point(file.Bounds.Width / 2, file.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Ui.Settle(window);
        Assert.True(backstage.IsOpen);
        Assert.True(backstage.Current!.IsFocused);
        Assert.False(FocusVisible(backstage.Current));
        Press(window, Key.Escape);
        Assert.False(backstage.IsOpen);

        // Alt, F: with the ring
        Alt(window);
        Press(window, Key.F);
        Assert.True(backstage.IsOpen);
        Assert.True(backstage.Current!.IsFocused);
        Assert.True(FocusVisible(backstage.Current));
        Assert.Equal([false, true], told);
        backstage.Close();

        // Enter on the file tab is the keyboard too
        file.Focus(NavigationMethod.Tab);
        Press(window, Key.Enter);
        Assert.True(backstage.IsOpen);
        Assert.Equal([false, true, true], told);
        backstage.Close();

        // a program's own call: without the ring unless it says that it was the keyboard
        backstage.Open();
        Assert.False(FocusVisible(backstage.Current!));
        backstage.Close();
        backstage.Open(backstage.Items[1], byKeyboard: true);
        Assert.True(FocusVisible(backstage.Items[1]));
        window.Close();
    }

    // ---------------------------------------------------------------------------------------------------- 4. a page without an entry

    [AvaloniaFact]
    public void The_backstage_shows_a_page_without_an_entry_and_back_and_escape_close_it()
    {
        var (window, _, backstage) = Show();
        var about = new TextBlock { Text = "Über Writer" };
        backstage.AboutRequested += (_, _) => backstage.ShowPage(about);
        var opened = 0;
        backstage.Opened += (_, _) => opened++;

        backstage.Open();
        Assert.Equal("Neu", backstage.Current?.Label);
        Click(backstage.VersionButton);
        Ui.Settle(window);
        Assert.True(backstage.IsOpen);
        Assert.Same(about, backstage.CurrentPage);
        Assert.Null(backstage.Current);
        Assert.All(backstage.Items.Concat(backstage.LowerItems), i => Assert.False(i.IsCurrent));
        Assert.Equal(1, opened); // it was open already
        Assert.True(backstage.BackButton.IsFocused);

        Press(window, Key.Escape);
        Assert.False(backstage.IsOpen);

        // from a closed backstage it opens with the page; the arrow closes it; Open shows the pages of the entries again
        backstage.ShowPage(about);
        Assert.True(backstage.IsOpen);
        Assert.Equal(2, opened);
        Assert.Same(about, backstage.CurrentPage);
        Click(backstage.BackButton);
        Assert.False(backstage.IsOpen);
        backstage.Open();
        Assert.Equal("Neu", backstage.Current?.Label);
        Assert.NotSame(about, backstage.CurrentPage);

        // an entry after the page: its page, current
        backstage.ShowPage(about);
        Click(backstage.Items[1]);
        Assert.Equal("Öffnen", backstage.Current?.Label);
        window.Close();
    }

    // ---------------------------------------------------------------------------------------------------- 5. one id, every item

    [AvaloniaFact]
    public void The_state_setters_reach_every_item_of_an_id_in_the_ribbon_and_the_quick_access()
    {
        Ui.Theme(false);
        var definition = RibbonSample.Definition();
        var ribbonCut = definition.Get<MatRibbonButton>("cut");
        var ribbonBold = definition.Get<MatRibbonToggle>("bold");
        var quick = new MatQuickAccess(definition);
        var quickCut = new MatRibbonButton("cut", "Ausschneiden", "cut") { Shortcut = "Strg+X" };
        var quickBold = new MatRibbonToggle("bold", "Fett", "bold");
        quick.Add(quickCut);
        quick.Add(quickBold);
        var window = Ui.Show(new MatWindow { Width = 300, Height = 100, Content = quick });

        // the sharing is meant: no problem; Find and Get give the ribbon's, FindAll both
        Assert.Empty(definition.Problems());
        Assert.Equal([quickCut, quickBold], definition.QuickAccess);
        Assert.Same(ribbonCut, definition.Find("cut"));
        Assert.Same(ribbonBold, definition.Get<MatRibbonToggle>("bold"));
        Assert.Equal([ribbonCut, quickCut], definition.FindAll("cut"));
        Assert.Empty(definition.FindAll("nothing"));

        definition.SetEnabled("cut", false);
        Assert.False(ribbonCut.IsEnabled);
        Assert.False(quickCut.IsEnabled);
        Assert.False(quick.Buttons["cut"].IsEnabled);

        definition.SetChecked("bold", true);
        Assert.True(ribbonBold.IsChecked);
        Assert.True(quickBold.IsChecked);

        // a press of the quick access's toggle checks the ribbon's too
        definition.Invoke(quickBold);
        Assert.False(quickBold.IsChecked);
        Assert.False(ribbonBold.IsChecked);

        // an item of the quick access alone is found and set as well
        var redo = new MatRibbonButton("redo", "Wiederholen", "redo");
        quick.Add(redo);
        Assert.Same(redo, definition.Find("redo"));
        definition.SetEnabled("redo", false);
        Assert.False(quick.Buttons["redo"].IsEnabled);
        Assert.Throws<KeyNotFoundException>(() => definition.SetChecked("redo", true));

        // an id twice inside the ribbon is still a problem
        definition.Tabs[0].Groups[0].Items.Add(new MatRibbonButton("cut", "Noch einmal"));
        definition.Reindex();
        Assert.Contains(definition.Problems(), p => p.Contains("cut is there twice", StringComparison.Ordinal));
        window.Close();
    }
}
