using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MatDesktop;

/// <summary>
/// The fields of a form (FORM-01, DESK-12): each one is a <see cref="MatFormField"/> (label, hint, error) known by the name that the business layer of the program uses in its errors.
/// <see cref="ShowError(string?, string, bool)"/> opens the tab of the field, shows the message right below it, also when that tab was never open, and puts the focus into the field (FORM-24). While
/// the error stands it is the help text of the input, so a screen reader reads it with the name (A11Y-04). The name is a plain string; upper and lower case do not matter.
/// </summary>
public sealed class MatFormFields
{
    /// <summary>The name of a field written in XAML: <c>mat:MatFormFields.Field="ServerUrl"</c>, found by <see cref="ShowError(Control, string?, string, bool)"/>.</summary>
    public static readonly AttachedProperty<string?> FieldProperty = AvaloniaProperty.RegisterAttached<MatFormFields, MatFormField, string?>("Field");

    /// <summary>What takes the error off the input again: the help text a program gave it itself comes back.</summary>
    private static readonly AttachedProperty<List<IDisposable>?> ErrorHelpProperty = AvaloniaProperty.RegisterAttached<MatFormFields, MatFormField, List<IDisposable>?>("ErrorHelp");

    private readonly List<(MatFormField FormField, TabItem? Tab)> _fields = [];

    static MatFormFields()
    {
        MatFormField.ErrorProperty.Changed.AddClassHandler<MatFormField>((field, _) => DescribeError(field));
        InputElement.GotFocusEvent.AddClassHandler<MatFormField>((field, _) => DescribeFocused(field), handledEventsToo: true);
    }

    public static string? GetField(MatFormField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        return field.GetValue(FieldProperty);
    }

    public static void SetField(MatFormField field, string? value)
    {
        ArgumentNullException.ThrowIfNull(field);
        field.SetValue(FieldProperty, value);
    }

    /// <summary>Makes a labelled field (with a hint, optional) and registers it under a name; <paramref name="tab"/> is the tab it stands on.</summary>
    public MatFormField Add(string field, string label, Control content, string? hint = null, TabItem? tab = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (string.IsNullOrEmpty(AutomationProperties.GetName(content)))
        {
            AutomationProperties.SetName(content, label);
        }

        var formField = new MatFormField { Label = label, Hint = hint, Content = content };
        Register(field, formField, tab);
        return formField;
    }

    /// <summary>Registers a field that was made elsewhere.</summary>
    public void Register(string field, MatFormField formField, TabItem? tab = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        SetField(formField, field);
        _fields.Add((formField, tab));
    }

    /// <summary>Forgets the fields that match: a form that draws a part again for another type registers them anew.</summary>
    public void RemoveWhere(Func<MatFormField, bool> predicate) => _fields.RemoveAll(entry => predicate(entry.FormField));

    /// <summary>The field of a name, or null.</summary>
    public MatFormField? Find(string field) => _fields.Select(entry => entry.FormField).FirstOrDefault(f => IsNamed(f, field));

    /// <summary>Clears every error.</summary>
    public void Clear() => Clear(_fields.Select(entry => entry.FormField));

    /// <summary>
    /// Clears every error, opens the tabs and the expanders around the field, shows the message below it and puts the focus into it. False when no field with the name can be seen (it, its group or
    /// its tab is hidden or was taken out of the page, a new form with tabs is not laid out yet, or there is none): the page then shows the message in its message line (<see cref="MatPage.Message"/>).
    /// <paramref name="takeFocus"/> is false for an error that comes late, from a server for example: the person may be typing somewhere else by then. While another window is the active one, the
    /// focus is never taken.
    /// </summary>
    public bool ShowError(string? field, string message, bool takeFocus = true)
    {
        Clear();
        var (formField, tab) = _fields.FirstOrDefault(entry => IsNamed(entry.FormField, field) && IsShown(entry.FormField) && entry.Tab is not { IsVisible: false });
        return Show(formField, tab, message, takeFocus);
    }

    /// <summary>The same for a page in XAML, whose fields have their name in <see cref="FieldProperty"/>: clears the errors inside <paramref name="root"/> and shows the message at the field.</summary>
    public static bool ShowError(Control root, string? field, string message, bool takeFocus = true)
    {
        var fields = root.GetLogicalDescendants().OfType<MatFormField>().ToList();
        Clear(fields);
        return Show(fields.FirstOrDefault(f => IsNamed(f, field) && IsShown(f, root)), null, message, takeFocus);
    }

