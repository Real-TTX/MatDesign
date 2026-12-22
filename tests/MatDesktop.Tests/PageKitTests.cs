using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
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
        Assert.False(page.Message.IsEffectivelyVisible);
        Assert.False(page.SubtitleText.IsEffectivelyVisible);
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
        Assert.False(pager.NextButton.IsEnabled);
        Assert.True(pager.PreviousButton.IsEnabled);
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

        // loaded again: other objects, the same entry
        var again = rows.Select(r => r with { }).ToList();
        table.SetItems(again, r => r.Number);
        Assert.Same(again[2], table.SelectedItem);
        Assert.Equal(2, changes);
        table.SetItems(again, r => r.Number, preferredKey: "gone");
        Assert.Same(again[2], table.SelectedItem);
        Assert.Equal(2, changes); // nothing changed, nothing is raised
        table.SetItems([again[0]], r => r.Number, selectFirst: false);
        Assert.Null(table.SelectedItem);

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
            Assert.False(bar.IsVisible);
            bar.Show("A message", severity);
            Assert.True(bar.IsVisible);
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
