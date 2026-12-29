using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;

namespace MatDesktop;

/// <summary>
/// The setting "Language" of a program (DESK-08), ready to put into its settings page: a row with the choices of <see cref="MatLanguage.Choices"/> (the system, Deutsch, English), the one in force
/// chosen. A change is given to the program to keep (<see cref="LanguageChanged"/>: <c>de</c>, <c>en</c> or null) and takes effect at the next start: while the choice differs from the language the
/// program started with, the row says so and offers "Restart now" (<see cref="RestartRequested"/>; the program calls <see cref="MatRestart.Start"/> and ends).
/// <code>&lt;mat:MatLanguageRow x:Name="Language" ShowLine="False" /&gt;</code>
/// </summary>
public sealed class MatLanguageRow : Decorator
{
    /// <summary>The line under the row (the last row of a group has none, like <see cref="MatSettingRow"/> with <c>BorderThickness="0"</c>).</summary>
    public static readonly StyledProperty<bool> ShowLineProperty = AvaloniaProperty.Register<MatLanguageRow, bool>(nameof(ShowLine), true);

    private readonly MatSettingRow _row;
    private readonly ComboBox _choice;
    private readonly StackPanel _restart;
    private readonly string? _started = MatLanguage.Setting;
    private bool _filling;

    /// <summary>A row with the setting in force (<see cref="MatLanguage.Setting"/>).</summary>
    public MatLanguageRow()
    {
        _choice = new ComboBox { MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Right };
        Avalonia.Automation.AutomationProperties.SetName(_choice, MatText.Get("language.title"));
        var restartButton = new Button { Content = MatText.Get("language.restartNow") };
        restartButton.Click += (_, _) => RestartRequested?.Invoke(this, EventArgs.Empty);
        _restart = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Right,
            IsVisible = false,
            Children =
            {
                new TextBlock { Text = MatText.Get("language.restart"), VerticalAlignment = VerticalAlignment.Center }.Themed("MatText.Muted"),
                restartButton,
            },
        };
        _row = new MatSettingRow
        {
            Title = MatText.Get("language.title"),
            Description = MatText.Get("language.description"),
            Content = new StackPanel { Spacing = 8, Children = { _choice, _restart } },
        };
        Child = _row;

        _filling = true;
        foreach (var choice in MatLanguage.Choices)
        {
            _choice.Items.Add(choice);
        }

        _choice.SelectedIndex = IndexOf(_started);
        _filling = false;
        _choice.SelectionChanged += (_, _) =>
        {
            if (_filling || _choice.SelectedItem is not MatLanguageChoice chosen)
            {
                return;
            }

            _restart.IsVisible = chosen.Value != _started;
            LanguageChanged?.Invoke(this, chosen.Value);
        };
    }

    /// <summary>The choice changed: <c>de</c>, <c>en</c> or null (the system); the program keeps it in its settings.</summary>
    public event EventHandler<string?>? LanguageChanged;

    /// <summary>"Restart now" was pressed.</summary>
    public event EventHandler? RestartRequested;

    /// <summary>The line under the row.</summary>
    public bool ShowLine
    {
        get => GetValue(ShowLineProperty);
        set => SetValue(ShowLineProperty, value);
    }

    /// <summary>The value chosen now: <c>de</c>, <c>en</c> or null.</summary>
    public string? Value => (_choice.SelectedItem as MatLanguageChoice)?.Value;

    /// <summary>The choices (for a test or a program that sets the value itself).</summary>
    public ComboBox Choice => _choice;

    /// <summary>Shows a value without raising <see cref="LanguageChanged"/> (a settings page that fills itself again).</summary>
    public void Show(string? value)
    {
        _filling = true;
        _choice.SelectedIndex = IndexOf(MatLanguage.Normalize(value));
        _restart.IsVisible = MatLanguage.Normalize(value) != _started;
        _filling = false;
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ShowLineProperty)
        {
            if (ShowLine)
            {
                _row.ClearValue(Avalonia.Controls.Primitives.TemplatedControl.BorderThicknessProperty);
            }
            else
            {
                _row.BorderThickness = new Thickness(0);
            }
        }
    }

    private static int IndexOf(string? value) => value switch
    {
        MatLanguage.German => 1,
        MatLanguage.English => 2,
        _ => 0,
    };
}

/// <summary>
/// A text of AXAML in both languages (DESK-08), German first: <c>Text="{mat:T Einstellungen, Settings}"</c>, with quotes around a text that has a comma: <c>{mat:T 'Ja, gern', 'Yes, please'}</c>.
/// The text is chosen once, when the window is built, by <see cref="MatLanguage.IsGerman"/> (the language changes only with a restart).
/// </summary>
public sealed class TExtension : MarkupExtension
{
    /// <summary>The German and the English text.</summary>
    public TExtension(string de, string en)
    {
        De = de;
        En = en;
    }

    /// <summary>The German text.</summary>
    public string De { get; set; }

    /// <summary>The English text.</summary>
    public string En { get; set; }

    /// <inheritdoc />
    public override object ProvideValue(IServiceProvider serviceProvider) => MatLanguage.T(De, En);
}
