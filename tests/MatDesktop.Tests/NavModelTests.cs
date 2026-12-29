using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace MatDesktop.Tests;

/// <summary>The menu as data (MatNavModel, MatNav.Model; DESK-13): groups, counts, the rail, the current entry by its key, the keyboard.</summary>
public sealed class NavModelTests
{
    [Fact]
    public void Problems_names_keys_that_are_there_twice_empty_names_and_a_main_action_in_the_wrong_place()
    {
        Assert.Empty(PageSample.Menu().Problems());

        var model = new MatNavModel(
        [
            new MatNavSection(null, [new MatNavEntry("today", "home", "Today")]),
            new MatNavSection("Sales", [new MatNavEntry("invoices", "file-text", " "), new MatNavEntry("new", "plus", "New", Badge: 2, IsPrimaryAction: true)]),
        ])
        {
            Bottom = [new MatNavEntry("today", "settings", "Settings"), new MatNavEntry("", "", "Connections")],
        };
        Assert.Equal(
            [
                "The entry invoices has no label.",
                "The key today is there twice.",
                "The entry \"Connections\" has no key.",
                "The entry  has no icon.",
                "The main action new has a count.",
                "The main action new is not the first entry.",
            ],
            model.Problems());
        Assert.Equal(["today", "invoices", "new", "today", ""], model.Entries.Select(e => e.Key));
        Assert.Equal("Today", model.Find("today")?.Label);
        Assert.Null(model.Find(null));
    }

    [AvaloniaFact]
    public void A_model_draws_its_groups_and_counts_and_a_count_changes_without_drawing_the_menu_again()
    {
        Ui.Theme(false);
        var (window, nav) = PageSample.Window(null, new Panel(), "invoices");
        Ui.Show(window);

        Assert.Equal(["Sales", "Stock", "Finance"], Titles(nav).Select(t => t.Text));
        Assert.All(Titles(nav), t => Assert.Equal(12, t.FontSize));
        Assert.Equal(["today", "tasks", "customers", "quotes", "invoices", "items", "stock", "payments", "reports", "connections", "settings"], nav.Entries.Select(e => e.Key));

        var invoices = nav.Find("invoices")!;
        Assert.Same(invoices, nav.Current);
        Assert.Equal("3", CountOf(invoices));
        Assert.Equal("99+", CountOf(nav.Find("payments")!));
        Assert.Equal("Payments, 1,204", AutomationProperties.GetName(nav.Find("payments")!));
        Assert.Null(CountOf(nav.Find("items")!));
        Assert.Equal("Invoices, 3 overdue", AutomationProperties.GetName(invoices));
        Assert.Equal("Tasks, 5", AutomationProperties.GetName(nav.Find("tasks")!));
        Assert.Equal("Items", AutomationProperties.GetName(nav.Find("items")!));
        Assert.Equal("Invoices (Ctrl+3)", ToolTip.GetTip(invoices));

        // a screen reader hears the group: its items stand in an element of that name
        var group = invoices.GetVisualAncestors().OfType<StackPanel>().First(p => AutomationProperties.GetName(p) == "Sales");
        Assert.Equal(AutomationControlType.Group, ControlAutomationPeer.CreatePeerForElement(group).GetAutomationControlType());

        Assert.True(nav.SetBadge("invoices", 4, MatTone.Danger, "4 overdue"));
        Assert.True(nav.SetBadge("items", 7));
        Assert.True(nav.SetBadge("quotes", 0));
        Assert.False(nav.SetBadge("gone", 1));
        Ui.Settle(window);
        Assert.Same(invoices, nav.Find("invoices"));
        Assert.Equal("4", CountOf(invoices));
        Assert.Equal("Invoices, 4 overdue", AutomationProperties.GetName(invoices));
        Assert.Equal("7", CountOf(nav.Find("items")!));
        Assert.Null(CountOf(nav.Find("quotes")!));
        window.Close();
    }

