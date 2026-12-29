using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace MatDesktop.Tests;

/// <summary>A list with the details of the chosen entry beside it (DESK-15): MatMasterDetail and MatDetailPane in a window without a screen.</summary>
public sealed class MasterDetailTests
{
    private static (MatWindow Window, MatMasterDetail Split, MatEntryList<SampleInvoice> List, MatDetailPane Pane) Show(double width)
    {
        Ui.Theme(dark: false);
        var (split, list, pane) = PageSample.MasterDetailPage();
        return (Ui.Show(new MatWindow { Width = width, Height = 700, Content = split }), split, list, pane);
    }

    private static Border Host(MatMasterDetail split) => ((Grid)split.Child!).Children.OfType<Border>().Single();

    private static object? Focused(TopLevel window) => window.FocusManager!.GetFocusedElement();

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Ui.Settle(window);
    }

    [AvaloniaFact]
    public void The_details_stand_beside_the_list_where_there_is_room()
    {
        var (window, split, _, pane) = Show(1320);
        var host = Host(split);
        Assert.True(split.IsDetailAvailable);
        Assert.True(host.IsVisible);
        Assert.Equal(new Rect(900, 0, 420, 700), host.Bounds);
        Assert.Equal(new Size(900, 700), split.Master!.Bounds.Size);
        Assert.Equal(new Thickness(1, 0, 0, 0), host.BorderThickness);
        Assert.True(pane.IsEffectivelyVisible);

        // narrower than 320 it does not get, and the list has what is left
        split.DetailWidth = 100;
        Ui.Settle(window);
        Assert.Equal((MatMasterDetail.SmallestDetailWidth, 1000d), (host.Bounds.Width, split.Master.Bounds.Width));
        split.DetailWidth = double.NaN;
        Assert.Equal(420, split.DetailWidth);
        window.Close();
    }

    [AvaloniaFact]
    public void A_narrow_window_has_the_list_alone_and_the_choice_stays()
    {
        var (window, split, list, pane) = Show(1000);
        var (openChanged, available) = (0, new List<bool>());
        split.DetailOpenChanged += (_, _) => openChanged++;
        split.PropertyChanged += (_, e) =>
        {
            if (e.Property == MatMasterDetail.IsDetailAvailableProperty)
            {
                available.Add(e.GetNewValue<bool>());
            }
        };
        Assert.False(split.IsDetailAvailable);
        Assert.False(Host(split).IsVisible);
        Assert.False(pane.IsEffectivelyVisible);
        Assert.Equal(1000, split.Master!.Bounds.Width);

        // F6 and Escape are not the control's then
        list.Table.FocusChosen();
        var heard = new List<Key>();
        window.KeyDown += (_, e) => heard.Add(e.Key);
        Press(window, PhysicalKey.F6);
        Press(window, PhysicalKey.Escape);
        Assert.Equal([Key.F6, Key.Escape], heard);

        // wider: the details are there without another word, exactly from the limit on
        Resize(window, 1099);
        Assert.False(split.IsDetailAvailable);
        Resize(window, 1100);
        Assert.True(Host(split).IsVisible);
        Assert.Equal(680, split.Master.Bounds.Width);
        split.MinWidthForDetail = 1200;
        Ui.Settle(window);
        Assert.False(Host(split).IsVisible);
        Assert.Equal([true, false], available);
        Assert.True(split.IsDetailOpen);
        Assert.Equal(0, openChanged);
        window.Close();
    }

    [AvaloniaFact]
    public void F6_goes_between_the_list_and_the_details()
    {
        var (window, split, list, pane) = Show(1320);
        list.Table.SelectedItem = PageSample.Invoices[2];
        list.Table.FocusChosen();
        Ui.Settle(window);
        var row = list.Table.List.ContainerFromIndex(2);
        Assert.Same(row, Focused(window));

        Press(window, PhysicalKey.F6);
        Assert.Same(pane.OpenButton, Focused(window));
        Assert.Contains(":focus-visible", pane.OpenButton.Classes);
        Press(window, PhysicalKey.F6);
        Assert.Same(row, Focused(window));
        Press(window, PhysicalKey.F6, RawInputModifiers.Shift);
        Assert.Same(pane.OpenButton, Focused(window));

        // another row was chosen meanwhile: the list means its chosen row
        list.Table.SelectedItem = PageSample.Invoices[4];
        Ui.Settle(window);
        Press(window, PhysicalKey.F6);
        Assert.Same(list.Table.List.ContainerFromIndex(4), Focused(window));

        // from the search and back to the search
        list.Toolbar.SearchBox.Focus();
        Press(window, PhysicalKey.F6);
        Press(window, PhysicalKey.F6);
        Assert.Same(list.Toolbar.SearchBox, Focused(window));

        // with Ctrl it is the key of somebody else
        Press(window, PhysicalKey.F6, RawInputModifiers.Control);
        Assert.Same(list.Toolbar.SearchBox, Focused(window));
        Assert.True(split.IsDetailOpen);
        window.Close();
    }

    [AvaloniaFact]
    public void Escape_closes_the_details_and_the_focus_goes_back_to_the_list()
    {
        var (window, split, list, pane) = Show(1320);
        var changes = new List<bool>();
        split.DetailOpenChanged += (_, _) => changes.Add(split.IsDetailOpen);
        list.Table.FocusChosen();
        Press(window, PhysicalKey.F6);
        Assert.Same(pane.OpenButton, Focused(window));
        var heard = 0;
        window.KeyDown += (_, _) => heard++;

        Press(window, PhysicalKey.Escape);
        Assert.False(split.IsDetailOpen);
        Assert.False(Host(split).IsVisible);
        Assert.Equal(1320, split.Master!.Bounds.Width);
        Assert.Same(list.Table.List.ContainerFromIndex(0), Focused(window));
        Assert.Equal([false], changes);
        Assert.Equal(0, heard);

        // the next Escape is the window's
        Press(window, PhysicalKey.Escape);
        Assert.Equal(1, heard);

        // opened again by the button of the page, closed by the button of the pane
        Click(window, (Button)Text(split.Master, "Details").FindAncestorOfType<Button>()!);
        Assert.True(Host(split).IsVisible);
        list.Table.FocusChosen();
        Click(window, pane.CloseButton);
        Assert.False(split.IsDetailOpen);
        Assert.Equal([false, true, false], changes);
        Assert.Same(list.Table.List.ContainerFromIndex(0), Focused(window));

        // from the list as well, and the focus stays where it is
        split.IsDetailOpen = true;
        Ui.Settle(window);
        list.Toolbar.SearchBox.Focus();
        Press(window, PhysicalKey.Escape);
        Assert.False(split.IsDetailOpen);
        Assert.Same(list.Toolbar.SearchBox, Focused(window));
        window.Close();
    }

    [AvaloniaFact]
    public void The_focus_is_not_lost_with_the_details()
    {
        // the window becomes narrower
        var (window, split, list, pane) = Show(1320);
        pane.OpenButton.Focus();
        Resize(window, 1000);
        Assert.False(Host(split).IsVisible);
        Assert.Same(list.Table.List.ContainerFromIndex(0), Focused(window));

        // the program closes them, takes them away, or gives others
        Resize(window, 1320);
        pane.OpenButton.Focus();
        split.IsDetailOpen = false;
        Ui.Settle(window);
        Assert.Same(list.Table.List.ContainerFromIndex(0), Focused(window));
        split.IsDetailOpen = true;
        Ui.Settle(window);
        pane.OpenButton.Focus();
        var other = new MatDetailPane { Kind = "Quote", Title = "AN-2026-0007" };
        split.Detail = other;
        Ui.Settle(window);
        Assert.Same(other.OpenButton, Focused(window));
        split.Detail = null;
        Ui.Settle(window);
        Assert.False(Host(split).IsVisible);
        Assert.Same(list.Table.List.ContainerFromIndex(0), Focused(window));

        // the pane that was taken away does not close anything any more
        split.Detail = other;
        split.Detail = pane;
        Click(window, pane.OpenButton);
        other.CloseButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.True(split.IsDetailOpen);

        // closed while the person was in another window: on the way back the list has the focus
        pane.OpenButton.Focus();
        Ui.Leave(window);
        split.IsDetailOpen = false;
        Ui.Settle(window);
        Ui.Return(window);
        Assert.Same(list.Table.List.ContainerFromIndex(0), Focused(window));
        window.Close();
    }

    [AvaloniaFact]
    public void The_pane_has_a_head_and_sections_that_scroll()
    {
        var (window, _, _, pane) = Show(1320);
        var opened = 0;
        pane.OpenRequested += (_, _) => opened++;
        Click(window, pane.OpenButton);
        Assert.Equal(1, opened);

        Assert.Equal("Invoice RE-2026-0142", AutomationProperties.GetName(pane));
        var peer = ControlAutomationPeer.CreatePeerForElement(pane);
        Assert.Equal((AutomationControlType.Pane, "Invoice RE-2026-0142"), (peer.GetAutomationControlType(), peer.GetName()));
        Assert.Equal("Close details", AutomationProperties.GetName(pane.CloseButton));
        Assert.Equal("Close details (Esc)\nF6 goes between the list and the details", ToolTip.GetTip(pane.CloseButton));
        var title = Text(pane, "RE-2026-0142");
        var kind = Text(pane, "Invoice");
        Assert.Equal((12d, MatTokens.Type.FsXl, 2), (kind.FontSize, title.FontSize, AutomationProperties.GetHeadingLevel(title)));
        var section = Text(pane, "Lines");
        Assert.Equal((13d, 3), (section.FontSize, AutomationProperties.GetHeadingLevel(section)));

        // another entry: a long name, no kind, more sections than fit
        var facts = pane.Sections[0];
        pane.ClearSections();
        Assert.Empty(pane.Sections);
        pane.Kind = null;
        pane.Title = new string('n', 30) + " " + new string('m', 200);
        pane.AddSection("Again", facts).AddSection(null, new Border { Height = 2000 });
        Ui.Settle(window);
        Assert.Equal(2, pane.Sections.Count);
        Assert.Equal(pane.Title, AutomationProperties.GetName(pane));
        Assert.Equal(pane.Title, ToolTip.GetTip(title));
        Assert.False(kind.IsVisible);
        Assert.Equal(2, title.TextLayout.TextLines.Count);
        Assert.Equal(420 - 1, pane.Bounds.Width);
        Assert.True(Right(pane.CloseButton, pane) <= pane.Bounds.Width);
        var scroll = pane.GetVisualDescendants().OfType<ScrollViewer>().First();
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height);
        Assert.Equal(scroll.Viewport.Width, scroll.Extent.Width);
        scroll.Offset = new Vector(0, 500);
        pane.ClearSections();
        Assert.Equal(default, scroll.Offset);

        // the focus that was in a section is on the head
        var link = new Button { Content = "PDF" };
        pane.AddSection("Files", link);
        Ui.Settle(window);
        link.Focus();
        pane.ClearSections();
        Assert.Same(pane.OpenButton, Focused(window));
        pane.OpenButton.IsVisible = false;
        pane.AddSection("Files", link);
        Ui.Settle(window);
        link.Focus();
        pane.ClearSections();
        Assert.Same(pane.CloseButton, Focused(window));
        window.Close();
    }

    [Fact]
    public void Its_words_are_there_in_german()
    {
        Assert.Equal(["Öffnen", "Details schließen", "F6 wechselt zwischen Liste und Details"], new[] { "detail.open", "detail.close", "detail.keys" }.Select(k => MatText.German[k]));
    }

    private static TextBlock Text(Control root, string text) => root.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == text);

    private static double Right(Control control, Visual root) => control.TranslatePoint(new Point(control.Bounds.Width, 0), root)!.Value.X;

    private static void Resize(Window window, double width)
    {
        window.Width = width;
        Ui.Settle(window);
    }

    private static void Click(Window window, Control control)
    {
        var middle = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseMove(middle);
        window.MouseDown(middle, MouseButton.Left);
        window.MouseUp(middle, MouseButton.Left);
        Ui.Settle(window);
    }
}
