using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;

namespace MatDesktop;

/// <summary>
/// The fields of a form (FORM-01, DESK-12): each one is a <see cref="MatFormField"/> (label, hint, error) known by the name that the business layer of the program uses in its errors.
/// <see cref="ShowError(string?, string)"/> opens the tab of the field and shows the message right below it, also when that tab was never open. The name is a plain string; upper and lower case
/// do not matter.
/// </summary>
public sealed class MatFormFields
{
    /// <summary>The name of a field written in XAML: <c>mat:MatFormFields.Field="ServerUrl"</c>, found by <see cref="ShowError(Control, string?, string)"/>.</summary>
    public static readonly AttachedProperty<string?> FieldProperty = AvaloniaProperty.RegisterAttached<MatFormFields, MatFormField, string?>("Field");

    private readonly List<(MatFormField FormField, TabItem? Tab)> _fields = [];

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
    /// Clears every error, opens the tab of the field and shows the message below it. False when no visible field has the name (or there is none): the page then shows the message in its message
    /// line (<see cref="MatPage.Message"/>).
    /// </summary>
    public bool ShowError(string? field, string message)
    {
        Clear();
        var (formField, tab) = _fields.FirstOrDefault(entry => entry.FormField.IsVisible && IsNamed(entry.FormField, field));
        return Show(formField, tab, message);
    }

    /// <summary>The same for a page in XAML, whose fields have their name in <see cref="FieldProperty"/>: clears the errors inside <paramref name="root"/> and shows the message at the field.</summary>
    public static bool ShowError(Control root, string? field, string message)
    {
        var fields = root.GetLogicalDescendants().OfType<MatFormField>().ToList();
        Clear(fields);
        return Show(fields.FirstOrDefault(f => f.IsVisible && IsNamed(f, field)), null, message);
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

    private static void Clear(IEnumerable<MatFormField> fields)
    {
        foreach (var field in fields)
        {
            field.Error = null;
        }
    }

    private static bool Show(MatFormField? formField, TabItem? tab, string message)
    {
        if (formField is null)
        {
            return false;
        }

        tab ??= formField.FindLogicalAncestorOfType<TabItem>();
        if (tab?.Parent is TabControl tabs)
        {
            tabs.SelectedItem = tab;
        }

        formField.Error = message;

        // a long form scrolls to it, once the tab that was just opened is laid out
        Dispatcher.UIThread.Post(formField.BringIntoView, DispatcherPriority.Loaded);
        return true;
    }
}