    [AvaloniaFact]
    public void On_the_rail_a_title_is_a_line_and_a_count_a_dot_that_its_tooltip_puts_in_words()
    {
        Ui.Theme(false);
        var (window, nav) = PageSample.Window(null, new Panel(), "invoices");
        Ui.Show(window);
        var invoices = nav.Find("invoices")!;
        Assert.False(Part(invoices, "Dot").IsVisible);

        nav.IsFolded = true;
        Ui.Settle(window);
        Assert.Equal(MatNav.RailWidth, nav.Width);
        Assert.Empty(Titles(nav));
        var groups = nav.GetVisualDescendants().OfType<StackPanel>().Where(p => AutomationProperties.GetName(p) is "Sales" or "Stock" or "Finance").ToList();
        Assert.Equal(3, groups.Count);
        Assert.All(groups, g => Assert.Single(g.GetVisualDescendants().OfType<Border>(), b => b is { Height: 1, IsEffectivelyVisible: true }));
        Assert.Null(CountOf(invoices));
        Assert.True(Part(invoices, "Dot").IsEffectivelyVisible);
        Assert.False(Part(nav.Find("items")!, "Dot").IsVisible);
        Assert.Equal("Invoices, 3 overdue (Ctrl+3)", ToolTip.GetTip(invoices));
        Assert.Equal("Items", ToolTip.GetTip(nav.Find("items")!));

        // a model set while the menu is folded comes folded
        nav.Model = PageSample.Menu(overdue: 1);
        Ui.Settle(window);
        Assert.Empty(Titles(nav));
        Assert.All(nav.Entries, e => Assert.True(e.IsFolded));
        nav.IsFolded = false;
        Ui.Settle(window);
        Assert.Equal(3, Titles(nav).Count);
        window.Close();
    }

    [AvaloniaFact]
    public void The_current_entry_stays_the_current_one_by_its_key_when_the_model_changes()
    {
        Ui.Theme(false);
        var (window, nav) = PageSample.Window(null, new Panel(), "today");
        Ui.Show(window);
        var invoked = new List<string>();
        nav.EntryInvoked += (_, key) => invoked.Add(key);

        nav.Find("stock")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(["stock"], invoked);
        Assert.Equal("stock", nav.CurrentKey);

        nav.Model = PageSample.Menu(overdue: 1);
        Assert.Equal("stock", nav.Current?.Key);
        Assert.Equal("1", nav.Find("invoices")!.BadgeText);

        // a model without the entry marks none; the entry is the current one again when it comes back
        nav.Model = new MatNavModel([new MatNavSection("Sales", [new MatNavEntry("invoices", "file-text", "Invoices")]), new MatNavSection("Empty", [])]);
        Ui.Settle(window);
        Assert.Null(nav.Current);
        Assert.Equal(["Sales"], Titles(nav).Select(t => t.Text)); // a group without entries is not drawn
        nav.Model = PageSample.Menu();
        Assert.Equal("stock", nav.Current?.Key);

        nav.CurrentKey = "today";
        Assert.Equal("today", nav.Current?.Key);
        Assert.Single(nav.Entries, e => e.IsCurrent);
        Assert.Equal(["stock"], invoked); // the program's own choice is no choice of the person
        window.Close();
    }

    [AvaloniaFact]
    public void The_arrow_keys_walk_across_the_groups_home_and_end_jump_and_enter_chooses()
    {
        Ui.Theme(false);
        var (window, nav) = PageSample.Window(null, new Panel(), "today");
        Ui.Show(window);
        var invoked = new List<string>();
        nav.EntryInvoked += (_, key) => invoked.Add(key);
        string? Focused() => (window.FocusManager?.GetFocusedElement() as MatNavItem)?.Key;
        string? Press(Key key)
        {
            window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
            window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
            Ui.Settle(window);
            return Focused();
        }

        nav.Find("tasks")!.Focus(NavigationMethod.Tab);
        Assert.Equal("customers", Press(Key.Down)); // out of the entries above into the first group
        Assert.Equal("tasks", Press(Key.Up));
        Assert.Equal("settings", Press(Key.End));
        Assert.Equal("settings", Press(Key.Down)); // the end is the end
        Assert.Equal("connections", Press(Key.Up));
        Assert.Equal("reports", Press(Key.Up)); // over the line, out of the entries at the foot
        Assert.Equal("today", Press(Key.Home));
        nav.Find("invoices")!.Focus(NavigationMethod.Tab);
        Assert.Equal("items", Press(Key.Down));
        Assert.Empty(invoked);

        Press(Key.Enter);
        Assert.Equal(["items"], invoked);
        Assert.Equal("items", nav.CurrentKey);
        window.Close();
    }

