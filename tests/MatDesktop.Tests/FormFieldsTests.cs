using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

namespace MatDesktop.Tests;

/// <summary>The fields of a form with tabs (MatFormFields): the error at its field, on the tab that is opened for it.</summary>
public sealed class FormFieldsTests
{
    [AvaloniaFact]
    public void An_error_opens_the_tab_of_its_field_and_stands_below_it_until_it_is_cleared()
    {
        Ui.Theme(false);
        var fields = new MatFormFields();
        var general = new TabItem { Header = "General" };
        var server = new TabItem { Header = "Server" };
        var name = fields.Add("Name", "Name", new TextBox(), tab: general);
        var address = fields.Add("ServerUrl", "Address", new TextBox(), "With https", server);
        general.Content = name;
        server.Content = address;
        var tabs = new TabControl { ItemsSource = new[] { general, server } };
        var window = Ui.Show(new MatWindow { Width = 700, Height = 400, Content = MatPage.FormBody(tabs) });
        Assert.Same(general, tabs.SelectedItem);
        Assert.Equal("Address", AutomationProperties.GetName((Control)address.Content!));
        Assert.Same(address, fields.Find("serverurl"));

        Assert.True(fields.ShowError("ServerUrl", "The server does not answer."));
        Ui.Settle(window);
        Assert.Same(server, tabs.SelectedItem);
        Assert.True(ErrorOf(window, "The server does not answer.") is { IsEffectivelyVisible: true });

        // another error: the first one goes, and so does the tab
        Assert.True(fields.ShowError("name", "A name is missing."));
        Ui.Settle(window);
        Assert.Same(general, tabs.SelectedItem);
        Assert.Null(address.Error);
        Assert.Equal("A name is missing.", name.Error);

        // a field the form does not have, or no field: the page says it in its message line
        Assert.False(fields.ShowError("Iban", "The IBAN is wrong."));
        Assert.False(fields.ShowError(null, "Something is wrong."));
        Assert.Null(name.Error);

        fields.ShowError("ServerUrl", "The server does not answer.");
        fields.Clear();
        Ui.Settle(window);
        Assert.Null(address.Error);
        Assert.Null(ErrorOf(window, "The server does not answer."));

        address.IsVisible = false;
        Assert.False(fields.ShowError("ServerUrl", "Nobody would see it."));
        fields.RemoveWhere(f => f == name);
        Assert.Null(fields.Find("Name"));
        window.Close();
    }

    [AvaloniaFact]
    public void A_field_in_a_hidden_group_or_on_a_hidden_tab_shows_no_error_and_the_page_says_it()
    {
        Ui.Theme(false);
        var fields = new MatFormFields();
        var delivery = new StackPanel { Children = { fields.Add("DeliveryCity", "Town", new TextBox()) } };
        var general = new TabItem { Header = "General", Content = new StackPanel { Children = { fields.Add("Name", "Name", new TextBox()), delivery } } };
        var bank = new TabItem { Header = "Bank" };
        bank.Content = fields.Add("Iban", "IBAN", new TextBox(), tab: bank);
        var page = new MatPage("Customer") { Body = MatPage.FormBody(new TabControl { ItemsSource = new[] { general, bank } }) };
        var window = Ui.Show(new MatWindow { Width = 700, Height = 400, Content = page });
        Assert.True(fields.ShowError("DeliveryCity", "The town is missing."));

        delivery.IsVisible = false;
        Assert.False(fields.ShowError("DeliveryCity", "The town is missing."));
        Assert.False(MatFormFields.ShowError(page, "DeliveryCity", "The town is missing."));
        Assert.Null(fields.Find("DeliveryCity")!.Error);

        Assert.True(fields.ShowError("Iban", "The IBAN is wrong.")); // never open, but there
        bank.IsVisible = false;
        Assert.False(fields.ShowError("Iban", "The IBAN is wrong."));
        Assert.False(MatFormFields.ShowError(page, "Iban", "The IBAN is wrong."));

        // a second field of the name that can be seen is taken; and a page that is not shown now still has its errors at its fields
        var other = fields.Add("DeliveryCity", "Town", new TextBox());
        ((StackPanel)general.Content!).Children.Add(other);
        page.IsVisible = false;
        Assert.True(fields.ShowError("DeliveryCity", "The town is missing."));
        Assert.Equal("The town is missing.", other.Error);
        window.Close();
    }

