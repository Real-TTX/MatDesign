using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

namespace MatDesktop;

/// <summary>
/// The toolbar above a list (DESK-12): the search field, then the filters and the order as choices, then a switch or a control of the page's own, all of a control's height (34). Every change
/// raises <see cref="Changed"/>. In a narrow window it goes on in the next line.
/// </summary>
public sealed class MatListToolbar : WrapPanel
{
    /// <summary>A toolbar whose search field says what is searched ("Search invoices"); without a word it says "Search".</summary>
    public MatListToolbar(string? searchPrompt = null)
    {
        Orientation = Orientation.Horizontal;
        ItemSpacing = MatTokens.Size.Space2;
        LineSpacing = MatTokens.Size.Space2;
        var prompt = string.IsNullOrWhiteSpace(searchPrompt) ? MatText.Get("list.search") : searchPrompt;
        SearchBox = new TextBox { Width = 260, Watermark = prompt }.Themed("MatSearchBox");
        AutomationProperties.SetName(SearchBox, prompt);
        SearchBox.TextChanged += (_, _) => RaiseChanged();
        AddItem(SearchBox);
    }

    /// <summary>The search, a choice or a switch changed.</summary>
    public event EventHandler? Changed;

    /// <summary>The search field.</summary>
    public TextBox SearchBox { get; }

    /// <summary>The words of the search without blanks around them; empty is no search.</summary>
    public string SearchText => (SearchBox.Text ?? string.Empty).Trim();

    /// <summary>Adds a choice (a filter, the order) with its entries; the first one is chosen. The name is its tooltip and what a screen reader hears.</summary>
    public ComboBox AddChoice(string name, IReadOnlyList<string> entries, double minWidth = 160)
    {
        var choice = new ComboBox { MinWidth = minWidth, ItemsSource = entries, SelectedIndex = 0 };
        AutomationProperties.SetName(choice, name);
        ToolTip.SetTip(choice, name);
        choice.SelectionChanged += (_, _) => RaiseChanged();
        AddItem(choice);
        return choice;
    }

    /// <summary>Adds a switch ("Overdue only").</summary>
    public CheckBox AddSwitch(string text, bool isChecked = false)
    {
        var box = new CheckBox { Content = text, IsChecked = isChecked };
        box.IsCheckedChanged += (_, _) => RaiseChanged();
        AddItem(box);
        return box;
    }

    /// <summary>Adds a control of the page's own at the end.</summary>
    public void AddItem(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        control.MinHeight = MatTokens.Size.ControlH;
        control.VerticalAlignment = VerticalAlignment.Center;
        Children.Add(control);
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