    [AvaloniaFact]
    public void A_low_window_scrolls_the_groups_and_keeps_the_entries_below_the_line()
    {
        Ui.Theme(false);
        var (window, nav) = PageSample.Window(null, new Panel(), "today", height: 420);
        Ui.Show(window);
        var scroll = nav.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.IsEffectivelyVisible && s.GetVisualDescendants().OfType<MatNavItem>().Any());
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height + 10);
        var settings = nav.Find("settings")!;
        Assert.DoesNotContain(scroll, settings.GetVisualAncestors());
        Assert.True(settings.TranslatePoint(new Point(0, settings.Bounds.Height), window)!.Value.Y < 420);

        // an item is as wide as the ones below the line: the scroll bar stands in the margin
        Assert.Equal(settings.Bounds.Width, nav.Find("today")!.Bounds.Width);
        nav.Find("settings")!.Focus(NavigationMethod.Tab);
        window.KeyPress(Key.Up, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyPress(Key.Up, RawInputModifiers.None, PhysicalKey.None, null);
        Ui.Settle(window);
        Assert.True(scroll.Offset.Y > 0); // the entry with the focus is seen
        window.Close();
    }

    [AvaloniaFact]
    public void The_current_entry_of_a_low_menu_is_scrolled_into_sight()
    {
        Ui.Theme(false);
        var (window, nav) = PageSample.Window(null, new Panel(), "reports", height: 420); // the page of the last start
        Ui.Show(window);
        var scroll = nav.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.IsEffectivelyVisible && s.GetVisualDescendants().OfType<MatNavItem>().Any());
        bool IsSeen(string key)
        {
            Ui.Settle(window);
            var item = nav.Find(key)!;
            var top = item.TranslatePoint(default, scroll)!.Value.Y;
            return top >= -0.5 && top + item.Bounds.Height <= scroll.Viewport.Height + 0.5;
        }

        Assert.True(IsSeen("reports"));
        Assert.False(IsSeen("today"));
        nav.CurrentKey = "today"; // a link of a page, a shortcut
        Assert.True(IsSeen("today"));
        nav.CurrentKey = "reports";
        Assert.True(IsSeen("reports"));

        nav.CurrentKey = "gone";
        scroll.Offset = default;
        nav.Model = PageSample.Menu() with { Bottom = [] };
        nav.CurrentKey = "reports";
        scroll.Offset = default;
        nav.Model = PageSample.Menu();
        Assert.True(IsSeen("reports"));
        window.Close();
    }

    [AvaloniaFact]
    public void The_focus_stays_on_its_entry_when_the_model_changes()
    {
        Ui.Theme(false);
        var (window, nav) = PageSample.Window(null, new Panel(), "today");
        Ui.Show(window);
        string? Focused() => (window.FocusManager?.GetFocusedElement() as MatNavItem)?.Key;
        nav.EntryInvoked += (_, _) => nav.Model = PageSample.Menu(overdue: 1); // a module was switched on
        nav.Find("tasks")!.Focus(NavigationMethod.Tab);
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
        Ui.Settle(window);
        Assert.Equal("tasks", Focused());
        Assert.Contains(":focus-visible", nav.Find("tasks")!.Classes);
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.None, null);
        Assert.Equal("customers", Focused());

        // the entry went with its module: the current one has the focus, or the first
        nav.Model = new MatNavModel([new MatNavSection(null, [new MatNavEntry("today", "home", "Today"), new MatNavEntry("tasks", "check-square", "Tasks")])]);
        Assert.Equal("tasks", Focused());
        nav.Model = new MatNavModel([new MatNavSection(null, [new MatNavEntry("today", "home", "Today"), new MatNavEntry("help", "info", "Help")])]);
        Assert.Equal("today", Focused());

        // a menu without the focus takes it from nobody
        nav.FoldButton.Focus();
        nav.Model = PageSample.Menu();
        Ui.Settle(window);
        Assert.Same(nav.FoldButton, window.FocusManager?.GetFocusedElement());
        window.Close();
    }

    [AvaloniaFact]
    public void The_focus_is_on_its_entry_when_the_person_comes_back_to_a_menu_that_was_drawn_again()
    {
        Ui.Theme(false);
        var (window, nav) = PageSample.Window(null, new Panel(), "today");
        Ui.Show(window);
        nav.Find("tasks")!.Focus(NavigationMethod.Tab);
        Ui.Leave(window);
        nav.Model = new MatNavModel([new MatNavSection(null, [new MatNavEntry("today", "home", "Today")])]);
        nav.Model = PageSample.Menu(overdue: 1); // the module is back
        Ui.Settle(window);
        Assert.Null(window.FocusManager?.GetFocusedElement()); // while the person is away nothing is taken
        Ui.Return(window);
        Assert.Same(nav.Find("tasks"), window.FocusManager?.GetFocusedElement());
        Assert.Contains(":focus-visible", nav.Find("tasks")!.Classes);

        // another button of the menu keeps it
        nav.FoldButton.Focus();
        Ui.Leave(window);
        nav.Model = PageSample.Menu();
        Ui.Return(window);
        Assert.Same(nav.FoldButton, window.FocusManager?.GetFocusedElement());
        window.Close();
    }

    [AvaloniaFact]
    public void The_main_action_carries_no_count_whoever_gives_it_one()
    {
        Ui.Theme(false);
        var model = new MatNavModel([new MatNavSection(null, [new MatNavEntry("new", "plus", "New invoice", Badge: 3, BadgeTone: MatTone.Danger, IsPrimaryAction: true), new MatNavEntry("today", "home", "Today")])]);
        Assert.Equal(["The main action new has a count."], model.Problems());
        var nav = new MatNav { AppName = "Example", Model = model };
        var window = Ui.Show(new MatWindow { Width = 1180, Height = 600, Content = new DockPanel { Children = { nav } } });
        nav.SetBadge("new", 4, MatTone.Warning, "4 waiting");
        foreach (var folded in new[] { false, true })
        {
            nav.IsFolded = folded;
            Ui.Settle(window);
            var action = nav.Find("new")!;
            Assert.Null(CountOf(action));
            Assert.False(Part(action, "Dot").IsVisible);
            Assert.Equal("New invoice", AutomationProperties.GetName(action));
        }

        window.Close();
    }

    [AvaloniaFact]
    public void A_menu_of_items_shows_no_group_and_a_model_taken_away_shows_the_items_again()
    {
        Ui.Theme(false);
        var nav = new MatNav { AppName = "Example", Version = "1.4.2", Channel = "release" };
        var overview = new MatNavItem("dashboard", "Overview") { IsCurrent = true };
        nav.Items.Add(overview);
        nav.Settings = new MatNavItem("settings", "Settings");
        var window = Ui.Show(new MatWindow { Width = 1180, Height = 600, Content = new DockPanel { Children = { nav } } });
        Assert.True(overview.IsEffectivelyVisible);
        Assert.Empty(nav.Entries);
        Assert.Same(overview, nav.Current);

        nav.Model = PageSample.Menu();
        Ui.Settle(window);
        Assert.False(overview.IsEffectivelyVisible);
        Assert.False(nav.Settings.IsEffectivelyVisible);
        Assert.Null(nav.Current);

        nav.Model = null;
        Ui.Settle(window);
        Assert.True(overview.IsEffectivelyVisible);
        Assert.Same(overview, nav.Current);
        window.Close();
    }

    /// <summary>The titles of the groups that are seen.</summary>
    private static List<TextBlock> Titles(MatNav nav) => [.. nav.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Text is "Sales" or "Stock" or "Finance" && t.TemplatedParent is null)];

    /// <summary>The count that is seen in an item, or null.</summary>
    private static string? CountOf(MatNavItem item) => Part(item, "Count") is { IsEffectivelyVisible: true } count ? count.GetVisualDescendants().OfType<TextBlock>().Single().Text : null;

    private static Border Part(MatNavItem item, string name) => item.GetVisualDescendants().OfType<Border>().Single(b => b.Name == name);
}