    [AvaloniaFact]
    public void An_error_opens_the_expander_around_its_field()
    {
        Ui.Theme(false);
        var fields = new MatFormFields();
        var bank = new Expander { Header = "Bank", Content = new StackPanel { Children = { fields.Add("Iban", "IBAN", new TextBox()) } } };
        var window = Ui.Show(new MatWindow { Width = 700, Height = 400, Content = new MatPage("Customer") { Body = MatPage.FormBody(bank) } });
        Assert.True(fields.ShowError("Iban", "The IBAN is wrong."));
        Ui.Settle(window);
        Assert.True(bank.IsExpanded);
        Assert.True(IsRead(window, "The IBAN is wrong."));
        Assert.True(((Control)fields.Find("Iban")!.Content!).IsFocused);
        window.Close();
    }

    [AvaloniaFact]
    public void An_error_opens_every_tab_around_its_field()
    {
        Ui.Theme(false);
        var fields = new MatFormFields();
        var terms = new TabItem { Header = "Terms", Content = fields.Add("Days", "Days to pay", new TextBox()) };
        var inner = new TabControl { Items = { new TabItem { Header = "Prices" }, terms } };
        var sales = new TabItem { Header = "Sales", Content = inner };
        var outer = new TabControl { Items = { new TabItem { Header = "General" }, sales } };
        var window = Ui.Show(new MatWindow { Width = 700, Height = 400, Content = new MatPage("Customer") { Body = MatPage.FormBody(outer) } });
        Assert.True(fields.ShowError("Days", "At least one day."));
        Ui.Settle(window);
        Assert.Equal((sales, terms), (outer.SelectedItem, inner.SelectedItem));
        Assert.True(IsRead(window, "At least one day."));

        // tabs that come from a list belong to no one before they were drawn: the page says it then
        fields = new MatFormFields();
        terms = new TabItem { Header = "Terms" };
        terms.Content = fields.Add("Days", "Days to pay", new TextBox(), tab: terms);
        inner = new TabControl { ItemsSource = new[] { new TabItem { Header = "Prices" }, terms } };
        sales = new TabItem { Header = "Sales", Content = inner };
        outer = new TabControl { ItemsSource = new[] { new TabItem { Header = "General" }, sales } };
        window.Content = new MatPage("Customer") { Body = MatPage.FormBody(outer) };
        Ui.Settle(window);
        Assert.False(fields.ShowError("Days", "At least one day."));
        outer.SelectedItem = sales;
        Ui.Settle(window);
        outer.SelectedIndex = 0;
        Ui.Settle(window);
        Assert.True(fields.ShowError("Days", "At least one day."));
        Ui.Settle(window);
        Assert.True(IsRead(window, "At least one day."));
        window.Close();
    }

    [AvaloniaFact]
    public void An_error_of_a_form_that_is_not_laid_out_yet_is_at_its_field_or_the_page_says_it()
    {
        Ui.Theme(false);
        var window = Ui.Show(new MatWindow { Width = 700, Height = 400 });
        var fields = new MatFormFields();
        window.Content = new MatPage("Customer") { Body = MatPage.FormBody(fields.Add("Name", "Name", new TextBox())) };
        Assert.True(fields.ShowError("Name", "A name is missing."));
        Ui.Settle(window);
        Assert.True(IsRead(window, "A name is missing."));

        fields = new MatFormFields();
        var server = new TabItem { Header = "Server" };
        server.Content = fields.Add("ServerUrl", "Address", new TextBox(), tab: server);
        window.Content = new MatPage("Connection") { Body = MatPage.FormBody(new TabControl { ItemsSource = new[] { new TabItem { Header = "General" }, server } }) };
        Assert.False(fields.ShowError("ServerUrl", "The server does not answer."));
        Ui.Settle(window);
        Assert.True(fields.ShowError("ServerUrl", "The server does not answer."));
        Ui.Settle(window);
        Assert.True(IsRead(window, "The server does not answer."));
        window.Close();
    }

