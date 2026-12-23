using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MatDesktop.Tests;

/// <summary>The blocks of a page (DESK-12): the frame, the actions, the toolbar, the table, the pager, the pill and the list that joins them.</summary>
public sealed class PageKitTests
{
    [AvaloniaFact]
    public void A_page_stands_in_the_order_of_the_web_with_the_actions_left_and_the_pager_right()
    {
        Ui.Theme(false);
        var (page, list) = PageSample.ListPage();
        page.Message.Show("The invoice was sent.", MatInfoSeverity.Success);
        var window = Ui.Show(new MatWindow { Width = 1000, Height = 700, Content = page });
        var actions = page.GetVisualDescendants().OfType<MatActionBar>().Single();

        Control[] order = [page.TitleText, page.SubtitleText, page.Message, list.Toolbar, list.Table, actions];
        Assert.All(order, c => Assert.True(c.IsEffectivelyVisible, c.GetType().Name));
        var tops = order.Select(c => Top(c, window)).ToList();
        Assert.Equal(tops.Order(), tops);
        Assert.Equal((32d, 24d), (Left(page.TitleText, window), Top(page.TitleText, window)));
        Assert.Equal(32, Left(actions, window));
        Assert.Equal(1000 - 32, Left(list.Pager, window) + list.Pager.Bounds.Width, 1.0);
        Assert.Equal(Top(actions, window) + (actions.Bounds.Height / 2), Top(list.Pager, window) + (list.Pager.Bounds.Height / 2), 1.0);
        Assert.Equal("The invoice was sent.", page.Message.Text);

        page.ShowTools(false);
        Ui.Settle(window);
        Assert.All(new Control[] { list.Toolbar, actions, list.Pager }, c => Assert.False(c.IsEffectivelyVisible));
        Assert.All(new Control[] { page.TitleText, page.Message, list.Table }, c => Assert.True(c.IsEffectivelyVisible));
        page.ShowTools(true);
        page.Message.Hide();
        page.Subtitle = null;
        Ui.Settle(window);
        Assert.True(list.Toolbar.IsEffectivelyVisible);
        Assert.False(page.Message.HasMessage);
        Assert.False(page.SubtitleText.IsEffectivelyVisible);
        Assert.Equal(16, Top(list.Toolbar, window) - Top(page.TitleText, window) - page.TitleText.Bounds.Height, 0.6); // the line of the message takes no room, nor does its margin
        window.Close();
    }

    [AvaloniaFact]
    public void The_pager_goes_below_the_actions_when_the_window_is_narrow()
    {
        Ui.Theme(false);
        var (page, list) = PageSample.ListPage();
        var window = Ui.Show(new MatWindow { Width = 500, Height = 700, Content = page });
        var actions = page.GetVisualDescendants().OfType<MatActionBar>().Single();
        Assert.True(Top(list.Pager, window) >= Top(actions, window) + actions.Bounds.Height);
        Assert.Equal(window.Bounds.Width - 32, Left(list.Pager, window) + list.Pager.Bounds.Width, 1.0);
        Assert.Single(actions.Children.Select(c => c.Bounds.Y).Distinct()); // the whole line is theirs
        window.Close();
    }

    [AvaloniaFact]
    public void Delete_stands_away_at_the_end_and_the_actions_wrap_in_a_narrow_window()
    {
        Ui.Theme(false);
        Button Of(string text) => new() { Content = text, Width = 100 };
        var (save, back, delete, open) = (Of("Save"), Of("Back"), Of("Delete"), Of("Open"));
        var bar = MatPage.FormActions(save, back, delete, open);
        var window = Ui.Show(new MatWindow { Width = 800, Height = 300, Content = bar });
        Assert.Equal([save, back, open, delete], bar.Children);
        Assert.Equal([0d, 108, 216, 348], bar.Children.Select(c => c.Bounds.X)); // 8 apart, 32 before Delete
        Assert.Equal(delete.Bounds.Right, bar.Children.Max(c => c.Bounds.Right));

        open.IsVisible = false;
        Ui.Settle(window);
        Assert.Equal(240, delete.Bounds.X); // a hidden button leaves no gap
        open.IsVisible = true;

        bar.Width = 330;
        Ui.Settle(window);
        Assert.Equal([0d, 108, 216, 0], bar.Children.Select(c => c.Bounds.X));
        Assert.Equal(save.Bounds.Bottom + 8, delete.Bounds.Y);
        window.Close();

        Assert.Equal(["Save", "Back"], MatPage.FormActions(Of("Save"), Of("Back")).Children.OfType<Button>().Select(b => b.Content));
    }

