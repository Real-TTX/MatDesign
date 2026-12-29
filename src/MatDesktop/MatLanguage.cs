// Plain C#, only System: a WinForms tray can take it too.
using System.Globalization;

namespace MatDesktop;

/// <summary>
/// The language of a program (DESK-08): German or English, chosen by the system (German for a German user interface, English for every other) or by a setting of the program.
/// <see cref="Apply"/> runs once at the start, before the first window: it sets the cultures of the process (<see cref="CultureInfo.CurrentUICulture"/> and <see cref="CultureInfo.CurrentCulture"/>,
/// also of every thread started later), so that the texts of MatDesktop (<see cref="MatText"/>), the program's own pairs (<see cref="T"/>), a core library without MatDesktop and a domain package
/// all follow the one choice without a reference to each other. A change of the setting takes effect at the next start (<see cref="MatRestart"/>).
/// A text is written as a pair at the place where it is used, German first: <c>T("Speichern", "Save")</c>, in AXAML <c>{mat:T Speichern, Save}</c> (docs/LANGUAGES.md).
/// </summary>
public static class MatLanguage
{
    /// <summary>The value of the setting for German.</summary>
    public const string German = "de";

    /// <summary>The value of the setting for English.</summary>
    public const string English = "en";

    private static CultureInfo? _system;
    private static CultureInfo? _systemUi;

    /// <summary>The setting in force: <see cref="German"/>, <see cref="English"/> or null (the system decides).</summary>
    public static string? Setting { get; private set; }

    /// <summary>The culture of the system as it was before <see cref="Apply"/> changed the cultures (for the label "Like the system (Deutsch)").</summary>
    public static CultureInfo SystemCulture => _systemUi ?? CultureInfo.CurrentUICulture;

    /// <summary>
    /// True when the program speaks German: read from the UI culture of the process (<see cref="CultureInfo.DefaultThreadCurrentUICulture"/>, which <see cref="Apply"/> sets), else of the thread,
    /// so a core library that copies this one line decides the same, and work that runs on a thread or in an async flow that began before <see cref="Apply"/> (a timer, a worker) speaks the language too.
    /// </summary>
    public static bool IsGerman => IsGermanCulture(UiCulture);

    /// <summary>The UI culture in force: the one of the process when <see cref="Apply"/> set it, else the thread's.</summary>
    public static CultureInfo UiCulture => CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.CurrentUICulture;

    /// <summary>The culture of formatting in force: the one of the process when <see cref="Apply"/> set it, else the thread's.</summary>
    public static CultureInfo Culture => CultureInfo.DefaultThreadCurrentCulture ?? CultureInfo.CurrentCulture;

    /// <summary><see cref="German"/> or <see cref="English"/>: the language in force, for a domain package (<c>Languages.Current = MatLanguage.Code</c>).</summary>
    public static string Code => IsGerman ? German : English;

    /// <summary>
    /// Sets the language of the process from the setting (<c>de</c>, <c>en</c>, anything else or null = the system) and returns the language in force. The cultures of formatting keep the region and
    /// the formats of the system when its language is the chosen one; otherwise the chosen language with the region of the system when there is such a culture (<c>en-DE</c>), else the language's own.
    /// Call it again in a test; it always starts from the cultures the process had before the first call.
    /// </summary>
    public static string Apply(string? setting)
    {
        _system ??= CultureInfo.CurrentCulture;
        _systemUi ??= CultureInfo.CurrentUICulture;
        Setting = Normalize(setting);
        var language = Setting ?? (IsGermanCulture(_systemUi) ? German : English);
        var ui = CultureFor(language, _systemUi);
        var formats = CultureFor(language, _system);
        CultureInfo.DefaultThreadCurrentUICulture = ui;
        CultureInfo.DefaultThreadCurrentCulture = formats;
        CultureInfo.CurrentUICulture = ui;
        CultureInfo.CurrentCulture = formats;
        MatText.Language = language;
        return language;
    }

    /// <summary>The value of a setting as it is kept: <c>de</c>, <c>en</c> or null for the system (an unknown value, an empty one, <c>system</c>).</summary>
    public static string? Normalize(string? setting) => setting?.Trim().ToLowerInvariant() switch
    {
        German => German,
        English => English,
        _ => null,
    };

    /// <summary>The culture of a language for a culture of the system: the system's own when it has the language, else the language with its region, else the language's default culture.</summary>
    public static CultureInfo CultureFor(string language, CultureInfo system)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(language);
        ArgumentNullException.ThrowIfNull(system);
        if (system.TwoLetterISOLanguageName.Equals(language, StringComparison.OrdinalIgnoreCase) && !system.IsNeutralCulture && !string.IsNullOrEmpty(system.Name))
        {
            return system;
        }

        var region = RegionOf(system);
        if (region is not null)
        {
            try
            {
                var culture = CultureInfo.GetCultureInfo($"{language}-{region}");
                // ICU makes any pair; one it does not know has no name of its own and no formats of the language: take the default culture then
                if (!culture.EnglishName.Contains("Unknown", StringComparison.OrdinalIgnoreCase))
                {
                    return culture;
                }
            }
            catch (CultureNotFoundException)
            {
                // the system does not know this pair (NLS): the language's default culture
            }
        }

        return CultureInfo.CreateSpecificCulture(language);
    }

    /// <summary>A text in the language in force: German first, as everywhere in the family (MatPlatform's <c>T(de, en)</c>).</summary>
    public static string T(string de, string en) => IsGerman ? de : en;

    /// <summary>A text with values (<c>{0}</c>), formatted in the culture in force: <c>F("{0} Aufgaben", "{0} tasks", count)</c>.</summary>
    public static string F(string de, string en, params object?[] values) => string.Format(Culture, T(de, en), values);

    /// <summary>The choices of the setting "Language" with their labels: the system (with its language in brackets), Deutsch, English. A language is named in itself, never translated.</summary>
    public static IReadOnlyList<MatLanguageChoice> Choices =>
    [
        new(null, MatText.Format("language.system", IsGermanCulture(SystemCulture) ? "Deutsch" : "English")),
        new(German, "Deutsch"),
        new(English, "English"),
    ];

    private static bool IsGermanCulture(CultureInfo culture) => culture.TwoLetterISOLanguageName.Equals(German, StringComparison.OrdinalIgnoreCase);

    private static string? RegionOf(CultureInfo culture)
    {
        if (culture.IsNeutralCulture || string.IsNullOrEmpty(culture.Name))
        {
            return null;
        }

        try
        {
            return new RegionInfo(culture.Name).TwoLetterISORegionName;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}

/// <summary>One choice of the setting "Language": the value that is kept (null = the system) and its label.</summary>
public sealed record MatLanguageChoice(string? Value, string Label)
{
    /// <summary>The label (a combo box shows it).</summary>
    public override string ToString() => Label;
}