    [AvaloniaFact]
    public void A_field_that_was_taken_out_of_the_page_shows_no_error_and_a_new_one_of_its_name_does()
    {
        Ui.Theme(false);
        var fields = new MatFormFields();
        var delivery = new StackPanel { Children = { fields.Add("City", "Town", new TextBox()) } };
        var form = new StackPanel { Children = { fields.Add("Name", "Name", new TextBox()), delivery } };
        var window = Ui.Show(new MatWindow { Width = 700, Height = 400, Content = new MatPage("Customer") { Body = MatPage.FormBody(form) } });
        form.Children.Remove(delivery);
        Assert.False(fields.ShowError("City", "The town is missing."));
        form.Children.Add(fields.Add("City", "Town", new TextBox())); // drawn again for another type
        Assert.True(fields.ShowError("City", "The town is missing."));
        Ui.Settle(window);
        Assert.True(IsRead(window, "The town is missing."));
        window.Close();
    }

    [AvaloniaFact]
    public void A_date_and_a_number_have_the_focus_and_the_help_text_in_the_part_that_is_read()
    {
        Ui.Theme(false);
        var fields = new MatFormFields();
        var days = new NumericUpDown();
        var save = new Button { Content = "Save" };
        var form = new StackPanel { Children = { fields.Add("Date", "Date", new DatePicker()), fields.Add("Time", "Time", new TimePicker()), fields.Add("Due", "Due", new CalendarDatePicker()), fields.Add("Days", "Days to pay", days), save } };
        var window = Ui.Show(new MatWindow { Width = 700, Height = 500, Content = new MatPage("Invoice") { Body = MatPage.FormBody(form) } });
        foreach (var name in new[] { "Date", "Time", "Due" })
        {
            save.Focus();
            fields.ShowError(name, $"{name} is wrong.");
            Ui.Settle(window);
            Assert.True(((Control)fields.Find(name)!.Content!).IsKeyboardFocusWithin, name);
            Assert.Equal($"{name} is wrong.", Help(Focused(window)!));
        }

        // saved with a shortcut while the number is typed: the focus is there already
        days.Focus();
        var inner = Assert.IsType<TextBox>(Focused(window));
        fields.ShowError("Days", "At least one day.");
        Ui.Settle(window);
        Assert.Same(inner, Focused(window));
        Assert.Equal("At least one day.", Help(inner));
        fields.Clear();
        Assert.Equal(string.Empty, Help(inner));
        window.Close();
    }

    [AvaloniaFact]
    public void An_error_that_comes_late_leaves_the_focus_where_it_is_and_never_takes_it_from_another_window()
    {
        Ui.Theme(false);
        var fields = new MatFormFields();
        var note = new TextBox();
        var form = new StackPanel { Children = { fields.Add("Days", "Days to pay", new NumericUpDown()), fields.Add("Email", "E-mail", new TextBox()), note } };
        var page = new MatPage("Customer") { Body = MatPage.FormBody(form) };
        var window = Ui.Show(new MatWindow { Width = 700, Height = 400, Content = page });
        note.Focus(); // the answer of the server comes while the person types here
        Assert.True(fields.ShowError("Email", "The address does not exist.", takeFocus: false));
        Ui.Settle(window);
        Assert.Same(note, Focused(window));
        Assert.True(IsRead(window, "The address does not exist."));
        Assert.True(MatFormFields.ShowError(page, "Days", "At least one day.", takeFocus: false));
        Ui.Settle(window);
        Assert.Same(note, Focused(window));
        ((Control)fields.Find("Days")!.Content!).Focus(); // the person goes there: the box in it is read with the error
        Assert.Equal("At least one day.", Help(Assert.IsType<TextBox>(Focused(window))));

        Ui.Leave(window);
        var box = new TextBox();
        var other = Ui.Show(new MatWindow { Width = 300, Height = 200, Content = box });
        box.Focus();
        Assert.True(fields.ShowError("Email", "The address does not exist."));
        Ui.Settle(window);
        Assert.Same(box, Focused(window));
        Assert.True(IsRead(window, "The address does not exist."));
        other.Close();
        window.Close();
    }