    [AvaloniaFact]
    public void The_pager_counts_in_the_language_of_the_program_and_asks_for_the_next_page()
    {
        try
        {
            MatText.Language = "de";
            var german = new MatPager();
            german.Show(1, 25, 1204, 50);
            Assert.Equal("Seite 2 von 25", german.PositionText);
            Assert.Equal("51–100 von 1.204", german.RangeText);
            Assert.Equal("Nächste Seite", AutomationProperties.GetName(german.NextButton));
            german.Show(0, 1, 0, 50);
            Assert.Equal("Keine Einträge", german.RangeText);
        }
        finally
        {
            MatText.Language = "en";
        }

        var pager = new MatPager();
        pager.Show(1, 25, 1204, 50);
        Assert.Equal("Page 2 of 25", pager.PositionText);
        Assert.Equal("51–100 of 1,204", pager.RangeText);
        var asked = new List<int>();
        pager.PageChanged += (_, index) => asked.Add(index);
        Click(pager.NextButton);
        Click(pager.PreviousButton);
        Assert.Equal([2, 0], asked);
        Assert.Equal(1, pager.PageIndex); // the program shows the page when it has it

        pager.Show(24, 25, 1204, 50);
        Assert.Equal("1,201–1,204 of 1,204", pager.RangeText);
        Assert.False(IsEnabledInTheTree(pager.NextButton));
        Assert.True(IsEnabledInTheTree(pager.PreviousButton));
        Click(pager.PreviousButton);
        Assert.Equal([2, 0, 23], asked);
        pager.Show(0, 1, 3, 50);
        Assert.False(pager.NextButton.IsVisible);
        Assert.True(pager.IsVisible);
        var quiet = new MatPager(hideWhenSingle: true);
        quiet.Show(0, 1, 3, 50);
        Assert.False(quiet.IsVisible);
        quiet.Show(0, 2, 60, 50);
        Assert.True(quiet.IsVisible);
    }

    [AvaloniaFact]
    public void A_table_chooses_the_preferred_row_keeps_the_chosen_one_and_opens_it_with_enter()
    {
        Ui.Theme(false);
        var (page, list) = PageSample.ListPage();
        var table = list.Table;
        var window = Ui.Show(new MatWindow { Width = 1000, Height = 700, Content = page });
        var rows = PageSample.Invoices.Take(5).ToList();
        var changes = 0;
        table.SelectionChanged += (_, _) => changes++;

        table.SetItems(rows, r => r.Number, preferredKey: rows[2].Number);
        Assert.Same(rows[2], table.SelectedItem);
        Assert.Equal(1, changes);

        // loaded again: other objects, the same entry, so nothing is raised (a form bound to it would lose what was typed)
        var again = rows.Select(r => r with { Subject = r.Subject + ", changed" }).ToList();
        table.SetItems(again, r => r.Number);
        Assert.Same(again[2], table.SelectedItem);
        table.SetItems(again, r => r.Number, preferredKey: "gone");
        Assert.Same(again[2], table.SelectedItem);
        Assert.Equal(1, changes);
        table.SetItems([again[0]], r => r.Number, selectFirst: false);
        Assert.Null(table.SelectedItem);
        Assert.Equal(2, changes);
        table.SetItems([again[1]], r => r.Number, selectFirst: false);
        Assert.Equal(2, changes); // none before, none now

        table.SetItems(again, r => r.Number, preferredKey: again[1].Number);
        Ui.Settle(window);
        var opened = new List<SampleInvoice>();
        table.ItemActivated += (_, invoice) => opened.Add(invoice);
        var row = (ListBoxItem)table.List.ContainerFromIndex(1)!;
        row.Focus(NavigationMethod.Tab);
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
        Assert.Equal([again[1]], opened);
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
        Assert.Equal([again[1], again[2]], opened);

        // a double click opens a row, not the empty room below the rows
        Ui.Settle(window);
        DoubleClick(window, Middle((Control)table.List.ContainerFromIndex(3)!, window));
        Assert.Equal(again[3], opened[^1]);
        Assert.Equal(3, opened.Count);
        DoubleClick(window, new Point(500, Top(table, window) + table.Bounds.Height - 12));
        Assert.Equal(3, opened.Count);
        window.Close();
    }

    [AvaloniaFact]
    public void A_table_without_keys_keeps_the_object_that_was_chosen()
    {
        var rows = PageSample.Invoices.Take(5).ToList();
        var table = new MatTable<SampleInvoice>("Invoices").AddColumn("Number", "*", i => MatTable.TextCell(i.Number));
        table.SetItems(rows);
        table.SelectedItem = rows[3];
        var changes = 0;
        table.SelectionChanged += (_, _) => changes++;
        table.SetItems([.. rows.Skip(1)]);
        Assert.Same(rows[3], table.SelectedItem);
        Assert.Equal(0, changes);
        table.SetItems([.. rows.Take(3)]); // it is gone: the first
        Assert.Same(rows[0], table.SelectedItem);
        Assert.Equal(1, changes);
    }

