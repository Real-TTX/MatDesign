using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;

namespace MatDesktop.Tests;

/// <summary>The tests that change the language of the process run alone: the other tests read <see cref="MatText"/> in English.</summary>
[CollectionDefinition(nameof(LanguageCollection), DisableParallelization = true)]
public sealed class LanguageCollection;

/// <summary>
/// The language of a program (0.6.0, DESK-08): the choice by the system or the setting, the cultures it sets, the pairs of C# and AXAML, the setting row, the restart. Each test gives the process back
/// its cultures and MatText its English.
/// </summary>
[Collection(nameof(LanguageCollection))]
public sealed class LanguageTests : IDisposable
{
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private readonly CultureInfo _ui = CultureInfo.CurrentUICulture;
    private readonly CultureInfo? _defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
    private readonly CultureInfo? _defaultUi = CultureInfo.DefaultThreadCurrentUICulture;

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _culture;
        CultureInfo.CurrentUICulture = _ui;
        CultureInfo.DefaultThreadCurrentCulture = _defaultCulture;
        CultureInfo.DefaultThreadCurrentUICulture = _defaultUi;
        MatText.Language = "en";
    }

    [Theory]
    [InlineData("de", "de")]
    [InlineData(" DE ", "de")]
    [InlineData("en", "en")]
    [InlineData("system", null)]
    [InlineData("", null)]
    [InlineData("fr", null)]
    [InlineData(null, null)]
    public void A_setting_is_kept_as_de_en_or_nothing(string? setting, string? kept) => Assert.Equal(kept, MatLanguage.Normalize(setting));

    [Theory]
    [InlineData("de", "de-DE", "de-DE")]
    [InlineData("de", "de-AT", "de-AT")]
    [InlineData("en", "en-GB", "en-GB")]
    [InlineData("en", "de-DE", "en-DE")]
    [InlineData("de", "en-US", "de-US")]
    [InlineData("en", "de", "en-US")]
    [InlineData("de", "", "de-DE")]
    public void The_formats_keep_the_system_when_it_has_the_language_else_the_language_with_the_region(string language, string system, string expected) =>
        Assert.Equal(expected, MatLanguage.CultureFor(language, CultureInfo.GetCultureInfo(system)).Name);

    [Fact]
    public void Apply_sets_the_cultures_of_the_process_and_of_later_threads_and_matText_follows()
    {
        var german = MatLanguage.Apply("de");
        Assert.Equal("de", german);
        Assert.True(MatLanguage.IsGerman);
        Assert.Equal("de", MatLanguage.Code);
        Assert.Equal("de", CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        Assert.Equal("de", CultureInfo.CurrentCulture.TwoLetterISOLanguageName);
        Assert.Equal("Sprache", MatText.Get("language.title"));
        Assert.Equal("Speichern", MatLanguage.T("Speichern", "Save"));
        Assert.Equal("3 Aufgaben", MatLanguage.F("{0} Aufgaben", "{0} tasks", 3));

        // a thread started later (a core library that reads the UI culture there) decides the same
        string? onThread = null;
        var thread = new Thread(() => onThread = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        thread.Start();
        thread.Join();
        Assert.Equal("de", onThread);

        Assert.Equal("en", MatLanguage.Apply("en"));
        Assert.False(MatLanguage.IsGerman);
        Assert.Equal("en", MatLanguage.Setting);
        Assert.Equal("Language", MatText.Get("language.title"));
        Assert.Equal("Save", MatLanguage.T("Speichern", "Save"));
        Assert.Equal("3 tasks", MatLanguage.F("{0} Aufgaben", "{0} tasks", 3));
        // the numbers of F are formatted in the culture in force
        Assert.Equal($"{1.5.ToString(CultureInfo.CurrentCulture)} h", MatLanguage.F("{0} Std.", "{0} h", 1.5));
    }

    [Fact]
    public void Work_that_began_before_the_choice_speaks_the_language_of_the_process()
    {
        MatLanguage.Apply("de");
        // a worker that set its thread's culture (or an async flow that kept the culture it began with) before the program chose English
        using var ready = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        string? text = null;
        var worker = new Thread(() =>
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            ready.Set();
            go.Wait();
            text = MatLanguage.T("Speichern", "Save") + "|" + MatText.Get("language.title") + "|" + MatLanguage.F("{0:N1}", "{0:N1}", 1.5);
        });
        worker.Start();
        ready.Wait();
        MatLanguage.Apply("en");
        go.Set();
        worker.Join();
        Assert.Equal($"Save|Language|{1.5.ToString("N1", MatLanguage.Culture)}", text);
    }

    [Fact]
    public void Without_a_setting_the_system_decides_from_the_culture_it_had_before()
    {
        MatLanguage.Apply("de");
        var system = MatLanguage.SystemCulture;
        var expected = system.TwoLetterISOLanguageName == "de" ? "de" : "en";
        Assert.Equal(expected, MatLanguage.Apply(null));
        Assert.Null(MatLanguage.Setting);
        Assert.Equal(expected == "de" ? "Wie das System (Deutsch)" : "Like the system (English)", MatLanguage.Choices[0].Label);
        Assert.Equal(["Deutsch", "English"], MatLanguage.Choices.Skip(1).Select(c => c.Label));
        Assert.Equal([null, "de", "en"], MatLanguage.Choices.Select(c => c.Value));
    }

    [Fact]
    public void The_markup_extension_gives_the_text_of_the_language()
    {
        var extension = new TExtension("Einstellungen", "Settings");
        MatLanguage.Apply("de");
        Assert.Equal("Einstellungen", extension.ProvideValue(null!));
        MatLanguage.Apply("en");
        Assert.Equal("Settings", extension.ProvideValue(null!));
    }

    [AvaloniaFact]
    public void The_row_chooses_the_setting_in_force_gives_a_change_and_offers_the_restart_only_for_another_language()
    {
        MatLanguage.Apply("en");
        var row = new MatLanguageRow { ShowLine = false };
        var window = new Window { Content = row, Width = 800, Height = 200 };
        Ui.Show(window);

        Assert.Equal("en", row.Value);
        var setting = Assert.IsType<MatSettingRow>(row.Child);
        Assert.Equal("Language", setting.Title);
        Assert.Equal(new Avalonia.Thickness(0), setting.BorderThickness);
        var restart = RestartPanel(row);
        Assert.False(restart.IsVisible);

        string? changed = "unset";
        row.LanguageChanged += (_, value) => changed = value;
        var restarts = 0;
        row.RestartRequested += (_, _) => restarts++;

        row.Choice.SelectedIndex = 1;
        Assert.Equal("de", changed);
        Assert.True(restart.IsVisible);
        restart.Children.OfType<Button>().Single().RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(1, restarts);

        row.Choice.SelectedIndex = 2;
        Assert.Equal("en", changed);
        Assert.False(restart.IsVisible);

        // a page that fills itself again raises nothing
        changed = "unset";
        row.Show(null);
        Assert.Equal("unset", changed);
        Assert.Null(row.Value);
        window.Close();
    }

    [Fact]
    public void A_restart_waits_for_the_old_process_and_takes_its_argument_away()
    {
        Assert.Equal(["a", "b"], MatRestart.WaitForPrevious(["a", "b"]));
        // a process that has ended long ago (or never was): no wait
        Assert.Equal(["--snapshot", "x"], MatRestart.WaitForPrevious(["--snapshot", MatRestart.Argument, "999999", "x"]));
        Assert.Equal(["x"], MatRestart.WaitForPrevious(["x", MatRestart.Argument]));

        // the running process itself is not waited for (it would never end)
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Assert.Empty(MatRestart.WaitForPrevious([MatRestart.Argument, Environment.ProcessId.ToString(CultureInfo.InvariantCulture)], TimeSpan.FromSeconds(5)));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(4));
    }

    [Fact]
    public void A_test_host_is_not_restarted()
    {
        // the tests run in testhost or dotnet: Start must not start a second test host
        var name = Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? "");
        if (name.Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            Assert.False(MatRestart.Start());
        }
    }

    private static StackPanel RestartPanel(MatLanguageRow row) =>
        ((StackPanel)((MatSettingRow)row.Child!).Content!).Children.OfType<StackPanel>().Single();
}
