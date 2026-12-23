using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media.Imaging;

namespace MatDesktop.Tests;

/// <summary>An invoice of the sample program: everything a row shows, already written as the program would write it.</summary>
internal sealed record SampleInvoice(string Number, string Subject, string Customer, string Date, string Amount, string State, string Icon, MatTone Tone);

/// <summary>
/// The sample program of the pages and the menu with groups ("Example" on ANNA-PC, made up): a list of invoices, a form of a customer, and the menu as data. The tests and the pictures
/// (<see cref="GalleryTests"/>) use it.
/// </summary>
internal static class PageSample
{
    public const string App = "Example";

    private static readonly (string Subject, string Customer)[] Work =
    [
        ("Turntable, set up", "Studio Nord"),
        ("Loudspeakers, pair", "Anna Berger"),
        ("Yearly service", "Café Linde"),
        ("Cables and plugs", "Studio Nord"),
        ("Amplifier, repair", "Jonas Weber"),
        ("Hall, sound check", "Theatre Hafen"),
        ("Headphones, 12 pieces", "School of Music"),
    ];

    /// <summary>41 invoices, the newest first: a draft, two sent, one overdue, the others paid.</summary>
    public static IReadOnlyList<SampleInvoice> Invoices { get; } = [.. Enumerable.Range(0, 41).Select(i =>
    {
        var (subject, customer) = Work[i % Work.Length];
        var (state, icon, tone) = i switch
        {
            0 => ("Draft", "edit", MatTone.Muted),
            1 or 3 => ("Sent", "mail", MatTone.Info),
            2 => ("3 days overdue", "alert", MatTone.Danger),
            _ => ("Paid", "check-circle", MatTone.Success),
        };
        var date = new DateOnly(2026, 12, 14).AddDays(-3 * i);
        return new SampleInvoice($"RE-2026-{142 - i:0000}", subject, customer, date.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture), (149.5m + (i * 87.35m % 2400)).ToString("N2", System.Globalization.CultureInfo.InvariantCulture) + " €", state, icon, tone);
    })];

    /// <summary>The menu of the sample: entries above the first group, three groups with counts, two entries below the line.</summary>
    public static MatNavModel Menu(int overdue = 3) => new(
    [
        new MatNavSection(null, [new MatNavEntry("today", "home", "Today", "Ctrl+1"), new MatNavEntry("tasks", "check-square", "Tasks", "Ctrl+2", Badge: 5)]),
        new MatNavSection("Sales", [
            new MatNavEntry("customers", "users", "Customers"),
            new MatNavEntry("quotes", "file", "Quotes", Badge: 2, BadgeTone: MatTone.Warning) { BadgeName = "2 waiting for an answer" },
            new MatNavEntry("invoices", "file-text", "Invoices", "Ctrl+3", Badge: overdue, BadgeTone: MatTone.Danger) { BadgeName = $"{overdue} overdue" },
        ]),
        new MatNavSection("Stock", [new MatNavEntry("items", "tag", "Items"), new MatNavEntry("stock", "box", "Stock")]),
        new MatNavSection("Finance", [new MatNavEntry("payments", "currency", "Payments", Badge: 1204), new MatNavEntry("reports", "bar-chart", "Reports")]),
    ])
    {
        Bottom = [new MatNavEntry("connections", "plug", "Connections"), new MatNavEntry("settings", "settings", "Settings", "Ctrl+,")],
    };

    /// <summary>The list page and its list.</summary>
    public static (MatPage Page, MatEntryList<SampleInvoice> List) ListPage(int pageSize = 9)
    {
        var list = new MatEntryList<SampleInvoice>(
            "Search invoices",
            "Invoices",
            () => Invoices,
            (invoice, search) => MatTable.Has(invoice.Number, search) || MatTable.Has(invoice.Subject, search) || MatTable.Has(invoice.Customer, search),
            invoice => invoice.Number,
            pageSize);
        var states = list.Toolbar.AddChoice("State", ["All states", "Draft", "Sent", "3 days overdue", "Paid"]);
        list.Toolbar.AddChoice("Order", ["Newest first", "Customer", "Amount"]);
        list.Arrange = entries => states.SelectedIndex > 0 ? entries.Where(invoice => invoice.State == (string)states.SelectedItem!) : entries;
        list.Table
            .AddColumn("Invoice", "3*", invoice => MatTable.TwoLineCell(invoice.Number, invoice.Subject))
            .AddColumn("Customer", "2*", invoice => MatTable.TextCell(invoice.Customer, isStrong: true))
            .AddColumn("Date", "100", invoice => MatTable.TextCell(invoice.Date, "Mat.TextMuted"))
            .AddColumn("Amount", "100", invoice => MatTable.NumberCell(invoice.Amount, isStrong: true), alignRight: true)
            .AddColumn("State", "150", invoice => new MatStatePill(invoice.State, invoice.Icon, invoice.Tone));
        list.Table.EmptyText = "No invoice matches.";

        var actions = new MatActionBar
        {
            Children =
            {
                new Button { Content = new MatIconLabel("plus", "New invoice") }.Themed("MatButton.Primary"),
                new Button { Content = new MatIconLabel("edit", "Edit") },
            },
        };
        var delete = new Button { Content = new MatIconLabel("trash", "Delete") }.Themed("MatButton.Danger");
        MatActionBar.SetSeparated(delete, true);
        actions.Children.Add(delete);

        var page = new MatPage("Invoices", "What you have billed this year.") { Body = list.Table };
        page.SetToolbar(list.Toolbar);
        page.SetFooter(actions, list.Pager);
        list.Refresh();
        return (page, list);
    }

    /// <summary>The list page with the details of the chosen invoice beside it.</summary>
    public static (MatMasterDetail Split, MatEntryList<SampleInvoice> List, MatDetailPane Pane) MasterDetailPage()
    {
        var (page, list) = ListPage();
        var pane = new MatDetailPane { Kind = "Invoice" };
        list.Table.SelectionChanged += (_, _) => Fill(list.Table.SelectedItem);
        Fill(list.Table.SelectedItem);
        var split = new MatMasterDetail { Master = page, Detail = pane };
        var details = new Button { Content = new MatIconLabel("sidebar", "Details") { IsIconMirrored = true } };
        details.Click += (_, _) => split.IsDetailOpen = !split.IsDetailOpen;
        details[!Visual.IsVisibleProperty] = split[!MatMasterDetail.IsDetailAvailableProperty];
        page.AddHeaderButton(details);
        return (split, list, pane);

        void Fill(SampleInvoice? invoice)
        {
            pane.ClearSections();
            if (invoice is null)
            {
                pane.Title = "None chosen";
                return;
            }

            pane.Title = invoice.Number;
            pane.AddSection(null, new MatStatePill(invoice.State, invoice.Icon, invoice.Tone))
                .AddSection(null, new MatFacts { LabelWidth = 120, Facts = [new("Customer", invoice.Customer), new("Subject", invoice.Subject), new("Date", invoice.Date), new("Payment", "14 days"), new("Amount", invoice.Amount)] })
                .AddSection("Lines", Lines(("2 × Turntable, set up", "98.00 €"), ("1 × Cable, 3 m", "14.50 €"), ("1 × Way to the customer", "37.00 €")))
                .AddSection("What happened", new MatFacts { LabelWidth = 120, Facts = [new("14 Dec 2026", "Written by Anna"), new("12 Dec 2026", "Quote AN-2026-0061 accepted")] });
        }

        static StackPanel Lines(params (string Text, string Amount)[] lines)
        {
            var panel = new StackPanel();
            foreach (var (text, amount) in lines)
            {
                var number = MatTable.NumberCell(amount);
                Grid.SetColumn(number, 1);
                panel.Children.Add(new Border
                {
                    BorderThickness = new Thickness(0, panel.Children.Count == 0 ? 0 : 1, 0, 0),
                    Padding = new Thickness(0, 9),
                    Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { new TextBlock { Text = text }, number } },
                }.Use(Border.BorderBrushProperty, "Mat.Border"));
            }

            return panel;
        }
    }

    /// <summary>The form page and its fields: two tabs, an error at a field.</summary>
    public static (MatPage Page, MatFormFields Fields, TabControl Tabs) FormPage()
    {
        var fields = new MatFormFields();
        var general = new TabItem { Header = "General" };
        var delivery = new TabItem { Header = "Delivery" };
        general.Content = new StackPanel
        {
            Children =
            {
                fields.Add("Name", "Name", new TextBox { Text = "Studio Nord" }, tab: general),
                MatFormFields.Pair(
                    fields.Add("Email", "E-mail", new TextBox { Text = "office@studio-nord" }, tab: general),
                    fields.Add("Phone", "Phone", new TextBox { Text = "+49 40 5550 0142" }, tab: general)),
                fields.Add("VatId", "VAT number", new TextBox { Text = "DE123456789" }, "Only for a company.", general),
                MatFormFields.Section("Invoices"),
                MatFormFields.SwitchRow("Send by e-mail", "The invoice goes out as a PDF.", new ToggleSwitch { IsChecked = true }),
                MatFormFields.Row("Language", "Of the invoice, not of the program.", new ComboBox { ItemsSource = new[] { "German", "English" }, SelectedIndex = 0, MinWidth = 140 }, isLast: true),
            },
        };
        delivery.Content = new StackPanel { Children = { fields.Add("Street", "Street", new TextBox { Text = "Hafenweg 4" }, tab: delivery) } };
        var tabs = new TabControl { ItemsSource = new[] { general, delivery } };

        var page = new MatPage("Studio Nord", "Customer since 2019") { Body = MatPage.FormBody(tabs) };
        page.SetFooter(MatPage.FormActions(
            new Button { Content = new MatIconLabel("save", "Save") }.Themed("MatButton.Primary"),
            new Button { Content = new MatIconLabel("back", "Back") },
            new Button { Content = new MatIconLabel("trash", "Delete") }.Themed("MatButton.Danger"),
            new Button { Content = new MatIconLabel("external", "Open in the browser") }));
        return (page, fields, tabs);
    }

    /// <summary>A page of the tiles, the message and the empty state.</summary>
    public static MatPage TodayPage()
    {
        var open = new MatStatTile("file-text", "Open");
        open.Show("12,480.00 €", "9 invoices");
        var overdue = new MatStatTile("alert", "Overdue", MatTone.Danger);
        overdue.Show("1,204.50 €", "3 invoices");
        var paid = new MatStatTile("check-circle", "Paid in December", MatTone.Success);
        paid.Show("8,310.20 €", "14 invoices");
        var tiles = new Grid { ColumnDefinitions = new ColumnDefinitions("*,16,*,16,*"), Children = { open, overdue, paid } };
        Grid.SetColumn(overdue, 2);
        Grid.SetColumn(paid, 4);
        var working = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 16, 0, 0), Children = { new MatSpinner { VerticalAlignment = VerticalAlignment.Center }, new TextBlock { Text = "Reading the bank account …" } } };
        var empty = new MatEmptyState("check-square", "Nothing to do", "New tasks appear here.", new Button { Content = new MatIconLabel("plus", "New task") }.Themed("MatButton.Primary"));
        var page = new MatPage("Today", "Monday, 14 December") { Body = new DockPanel { Children = { Docked(tiles), Docked(working), empty } } };
        page.Message.Show("The bank account is read again.", MatInfoSeverity.Success);
        page.AddHeaderButton(new Button { Content = new MatIconLabel("refresh", "Refresh") });
        return page;

        static Control Docked(Control control)
        {
            DockPanel.SetDock(control, Dock.Top);
            return control;
        }
    }

    /// <summary>A window of the sample program with its menu and a page.</summary>
    public static (MatWindow Window, MatNav Nav) Window(Bitmap? logo, Control page, string current, bool isFolded = false, double width = 1180, double height = 760)
    {
        var bar = new MatTitleBar { AppName = App, Logo = logo, CloseKey = "Esc", ShowCaptionButtons = true };
        var nav = new MatNav { AppName = App, Version = "1.4.2", Channel = MatVersion.Release, TitleBar = bar, IsFolded = isFolded, FoldShortcut = "Ctrl+B", Model = Menu(), CurrentKey = current };
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { bar, nav, page } };
        Grid.SetColumnSpan(bar, 2);
        Grid.SetRow(nav, 1);
        Grid.SetRow(page, 1);
        Grid.SetColumn(page, 1);
        return (new MatWindow { Width = width, Height = height, Title = App, Content = grid }, nav);
    }
}