    [AvaloniaFact]
    public void A_table_has_its_cells_under_the_headings_reads_a_row_as_one_and_says_when_it_is_empty()
    {
        Ui.Theme(false);
        var (page, list) = PageSample.ListPage();
        var window = Ui.Show(new MatWindow { Width = 1000, Height = 700, Content = page });
        var table = list.Table;
        TextBlock Text(string text) => table.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == text);

        Assert.Equal(Left(Text("Invoice"), window), Left(Text("RE-2026-0142"), window), 0.6);
        Assert.Equal(Left(Text("Customer"), window), Left(Text("Studio Nord"), window), 0.6);
        var (heading, amount) = (Text("Amount"), Text("149.50 €"));
        Assert.Equal(Left(heading, window) + heading.Bounds.Width, Left(amount, window) + amount.Bounds.Width, 0.6);
        Assert.Equal("RE-2026-0142, Turntable, set up, Studio Nord, 14 Dec 2026, 149.50 €, Draft", AutomationProperties.GetName((Control)table.List.ContainerFromIndex(0)!));
        Assert.Equal("Invoices", AutomationProperties.GetName(table.List));
        Assert.False(table.IsEmptyTextVisible);

        table.SetItems([]);
        Ui.Settle(window);
        Assert.True(table.IsEmptyTextVisible);
        Assert.True(Text("No invoice matches.").IsEffectivelyVisible);
        Assert.Equal("No entries", new MatTable<SampleInvoice>("Invoices").EmptyText);
        Assert.Throws<ArgumentException>(() => new MatTable<SampleInvoice>("Invoices").AddColumn("Number", "Auto", i => MatTable.TextCell(i.Number)));
        window.Close();
    }

    [AvaloniaFact]
    public void Only_the_rows_that_are_seen_are_made()
    {
        Ui.Theme(false);
        var made = 0;
        var table = new MatTable<string>("Numbers").AddColumn("Number", "*", text =>
        {
            made++;
            return MatTable.TextCell(text);
        });
        table.SetItems([.. Enumerable.Range(0, 5000).Select(i => $"No. {i}")]);
        var window = Ui.Show(new MatWindow { Width = 600, Height = 400, Content = table });
        Assert.InRange(made, 5, 60);
        window.Close();
    }

    [AvaloniaFact]
    public void A_list_joins_search_choices_table_and_pager_and_the_chosen_entry_stays_chosen()
    {
        Ui.Theme(false);
        var (page, list) = PageSample.ListPage();
        var window = Ui.Show(new MatWindow { Width = 1000, Height = 700, Content = page });
        Assert.Equal((9, 41, "Page 1 of 5"), (list.Table.ItemCount, list.Matching.Count, list.Pager.PositionText));
        Assert.Equal("RE-2026-0142", list.ChosenKey);

        Click(list.Pager.NextButton);
        Assert.Equal("RE-2026-0133", list.Table.SelectedItem?.Number);
        Assert.Equal("10–18 of 41", list.Pager.RangeText);

        list.Toolbar.SearchBox.Text = " studio nord ";
        Ui.Settle(window);
        Assert.All(list.Matching, i => Assert.Equal("Studio Nord", i.Customer));
        Assert.Equal("Page 1 of 2", list.Pager.PositionText);
        list.Table.SelectedItem = list.Matching[3];
        Assert.Equal(list.Matching[3].Number, list.ChosenKey);
        list.Refresh(); // the data changed
        Assert.Equal(list.Matching[3].Number, list.Table.SelectedItem?.Number);

        list.Toolbar.Children.OfType<ComboBox>().First().SelectedIndex = 1;
        Assert.Single(list.Matching);
        Assert.False(list.Pager.IsVisible);
        list.Toolbar.SearchBox.Text = "nobody";
        Ui.Settle(window);
        Assert.True(list.Table.IsEmptyTextVisible);
        Assert.Null(list.Table.SelectedItem);
        Assert.All(list.Toolbar.Children, c => Assert.Equal(34, c.Bounds.Height, 0.5));
        window.Close();
    }

    [AvaloniaFact]
    public void A_pill_and_a_message_say_their_state_in_words_and_with_an_icon()
    {
        Ui.Theme(false);
        var pill = new MatStatePill("Paid", "check-circle", MatTone.Success);
        pill.Show("3 days overdue", "alert", MatTone.Danger);
        Assert.Equal(("3 days overdue", MatTone.Danger), (pill.Text, pill.Tone));
        Assert.Equal("alert", pill.GetVisualDescendants().Concat(((Panel)pill.Child!).Children).OfType<MatIcon>().First().Icon);

        var icons = Enum.GetValues<MatInfoSeverity>().Select(severity =>
        {
            var bar = new MatInfoBar();
            Assert.False(bar.HasMessage);
            bar.Show("A message", severity);
            Assert.True(bar.HasMessage);
            return ((Panel)bar.Child!).Children.OfType<MatIcon>().Single().Icon;
        }).ToList();
        Assert.Equal(4, icons.Distinct().Count());

        // every tone has its three colours, in both modes
        foreach (var dark in new[] { false, true })
        {
            Ui.Theme(dark);
            Assert.All(Enum.GetValues<MatTone>().SelectMany(t => new[] { MatTones.Background(t), MatTones.Text(t), MatTones.Strong(t) }), key =>
                Assert.True(Application.Current!.TryGetResource(key, Application.Current.ActualThemeVariant, out _), key));
        }

        Ui.Theme(false);
    }

    [AvaloniaFact]
    public void A_start_page_of_tiles_a_spinner_and_an_empty_state_is_drawn_without_a_warning()
    {
        Ui.Theme(false);
        AvaloniaLog.Instance.Clear();
        var page = PageSample.TodayPage();
        var window = Ui.Show(new MatWindow { Width = 1000, Height = 760, Content = page });
        var tile = page.GetVisualDescendants().OfType<MatStatTile>().First();
        Assert.Equal(("Open", "12,480.00 €"), (tile.Label, tile.Value));
        Assert.Equal("Nothing to do", page.GetVisualDescendants().OfType<MatEmptyState>().Single().Title);
        Assert.Equal(new Size(16, 16), page.GetVisualDescendants().OfType<MatSpinner>().Single().Bounds.Size);
        window.Close();
        Assert.Empty(AvaloniaLog.Instance.Lines);
    }

    [AvaloniaFact]
    public void A_refresh_goes_to_the_page_of_the_chosen_entry_and_never_chooses_another_while_it_is_there()
    {
        Ui.Theme(false);
        var entries = Enumerable.Range(1, 12).Select(i => $"No. {i:00}").ToList();
        var list = new MatEntryList<string>(null, "Numbers", () => entries, (entry, search) => MatTable.Has(entry, search), entry => entry, pageSize: 5);
        list.Table.AddColumn("Number", "*", entry => MatTable.TextCell(entry));
        list.Refresh();
        list.Table.SelectedItem = "No. 05"; // the last row of page 1

        entries.Insert(0, "No. 00"); // a sync brings one on top
        list.Refresh();
        Assert.Equal((1, "No. 05", "No. 05"), (list.Pager.PageIndex, list.ChosenKey, list.Table.SelectedItem));

        entries.Add("No. 13"); // the page made an entry that stands further down
        list.ChosenKey = "No. 13";
        list.Refresh();
        Assert.Equal((2, "No. 13", "No. 13"), (list.Pager.PageIndex, list.ChosenKey, list.Table.SelectedItem));

        // the pager and the search go where the person says
        Click(list.Pager.PreviousButton);
        Assert.Equal((1, "No. 05"), (list.Pager.PageIndex, list.ChosenKey));
        list.Toolbar.SearchBox.Text = "1";
        Dispatcher.UIThread.RunJobs();
        list.Table.SelectedItem = "No. 13";
        list.Toolbar.SearchBox.Text = string.Empty;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((0, "No. 00"), (list.Pager.PageIndex, list.ChosenKey));

        // the entry that is chosen is gone: the first one of the page is shown; and one that comes back does not turn the page the person turned meanwhile
        list.Table.SelectedItem = "No. 02";
        entries.Remove("No. 02");
        list.Refresh();
        Assert.Equal((0, "No. 00", "No. 00"), (list.Pager.PageIndex, list.ChosenKey, list.Table.SelectedItem));
        Click(list.Pager.NextButton);
        entries.Insert(2, "No. 02");
        list.Refresh();
        Assert.Equal((1, "No. 06"), (list.Pager.PageIndex, list.Table.SelectedItem));
    }

    [AvaloniaFact]
    public void The_chosen_key_is_the_one_of_the_row_chosen_on_screen_also_while_the_selection_changes()
    {
        Ui.Theme(false);
        var entries = Enumerable.Range(1, 12).Select(i => $"No. {i:00}").ToList();
        var list = Numbers(entries, pageSize: 5);
        var heard = new List<(object? Key, string? Row)>();
        list.Table.SelectionChanged += (_, _) => heard.Add((list.ChosenKey, list.Table.SelectedItem));
        void IsChosen(string expected)
        {
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((expected, expected), (list.ChosenKey, list.Table.SelectedItem));
            Assert.Equal([(expected, expected)], heard);
            heard.Clear();
        }

        list.Refresh();
        IsChosen("No. 01");
        Click(list.Pager.NextButton);
        IsChosen("No. 06");
        list.Toolbar.SearchBox.Text = "3";
        IsChosen("No. 03");

        // deleted, or paid while the list loads only the open ones: Delete and Edit act on the row that is tinted now
        list.Toolbar.SearchBox.Text = string.Empty;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("No. 03", list.ChosenKey);
        entries.Remove("No. 03");
        list.Refresh();
        IsChosen("No. 01");

        // that row moves to another page: the list follows it; and the entry that was wanted is chosen when it is back
        entries.InsertRange(0, ["A", "B", "C", "D", "E"]);
        list.Refresh();
        Assert.Equal((1, "No. 01"), (list.Pager.PageIndex, list.ChosenKey));
        Assert.Empty(heard);
        entries.Add("No. 03");
        list.Refresh();
        IsChosen("No. 03");
        Assert.Equal(3, list.Pager.PageIndex);

        // an entry the page made: it is the chosen one when its row is, after the refresh
        entries.Insert(0, "New");
        list.ChosenKey = "New";
        Assert.Equal("No. 03", list.ChosenKey);
        list.Refresh();
        IsChosen("New");
    }

    [AvaloniaFact]
    public void A_refresh_leaves_the_list_where_the_person_scrolled_it_and_goes_only_to_another_entry()
    {
        Ui.Theme(false);
        var entries = Enumerable.Range(1, 60).Select(i => $"No. {i:00}").ToList();
        var list = Numbers(entries, pageSize: 100);
        list.Refresh();
        var window = Ui.Show(new MatWindow { Width = 600, Height = 400, Content = list.Table });
        var scroll = Assert.IsType<ScrollViewer>(list.Table.List.Scroll);
        void Refresh()
        {
            list.Refresh();
            Ui.Settle(window);
        }

        foreach (var hasFocus in new[] { false, true })
        {
            if (hasFocus)
            {
                scroll.Offset = default;
                Ui.Settle(window);
                list.Table.List.ContainerFromIndex(list.Table.List.SelectedIndex)!.Focus(NavigationMethod.Tab);
            }

            scroll.Offset = new Vector(0, 900);
            Ui.Settle(window);
            var place = scroll.Offset;
            Assert.Equal(900, place.Y);
            Refresh();
            Assert.Equal(place, scroll.Offset);
            entries.Insert(0, $"New {hasFocus}"); // the chosen row has another place now
            Refresh();
            Assert.Equal(place, scroll.Offset);
            Assert.Equal("No. 01", list.ChosenKey);
            Assert.Equal(hasFocus, list.Table.List.IsKeyboardFocusWithin);
        }

        // the focus is on the chosen row still: Down goes to the next one
        Assert.Equal("No. 01", Assert.IsType<ListBoxItem>(Focused(window)).Content);
        Press(window, Key.Down);
        Assert.Equal("No. 02", list.ChosenKey);
        Assert.True(scroll.Offset.Y < 200);

        // a chosen row that is seen stays seen, whatever comes above it; and an entry that was just made is shown
        entries.InsertRange(0, Enumerable.Range(1, 30).Select(i => $"Top {i:00}"));
        Refresh();
        Assert.True(IsSeen());
        entries.Add("Last");
        list.ChosenKey = "Last";
        Refresh();
        Assert.True(IsSeen());

        // the same without the focus, and with the place in the list that the entry before it had
        window.FocusManager!.ClearFocus();
        list.Table.SelectedItem = entries[0];
        Ui.Settle(window);
        Assert.True(IsSeen());
        scroll.Offset = new Vector(0, 900);
        Ui.Settle(window);
        entries.Insert(0, "First");
        list.ChosenKey = "First";
        Refresh();
        Assert.True(IsSeen());
        window.Close();

        bool IsSeen()
        {
            var row = list.Table.List.ContainerFromIndex(list.Table.List.SelectedIndex); // null: too far away to be made
            return row?.TranslatePoint(default, scroll) is { } top && top.Y > -0.5 && top.Y + row.Bounds.Height < scroll.Viewport.Height + 0.5;
        }
    }

    [AvaloniaFact]
    public void The_focus_is_on_the_chosen_row_when_the_person_comes_back_to_a_list_that_was_loaded_again()
    {
        Ui.Theme(false);
        var (page, list) = PageSample.ListPage();
        var window = Ui.Show(new MatWindow { Width = 1000, Height = 700, Content = page });
        var opened = new List<string>();
        list.Table.ItemActivated += (_, invoice) => opened.Add(invoice.Number);
        list.Table.List.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab);

        // a second window of the program: a form that saves, whose fields keep the focus
        Ui.Leave(window);
        var box = new TextBox();
        var other = Ui.Show(new MatWindow { Width = 400, Height = 200, Content = box });
        box.Focus();
        list.Refresh();
        list.Refresh();
        Ui.Settle(window);
        Assert.Same(box, Focused(window));

        Ui.Return(window);
        var row = Assert.IsType<ListBoxItem>(Focused(window));
        Assert.Same(list.Table.SelectedItem, row.Content);
        Assert.Contains(":focus-visible", row.Classes);
        Press(window, Key.Enter);
        Assert.Equal(["RE-2026-0142"], opened);
        Press(window, Key.Down);
        Assert.Equal("RE-2026-0141", list.ChosenKey);
        other.Close();

        // another program, and the person had scrolled away: the list stays there
        window.Height = 400;
        Ui.Return(window);
        list.Table.List.ContainerFromIndex(1)!.Focus();
        var scroll = list.Table.List.Scroll!;
        scroll.Offset = new Vector(0, 120);
        Ui.Settle(window);
        var place = scroll.Offset;
        Assert.True(place.Y > 60);
        Ui.Leave(window);
        list.Refresh();
        Ui.Settle(window);
        Ui.Return(window);
        Assert.Equal(place, scroll.Offset);
        Assert.Same(list.Table.SelectedItem, Assert.IsType<ListBoxItem>(Focused(window)).Content);

        // the focus was elsewhere, or the program put it there meanwhile: it stays
        list.Toolbar.SearchBox.Focus();
        Ui.Leave(window);
        list.Refresh();
        Ui.Return(window);
        Assert.True(list.Toolbar.SearchBox.IsKeyboardFocusWithin);
        list.Table.FocusChosen();
        Ui.Leave(window);
        list.Toolbar.SearchBox.Focus();
        list.Refresh();
        Ui.Return(window);
        Assert.True(list.Toolbar.SearchBox.IsKeyboardFocusWithin);
        window.Close();
    }

    [AvaloniaFact]
    public void The_focus_of_a_pager_that_went_while_the_person_was_away_is_on_the_chosen_row()
    {
        Ui.Theme(false);
        var entries = Enumerable.Range(1, 8).Select(i => $"No. {i}").ToList();
        var list = Numbers(entries, pageSize: 5);
        var page = new MatPage("Numbers") { Body = list.Table };
        page.SetFooter(null, list.Pager);
        list.Refresh();
        var window = Ui.Show(new MatWindow { Width = 600, Height = 400, Content = page });
        list.Pager.NextButton.Focus(NavigationMethod.Tab);

        Ui.Leave(window);
        list.Refresh();
        Ui.Return(window);
        Assert.Same(list.Pager.NextButton, Focused(window)); // it is still there

        Ui.Leave(window);
        entries.RemoveRange(3, 5);
        list.Refresh();
        Ui.Settle(window);
        Ui.Return(window);
        Assert.False(list.Pager.IsVisible);
        Assert.Same(list.Table.List.ContainerFromIndex(0), Focused(window));
        window.Close();
    }

    [AvaloniaFact]
    public void A_button_of_the_pager_keeps_the_focus_on_the_last_page_and_hands_it_to_the_row_when_there_is_one_page_left()
    {
        Ui.Theme(false);
        var entries = Enumerable.Range(1, 8).Select(i => $"No. {i}").ToList();
        var list = new MatEntryList<string>(null, "Numbers", () => entries, (entry, search) => MatTable.Has(entry, search), entry => entry, pageSize: 5);
        list.Table.AddColumn("Number", "*", entry => MatTable.TextCell(entry));
        var page = new MatPage("Numbers") { Body = list.Table };
        page.SetFooter(null, list.Pager);
        list.Refresh();
        var window = Ui.Show(new MatWindow { Width = 600, Height = 400, Content = page });
        var next = list.Pager.NextButton;
        Assert.False(IsEnabledInTheTree(list.Pager.PreviousButton));

        next.Focus(NavigationMethod.Tab);
        Press(window, Key.Enter);
        Assert.Equal("Page 2 of 2", list.Pager.PositionText);
        Assert.Same(next, Focused(window));
        Assert.False(IsEnabledInTheTree(next)); // read as disabled, and drawn like it
        Assert.Equal(0.5, next.Opacity);
        Press(window, Key.Enter);
        Assert.Equal("Page 2 of 2", list.Pager.PositionText);
        Press(window, Key.Tab, RawInputModifiers.Shift);
        Assert.Same(list.Pager.PreviousButton, Focused(window));

        entries.RemoveRange(3, 5); // three are left: the pager goes
        list.Refresh();
        Ui.Settle(window);
        Assert.False(list.Pager.IsVisible);
        Assert.Same(list.Table.List.ContainerFromIndex(0), Focused(window));
        window.Close();
    }

    [AvaloniaFact]
    public void A_table_that_is_loaded_again_keeps_the_focus_on_the_chosen_row_and_takes_it_from_nobody()
    {
        Ui.Theme(false);
        var (page, list) = PageSample.ListPage();
        var window = Ui.Show(new MatWindow { Width = 1000, Height = 700, Content = page });
        list.Table.List.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab);
        list.Refresh();
        Ui.Settle(window);
        Assert.Same(list.Table.List.ContainerFromIndex(0), Focused(window));
        Assert.Contains(":focus-visible", list.Table.List.ContainerFromIndex(0)!.Classes); // the ring stays

        Press(window, Key.Down);
        Assert.Equal("RE-2026-0141", list.Table.SelectedItem?.Number);
        list.Refresh();
        Ui.Settle(window);
        Assert.Equal("RE-2026-0141", Assert.IsType<SampleInvoice>(Assert.IsType<ListBoxItem>(Focused(window)).Content).Number);
        Press(window, Key.Down);
        Assert.Equal("RE-2026-0140", list.Table.SelectedItem?.Number);

        // no rows: the list itself has the focus, until there are rows again
        list.Table.SetItems([]);
        Ui.Settle(window);
        Assert.Same(list.Table.List, Focused(window));
        list.Refresh();
        Ui.Settle(window);
        Assert.IsType<ListBoxItem>(Focused(window));
        Assert.False(list.Table.List.Focusable); // Tab stops at a row, not at the list

        // a click put the focus there: no ring appears
        window.MouseDown(Middle(list.Table.List.ContainerFromIndex(2)!, window), MouseButton.Left);
        window.MouseUp(Middle(list.Table.List.ContainerFromIndex(2)!, window), MouseButton.Left);
        list.Refresh();
        Ui.Settle(window);
        Assert.Same(list.Table.List.ContainerFromIndex(2), Focused(window));
        Assert.DoesNotContain(":focus-visible", list.Table.List.ContainerFromIndex(2)!.Classes);

        // the focus is in the search: it stays there
        list.Toolbar.SearchBox.Focus();
        list.Refresh();
        Ui.Settle(window);
        Assert.True(list.Toolbar.SearchBox.IsKeyboardFocusWithin);
        window.Close();
    }

    [AvaloniaFact]
    public void A_table_shows_the_changes_of_a_list_that_the_program_gives_again()
    {
        Ui.Theme(false);
        var entries = new List<string> { "No. 1" };
        var table = new MatTable<string>("Numbers").AddColumn("Number", "*", entry => MatTable.TextCell(entry));
        var window = Ui.Show(new MatWindow { Width = 600, Height = 400, Content = table });
        IEnumerable<string?> Drawn() => table.List.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text);
        table.SetItems(entries);
        entries.Add("No. 2");
        table.SetItems(entries);
        Ui.Settle(window);
        Assert.Equal(["No. 1", "No. 2"], Drawn().Order());

        entries.Clear();
        table.SetItems(entries);
        Ui.Settle(window);
        Assert.Empty(Drawn());
        Assert.True(table.IsEmptyTextVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void A_cell_that_is_cut_has_its_whole_text_as_its_tooltip_however_short_it_is()
    {
        Ui.Theme(false);
        var name = "Studio Nord, Hamburg";
        var table = new MatTable<string>("Customers").AddColumn("Name", "*", entry => MatTable.TextCell(entry)).AddColumn("Town", "3*", _ => MatTable.TextCell("Hamburg"));
        table.SetItems([name]);
        var window = Ui.Show(new MatWindow { Width = 340, Height = 300, Content = table });
        object? Tip()
        {
            Ui.Settle(window);
            var cell = table.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == name);
            window.MouseMove(new Point(2, 290));
            window.MouseMove(cell.TranslatePoint(new Point(4, cell.Bounds.Height / 2), window)!.Value);
            return ToolTip.GetTip(cell);
        }

        Assert.Equal(name, Tip());
        window.Width = 1000;
        Assert.Null(Tip()); // it can be read in the row
        window.Close();
    }

    [AvaloniaFact]
    public void A_list_that_has_not_been_loaded_yet_does_not_say_that_it_is_empty()
    {
        Ui.Theme(false);
        var table = new MatTable<string>("Numbers").AddColumn("Number", "*", entry => MatTable.TextCell(entry));
        var pager = new MatPager();
        var window = Ui.Show(new MatWindow { Width = 600, Height = 400, Content = new DockPanel { Children = { pager.Docked(Dock.Bottom), table } } });
        bool SaysEmpty() => window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.IsEffectivelyVisible && t.Text == "No entries");
        Assert.False(SaysEmpty());
        Assert.False(table.IsEmptyTextVisible);
        Assert.Empty(pager.RangeText);

        table.SetItems([]);
        Ui.Settle(window);
        Assert.True(SaysEmpty());
        pager.Show(0, 1, 0, 50);
        Assert.Equal("No entries", pager.RangeText);
        window.Close();
    }

    [AvaloniaFact]
    public void A_filter_or_a_search_before_the_first_refresh_waits_for_it()
    {
        Ui.Theme(false);
        var loads = 0;
        List<string> entries = [];
        var list = new MatEntryList<string>(null, "Numbers", () =>
        {
            loads++;
            return entries;
        }, (entry, search) => MatTable.Has(entry, search), entry => entry);
        list.Table.AddColumn("Number", "*", entry => MatTable.TextCell(entry));
        var halves = list.Toolbar.AddChoice("Half", ["All", "Even"]);
        list.Arrange = all => halves.SelectedIndex == 1 ? all.Where((_, index) => index % 2 == 1) : all;
        var page = new MatPage("Numbers") { Body = list.Table };
        page.SetToolbar(list.Toolbar);
        page.SetFooter(null, list.Pager);
        var window = Ui.Show(new MatWindow { Width = 600, Height = 400, Content = page });

        halves.SelectedIndex = 1; // the choice of the last start
        list.Toolbar.SearchBox.Text = "No"; // typed while the request runs
        Ui.Settle(window);
        Assert.False(list.Table.IsEmptyTextVisible);
        Assert.Empty(list.Pager.RangeText);
        Assert.Equal(0, loads);

        entries.AddRange(["No. 1", "No. 2", "No. 3", "Two"]);
        list.Refresh();
        Assert.Equal(["No. 2"], list.Matching);
        list.Toolbar.SearchBox.Text = "nobody";
        Ui.Settle(window);
        Assert.True(list.Table.IsEmptyTextVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void A_message_that_is_taken_away_leaves_no_strip_where_the_bar_is_stretched()
    {
        Ui.Theme(false);
        var bar = new MatInfoBar();
        var window = Ui.Show(new MatWindow { Width = 600, Height = 200, Content = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top, Children = { bar, new Button { Content = "Again" }.Cell(0, 1) } } });
        Assert.Null(bar.Background);
        bar.Show("Could not save.", MatInfoSeverity.Error);
        Ui.Settle(window);
        var tint = bar.Background;
        Assert.NotNull(tint);

        bar.Hide();
        Ui.Settle(window);
        Assert.True(bar.Bounds.Height > 20); // as high as the button beside it
        Assert.Null(bar.Background);
        Ui.Theme(true);
        Assert.Null(bar.Background); // the other colours do not bring it back
        Ui.Theme(false);
        bar.Show("Could not save.", MatInfoSeverity.Error);
        Assert.Equal(tint, bar.Background);
        window.Close();
    }

    /// <summary>What Avalonia does on Windows is played here: it raises LiveRegionChanged for a new name of a node that a reader found in the tree before and that is live (a real screen reader is not used).</summary>
    [AvaloniaFact]
    public void A_message_is_a_change_of_a_live_region_that_was_in_the_tree_before_it_and_is_one_again_after_hide()
    {
        Ui.Theme(false);
        var (page, _) = PageSample.ListPage();
        var window = Ui.Show(new MatWindow { Width = 1000, Height = 700, Content = page });
        var heard = new List<(string Name, AutomationLiveSetting Live)>();
        foreach (var peer in Tree(ControlAutomationPeer.CreatePeerForElement(window)))
        {
            peer.PropertyChanged += (_, e) =>
            {
                if (e.Property == AutomationElementIdentifiers.NameProperty && peer.GetLiveSetting() != AutomationLiveSetting.Off && peer.GetName().Length > 0)
                {
                    heard.Add((peer.GetName(), peer.GetLiveSetting()));
                }
            };
        }

        page.Message.Show("Could not save.", MatInfoSeverity.Error);
        Assert.Equal([("Could not save.", AutomationLiveSetting.Assertive)], heard);
        Ui.Settle(window);
        Assert.True(page.Message.Bounds.Height > 30);

        page.Message.Hide();
        Assert.Null(page.Message.Text);
        Ui.Settle(window);
        Assert.Equal(0, page.Message.Bounds.Height);
        Assert.DoesNotContain(page.Message.GetVisualDescendants().OfType<Control>(), c => c.Focusable); // no stop of the Tab key on a line that is not there
        page.Message.Show("Could not save.", MatInfoSeverity.Error);
        Assert.Equal(2, heard.Count);
        page.Message.Show("Saved.", MatInfoSeverity.Success);
        Assert.Equal(("Saved.", AutomationLiveSetting.Polite), heard[^1]);
        window.Close();
    }

    /// <summary>A list of texts that are their own keys.</summary>
    private static MatEntryList<string> Numbers(IReadOnlyList<string> entries, int pageSize)
    {
        var list = new MatEntryList<string>(null, "Numbers", () => entries, (entry, search) => MatTable.Has(entry, search), entry => entry, pageSize);
        list.Table.AddColumn("Number", "*", entry => MatTable.TextCell(entry));
        return list;
    }

    private static IEnumerable<AutomationPeer> Tree(AutomationPeer peer) => peer.GetChildren().SelectMany(Tree).Prepend(peer);

    /// <summary>What a screen reader is told about a button.</summary>
    private static bool IsEnabledInTheTree(Button button) => ControlAutomationPeer.CreatePeerForElement(button).IsEnabled();

    private static object? Focused(Window window) => window.FocusManager?.GetFocusedElement();

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        window.KeyRelease(key, modifiers, PhysicalKey.None, null);
        Ui.Settle(window);
    }

    private static void Click(Button button) => button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

    private static void DoubleClick(Window window, Point at)
    {
        for (var i = 0; i < 2; i++)
        {
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
        }

        Ui.Settle(window);
    }

    private static Point Middle(Control control, Window window) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    private static double Left(Control control, Window window) => control.TranslatePoint(default, window)!.Value.X;

    private static double Top(Control control, Window window) => control.TranslatePoint(default, window)!.Value.Y;
}
