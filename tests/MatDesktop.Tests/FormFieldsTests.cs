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
        Control? Focused() => window.FocusManager?.GetFocusedElement() as Control;
        string Help(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetHelpText();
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

    private static TextBlock? ErrorOf(Window window, string message) => window.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == message);
}