    [AvaloniaFact]
    public void The_input_with_the_error_has_the_focus_and_the_message_as_its_help_text_until_it_is_cleared()
    {
        Ui.Theme(false);
        var fields = new MatFormFields();
        var mail = new TextBox { Text = "office@studio-nord" };
        AutomationProperties.SetHelpText(mail, "For the invoices.");
        var folder = new TextBox();
        var days = new NumericUpDown();
        var general = new TabItem { Header = "General", Content = new TextBlock { Text = "Nothing here" } };
        var contact = new TabItem
        {
            Header = "Contact",
            Content = new StackPanel
            {
                Children =
                {
                    fields.Add("Email", "E-mail", mail),
                    fields.Add("Folder", "Folder", new StackPanel { Children = { new TextBlock { Text = "On this computer" }, folder, new Button { Content = "Choose" } } }),
                    fields.Add("Days", "Days to pay", days),
                },
            },
        };
        var save = new Button { Content = "Save" };
        var page = new MatPage("Customer") { Body = MatPage.FormBody(new TabControl { ItemsSource = new[] { general, contact } }) };
        page.SetFooter(MatPage.FormActions(save, new Button { Content = "Back" }));
        var window = Ui.Show(new MatWindow { Width = 700, Height = 500, Content = page });
        Control? Focused() => FormFieldsTests.Focused(window);
        save.Focus();

        fields.ShowError("Email", "This is no e-mail address.");
        Ui.Settle(window);
        Assert.Same(mail, Focused());
        Assert.Contains(":focus-visible", mail.Classes);
        Assert.Equal(string.Empty, mail.SelectedText);
        Assert.Equal(("E-mail", "This is no e-mail address."), (ControlAutomationPeer.CreatePeerForElement(mail).GetName(), Help(mail)));

        // the next one: the first is as it was, with the help text of the program
        fields.ShowError("Folder", "The folder is gone.");
        Ui.Settle(window);
        Assert.Equal("For the invoices.", Help(mail));
        Assert.Same(folder, Focused()); // the box in the field, not the button beside it
        Assert.Equal("The folder is gone.", Help(folder));

        // a number box gives the focus to a text box of its own: that one is read
        fields.ShowError("Days", "At least one day.");
        Ui.Settle(window);
        Assert.True(days.IsKeyboardFocusWithin);
        Assert.Equal("At least one day.", Help(Focused()!));
        var inner = Focused()!;
        fields.Find("Days")!.Error = null; // a program that clears it itself, because the number is right now
        Assert.Equal(string.Empty, Help(inner));
        Assert.Equal(string.Empty, Help(days));

        // cleared before the tab was laid out: the focus stays
        save.Focus();
        fields.ShowError("Email", "This is no e-mail address.");
        fields.Clear();
        Ui.Settle(window);
        Assert.Same(save, Focused());
        window.Close();
    }