    /// <summary>A heading inside a form.</summary>
    public static TextBlock Section(string title, bool isFirst = false)
    {
        var heading = new TextBlock { Text = title, FontSize = MatTokens.Type.FsLg, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, isFirst ? 0 : 18, 0, 10) };
        AutomationProperties.SetHeadingLevel(heading, 2);
        return heading;
    }

    /// <summary>A setting with a switch at the right; the switch has no word of its own, the title is its name.</summary>
    public static MatSettingRow SwitchRow(string title, string? description, ToggleSwitch toggle, bool isLast = false)
    {
        ArgumentNullException.ThrowIfNull(toggle);
        toggle.OnContent = string.Empty;
        toggle.OffContent = string.Empty;
        toggle.Margin = new Thickness(0, 0, -12, 0); // Fluent keeps 12 between the switch and its word; without a word the switch ends where the fields end
        AutomationProperties.SetName(toggle, title);
        return Row(title, description, toggle, isLast);
    }

    /// <summary>A setting with any control at the right. The last row of a group has no line under it.</summary>
    public static MatSettingRow Row(string title, string? description, Control control, bool isLast = false)
    {
        var row = new MatSettingRow { Title = title, Description = description, Content = control };
        if (isLast)
        {
            row.BorderThickness = default;
        }

        return row;
    }

    /// <summary>Two fields side by side, each half of the width.</summary>
    public static Grid Pair(Control left, Control right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        left.VerticalAlignment = right.VerticalAlignment = VerticalAlignment.Top;
        return new Grid { ColumnDefinitions = new ColumnDefinitions("*,16,*"), Children = { left.Cell(0, 0), right.Cell(0, 2) } };
    }

    private static bool IsNamed(MatFormField formField, string? field) => field is not null && string.Equals(GetField(formField), field, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// True when the field stands in a page or a window and neither it nor anything around it in the form is hidden. A tab that was never open counts as shown, so this does not ask
    /// <c>IsEffectivelyVisible</c>; the page and the window may be hidden, because their message line is hidden with them. A field that was taken out of the page stands nowhere, and so does one on a
    /// tab of an <c>ItemsSource</c> before the first layout: nobody knows yet which tabs to open for it.
    /// </summary>
    private static bool IsShown(MatFormField formField, Control? root = null)
    {
        for (ILogical? part = formField; part is not null; part = part.LogicalParent)
        {
            if (part is MatPage or TopLevel || part == root)
            {
                return true;
            }

            if (part is Visual { IsVisible: false })
            {
                return false;
            }
        }

        return false;
    }

    private static void Clear(IEnumerable<MatFormField> fields)
    {
        foreach (var field in fields)
        {
            field.Error = null;
        }
    }

    private static bool Show(MatFormField? formField, TabItem? tab, string message, bool takeFocus)
    {
        if (formField is null)
        {
            return false;
        }

        foreach (var part in formField.GetLogicalAncestors().Prepend(tab))
        {
            if (part is TabItem { Parent: TabControl tabs })
            {
                tabs.SelectedItem = part;
            }
            else if (part is Expander expander)
            {
                expander.SetCurrentValue(Expander.IsExpandedProperty, true);
            }
        }

        formField.Error = message;

        // once the tab that was just opened is laid out: a long form scrolls to the field and the focus goes into it, unless the error was cleared meanwhile. The focus is one for all windows of the
        // program: taken while another one is active, it would bring the keys typed there into this field
        Dispatcher.UIThread.Post(
            () =>
            {
                if (formField.Error is not null)
                {
                    formField.BringIntoView();
                    if (takeFocus && TopLevel.GetTopLevel(formField) is not Window { IsActive: false })
                    {
                        FocusInput(formField);
                    }
                }
            },
            DispatcherPriority.Loaded);
        return true;
    }

    /// <summary>What is typed into or chosen in: the content of the field, or the first control in it that takes the focus (a text box with a button beside it).</summary>
    private static Control? InputOf(MatFormField formField) => formField.Content is Control { Focusable: false } content
        ? content.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c is { Focusable: true, IsVisible: true, IsEnabled: true }) ?? content
        : formField.Content as Control;

    private static void FocusInput(MatFormField formField)
    {
        if (formField.IsKeyboardFocusWithin || InputOf(formField) is not { } input)
        {
            return;
        }

        // with the ring: the person has to find the field; not Tab, which marks the whole text
        if (!input.Focus(NavigationMethod.Directional))
        {
            // a date or a time takes no focus itself, only the button it is drawn with
            input.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c is { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true })?.Focus(NavigationMethod.Directional);
        }
    }

    /// <summary>
    /// Some inputs have the focus in a part of their own (the text box of a number, the button of a date): the error belongs to the one that is read too, whether the focus was there before the error
    /// or comes later.
    /// </summary>
    private static void DescribeFocused(MatFormField formField)
    {
        if (formField.GetValue(ErrorHelpProperty) is { } helps && InputOf(formField) is { } input
            && TopLevel.GetTopLevel(input)?.FocusManager?.GetFocusedElement() is Control focused && input.IsVisualAncestorOf(focused)
            && AutomationProperties.GetHelpText(focused) != formField.Error)
        {
            helps.Add(SetHelp(focused, formField.Error));
        }
    }

    /// <summary>The help text of the input follows the error of its field, whoever sets or clears it.</summary>
    private static void DescribeError(MatFormField formField)
    {
        formField.GetValue(ErrorHelpProperty)?.ForEach(help => help.Dispose());
        List<IDisposable>? helps = null;
        if (!string.IsNullOrEmpty(formField.Error) && GetField(formField) is not null && InputOf(formField) is { } input)
        {
            helps = [SetHelp(input, formField.Error)];
        }

        formField.SetValue(ErrorHelpProperty, helps);
        DescribeFocused(formField);
    }

    /// <summary>Puts the text over the help text a program gave the control, until it is disposed.</summary>
    private static IDisposable SetHelp(Control control, string? text) => control.SetValue(AutomationProperties.HelpTextProperty, text, BindingPriority.Animation)!;
}