    [AvaloniaFact]
    public void Fields_named_in_xaml_are_found_inside_the_page_on_a_tab_that_was_never_open()
    {
        Ui.Theme(false);
        var name = new MatFormField { Label = "Name", Content = new TextBox() };
        var port = new MatFormField { Label = "Port", Content = new TextBox() };
        MatFormFields.SetField(name, "Name");
        MatFormFields.SetField(port, "Port");
        var tabs = new TabControl { ItemsSource = new[] { new TabItem { Header = "General", Content = new StackPanel { Children = { name } } }, new TabItem { Header = "Server", Content = new StackPanel { Children = { port } } } } };
        var window = Ui.Show(new MatWindow { Width = 700, Height = 400, Content = tabs });

        Assert.True(MatFormFields.ShowError(tabs, "port", "The port is a number."));
        Ui.Settle(window);
        Assert.Equal(1, tabs.SelectedIndex);
        Assert.Equal("The port is a number.", port.Error);
        Assert.True(MatFormFields.ShowError(tabs, "Name", "A name is missing."));
        Assert.Null(port.Error);
        Assert.False(MatFormFields.ShowError(tabs, "Iban", "The IBAN is wrong."));
        window.Close();
    }

    [AvaloniaFact]
    public void A_long_form_scrolls_to_the_field_with_the_error_and_keeps_its_width()
    {
        Ui.Theme(false);
        var fields = new MatFormFields();
        var stack = new StackPanel();
        for (var i = 0; i < 20; i++)
        {
            stack.Children.Add(fields.Add($"Field{i}", $"Field {i}", new TextBox()));
        }

        var body = MatPage.FormBody(stack);
        var window = Ui.Show(new MatWindow { Width = 1000, Height = 400, Content = body });
        Assert.Equal(760, stack.Bounds.Width, 0.5);
        Assert.Equal(0, stack.TranslatePoint(default, window)!.Value.X);
        fields.ShowError("Field18", "Fill it in.");
        Ui.Settle(window);
        Assert.True(body.Offset.Y > 0);
        window.Close();
    }

    [AvaloniaFact]
    public void The_rows_and_pairs_of_a_form_are_named_and_the_last_row_has_no_line()
    {
        var toggle = new ToggleSwitch();
        var row = MatFormFields.SwitchRow("Send by e-mail", "As a PDF.", toggle);
        Assert.Equal("Send by e-mail", AutomationProperties.GetName(toggle));
        Assert.Equal(("Send by e-mail", "As a PDF."), (row.Title, row.Description));
        Assert.Equal(default, MatFormFields.Row("Language", null, new ComboBox(), isLast: true).BorderThickness);
        var pair = MatFormFields.Pair(new TextBox(), new TextBox());
        Assert.Equal([0, 2], pair.Children.Select(Grid.GetColumn));
        Assert.Equal(17, MatFormFields.Section("Invoices").FontSize);
    }

    [AvaloniaFact]
    public void A_switch_ends_where_the_other_fields_end()
    {
        Ui.Theme(false);
        var toggle = new ToggleSwitch { IsChecked = true };
        var choice = new ComboBox { ItemsSource = new[] { "German", "English" }, SelectedIndex = 0 };
        var form = new StackPanel { Children = { MatFormFields.SwitchRow("Send by e-mail", null, toggle), MatFormFields.Row("Language", null, choice, isLast: true) } };
        var window = Ui.Show(new MatWindow { Width = 600, Height = 300, Content = MatPage.FormBody(form) });
        var track = toggle.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "OuterBorder");
        Assert.Equal(RightOf(choice, window), RightOf(track, window), 0.5);
        window.Close();
    }

    private static double RightOf(Control control, Window window) => control.TranslatePoint(new Point(control.Bounds.Width, 0), window)!.Value.X;

    private static Control? Focused(Window window) => window.FocusManager?.GetFocusedElement() as Control;

    private static string Help(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetHelpText();

    /// <summary>True when the person can read the message.</summary>
    private static bool IsRead(Window window, string message) => ErrorOf(window, message) is { IsEffectivelyVisible: true, Bounds.Height: > 0 };

    private static TextBlock? ErrorOf(Window window, string message) => window.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == message);
}
