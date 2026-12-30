// Plain C#, only System: a WinForms tray can take it too.
using System.Globalization;

namespace MatDesktop;

/// <summary>
/// Every text that MatDesktop shows, in English and German (DESK-08): German when the language of the user interface is German, English for every other. <see cref="Language"/> overrides the
/// choice (<see cref="MatLanguage.Apply"/> sets it from the setting of the program). Texts with a <c>{0}</c> take the name of the program or a value. A test holds both languages to the same keys and every key the code asks for.
/// </summary>
public static class MatText
{
    private static readonly Dictionary<string, string> En = new(StringComparer.Ordinal)
    {
        // the states (TRAY-02)
        ["state.running"] = "Running",
        ["state.waiting"] = "Waiting",
        ["state.stopped"] = "Stopped",
        ["state.notSetUp"] = "Not set up",
        ["state.tooltip"] = "{0}: {1}",

        // the tray menu (TRAY-01)
        ["tray.open"] = "Open {0}",
        ["tray.info"] = "Info …",
        ["tray.setUp"] = "Set up …",
        ["tray.settings"] = "Settings …",
        ["tray.logFolder"] = "Open log folder",
        ["tray.installUpdate"] = "Install update …",
        ["tray.serviceStart"] = "Start service …",
        ["tray.serviceStop"] = "Stop service …",
        ["tray.serviceRestart"] = "Restart service …",
        ["tray.hideIcon"] = "Hide icon",
        ["tray.quit"] = "Quit",

        // the version (SETUP-07)
        ["version"] = "Version {0} · {1}",
        ["version.local"] = "A local build gets no updates.",

        // the title bar (DESK-03)
        ["caption.minimise"] = "Minimise",
        ["caption.maximise"] = "Maximise",
        ["caption.restore"] = "Restore",
        ["caption.close"] = "Close",

        // the menu of the program in the menu bar of macOS (DESK-03)
        ["menu.about"] = "About {0}",
        ["menu.settings"] = "Settings …",
        ["menu.hide"] = "Hide {0}",
        ["menu.hideOthers"] = "Hide Others",
        ["menu.showAll"] = "Show All",
        ["menu.quit"] = "Quit {0}",

        // the menu (DESK-04)
        ["nav.fold"] = "Fold the menu",
        ["nav.unfold"] = "Open the menu",
        ["nav.about"] = "About {0}",
        ["nav.settings"] = "Settings",
        ["nav.update"] = "Update to {0}",
        ["nav.updateAvailable"] = "Update to {0} available",

        // Info (TRAY-05)
        ["info.title"] = "Info",
        ["info.open"] = "Open",
        ["info.logFolder"] = "Log folder",
        ["info.close"] = "Close",

        // the setup (SETUP-01, SETUP-02, SETUP-04)
        ["setup.mode.setup"] = "Setup",
        ["setup.mode.update"] = "Update",
        ["setup.mode.uninstall"] = "Uninstall",
        ["setup.next"] = "Next",
        ["setup.back"] = "Back",
        ["setup.cancel"] = "Cancel",
        ["setup.install"] = "Install",
        ["setup.update"] = "Update",
        ["setup.uninstall"] = "Uninstall",
        ["setup.done"] = "Done",
        ["setup.welcome"] = "Welcome",
        ["setup.role"] = "Role",
        ["setup.connect"] = "Connect",
        ["setup.options"] = "Options",
        ["setup.progress.setup"] = "Installing …",
        ["setup.progress.update"] = "Updating …",
        ["setup.progress.uninstall"] = "Removing …",
        ["setup.finish.setup"] = "{0} is ready",
        ["setup.finish.update"] = "{0} is up to date",
        ["setup.finish.uninstall"] = "{0} was removed",
        ["setup.failed.setup"] = "The installation failed",
        ["setup.failed.update"] = "The update failed",
        ["setup.failed.uninstall"] = "The uninstall failed",
        ["setup.startNow"] = "Start {0} now",
        ["setup.uninstallTitle"] = "Remove {0}",
        ["setup.deleteData"] = "Also delete my data",
        ["setup.deleteData.text"] = "Settings, logs and what the program stored on this computer. Without the tick they stay for a later installation.",
        ["setup.updateText"] = "Installed is {0}, this setup brings {1}. The settings are kept.",
        ["setup.option.autostart"] = "Start at sign-in",
        ["setup.option.shortcut"] = "Shortcut on the desktop",
        ["setup.option.updates"] = "Install updates automatically",
        ["setup.step.done"] = "Done",
        ["setup.step.running"] = "Running",
        ["setup.step.waiting"] = "Waiting",
        ["setup.step.failed"] = "Failed",
        ["setup.error"] = "Something is missing",

        // copying a value (AGENT-02)
        ["copy"] = "Copy",
        ["copy.named"] = "Copy {0}",
        ["copied"] = "Copied",
        ["month.previous"] = "Previous month",
        ["month.next"] = "Next month",

        // the ribbon, the backstage and the status bar of a document program
        ["ribbon.name"] = "Ribbon",
        ["ribbon.tabs"] = "Ribbon tabs",
        ["ribbon.file"] = "File",
        ["ribbon.fileKeyTip"] = "F",
        ["ribbon.collapse"] = "Collapse the ribbon",
        ["ribbon.pin"] = "Pin the ribbon",
        ["ribbon.launcher"] = "More options: {0}",
        ["ribbon.more"] = "More",
        ["ribbon.previous"] = "Previous row",
        ["ribbon.next"] = "Next row",
        ["ribbon.automatic"] = "Automatic",
        ["ribbon.moreColors"] = "More colours …",
        ["ribbon.shortcut.collapse"] = "Ctrl+F1",
        ["backstage.back"] = "Back",
        ["status.name"] = "Status bar",
        ["status.zoomIn"] = "Zoom in",
        ["status.zoomOut"] = "Zoom out",
        ["status.zoom"] = "Zoom",
        ["status.zoomLevel"] = "Zoom level",
        ["status.percent"] = "{0}%",

        // the pages of a program: the search and the empty table of a list, the pager under it (DESK-12)
        ["list.search"] = "Search",
        ["list.empty"] = "No entries",
        ["pager.range"] = "{0}–{1} of {2}",
        ["pager.position"] = "Page {0} of {1}",
        ["pager.previous"] = "Previous page",
        ["pager.next"] = "Next page",

        // the details beside a list (DESK-15)
        ["detail.open"] = "Open",
        ["detail.close"] = "Close details",
        ["detail.keys"] = "F6 goes between the list and the details",

        // the setting of the language (DESK-08, MatLanguageRow)
        ["language.title"] = "Language",
        ["language.description"] = "The language of the program.",
        ["language.system"] = "Like the system ({0})",
        ["language.restart"] = "Takes effect after a restart.",
        ["language.restartNow"] = "Restart now",
        // fields and colours (Forms/)
        ["form.color"] = "Colour",
        ["form.gradient"] = "Gradient",
        ["form.fill"] = "Fill",
        ["form.wheel"] = "Hue and saturation",
        ["form.light"] = "Brightness",
        ["form.hex"] = "Colour in digits",
        ["form.take"] = "Take from the screen",
        ["form.stops"] = "Colours of the gradient",
        ["form.stop"] = "Chosen colour",
        ["form.stopPlace"] = "Position",
        ["form.stopRemove"] = "Remove colour",
        ["form.angle"] = "Direction",
        ["form.gradientHint"] = "Click the bar to add a colour.",
        ["form.ready"] = "Templates",
        ["form.nothing"] = "Nothing found.",

        // a chart (MatChart)
        ["chart.table"] = "Show as table",
        ["chart.chart"] = "Show as chart",
        ["chart.partial"] = "in progress",
        ["chart.empty"] = "No values",
        ["chart.category"] = "Category",
        ["chart.keys"] = "The arrow keys go through the values.",
        ["chart.thousand"] = "{0} k",
        ["chart.million"] = "{0} m",
        ["chart.billion"] = "{0} bn",
    };

    private static readonly Dictionary<string, string> De = new(StringComparer.Ordinal)
    {
        ["state.running"] = "Läuft",
        ["state.waiting"] = "Wartet",
        ["state.stopped"] = "Gestoppt",
        ["state.notSetUp"] = "Nicht eingerichtet",
        ["state.tooltip"] = "{0}: {1}",

        ["tray.open"] = "{0} öffnen",
        ["tray.info"] = "Info …",
        ["tray.setUp"] = "Einrichten …",
        ["tray.settings"] = "Einstellungen …",
        ["tray.logFolder"] = "Log-Ordner öffnen",
        ["tray.installUpdate"] = "Update installieren …",
        ["tray.serviceStart"] = "Dienst starten …",
        ["tray.serviceStop"] = "Dienst beenden …",
        ["tray.serviceRestart"] = "Dienst neu starten …",
        ["tray.hideIcon"] = "Symbol ausblenden",
        ["tray.quit"] = "Beenden",

        ["version"] = "Version {0} · {1}",
        ["version.local"] = "Ein lokaler Build bekommt keine Updates.",

        ["caption.minimise"] = "Minimieren",
        ["caption.maximise"] = "Maximieren",
        ["caption.restore"] = "Wiederherstellen",
        ["caption.close"] = "Schließen",

        ["menu.about"] = "Über {0}",
        ["menu.settings"] = "Einstellungen …",
        ["menu.hide"] = "{0} ausblenden",
        ["menu.hideOthers"] = "Andere ausblenden",
        ["menu.showAll"] = "Alle einblenden",
        ["menu.quit"] = "{0} beenden",

        ["nav.fold"] = "Menü einklappen",
        ["nav.unfold"] = "Menü ausklappen",
        ["nav.about"] = "Über {0}",
        ["nav.settings"] = "Einstellungen",
        ["nav.update"] = "Update auf {0}",
        ["nav.updateAvailable"] = "Update auf {0} verfügbar",

        ["info.title"] = "Info",
        ["info.open"] = "Öffnen",
        ["info.logFolder"] = "Log-Ordner",
        ["info.close"] = "Schließen",

        ["setup.mode.setup"] = "Einrichtung",
        ["setup.mode.update"] = "Update",
        ["setup.mode.uninstall"] = "Deinstallation",
        ["setup.next"] = "Weiter",
        ["setup.back"] = "Zurück",
        ["setup.cancel"] = "Abbrechen",
        ["setup.install"] = "Installieren",
        ["setup.update"] = "Aktualisieren",
        ["setup.uninstall"] = "Deinstallieren",
        ["setup.done"] = "Fertig",
        ["setup.welcome"] = "Willkommen",
        ["setup.role"] = "Rolle",
        ["setup.connect"] = "Verbinden",
        ["setup.options"] = "Optionen",
        ["setup.progress.setup"] = "Installiere …",
        ["setup.progress.update"] = "Aktualisiere …",
        ["setup.progress.uninstall"] = "Entferne …",
        ["setup.finish.setup"] = "{0} ist bereit",
        ["setup.finish.update"] = "{0} ist aktuell",
        ["setup.finish.uninstall"] = "{0} wurde entfernt",
        ["setup.failed.setup"] = "Die Installation ist fehlgeschlagen",
        ["setup.failed.update"] = "Das Update ist fehlgeschlagen",
        ["setup.failed.uninstall"] = "Die Deinstallation ist fehlgeschlagen",
        ["setup.startNow"] = "{0} jetzt starten",
        ["setup.uninstallTitle"] = "{0} entfernen",
        ["setup.deleteData"] = "Auch meine Daten löschen",
        ["setup.deleteData.text"] = "Einstellungen, Protokolle und was das Programm auf diesem Computer gespeichert hat. Ohne Haken bleiben sie für eine spätere Installation erhalten.",
        ["setup.updateText"] = "Installiert ist {0}, dieses Setup bringt {1}. Die Einstellungen bleiben erhalten.",
        ["setup.option.autostart"] = "Bei der Anmeldung starten",
        ["setup.option.shortcut"] = "Verknüpfung auf dem Desktop",
        ["setup.option.updates"] = "Updates automatisch installieren",
        ["setup.step.done"] = "Erledigt",
        ["setup.step.running"] = "Läuft",
        ["setup.step.waiting"] = "Wartet",
        ["setup.step.failed"] = "Fehlgeschlagen",
        ["setup.error"] = "Etwas fehlt",

        ["copy"] = "Kopieren",
        ["copy.named"] = "{0} kopieren",
        ["copied"] = "Kopiert",
        ["month.previous"] = "Voriger Monat",
        ["month.next"] = "Nächster Monat",

        ["ribbon.name"] = "Menüband",
        ["ribbon.tabs"] = "Registerkarten des Menübands",
        ["ribbon.file"] = "Datei",
        ["ribbon.fileKeyTip"] = "D",
        ["ribbon.collapse"] = "Menüband reduzieren",
        ["ribbon.pin"] = "Menüband anheften",
        ["ribbon.launcher"] = "Weitere Optionen: {0}",
        ["ribbon.more"] = "Mehr",
        ["ribbon.previous"] = "Vorherige Zeile",
        ["ribbon.next"] = "Nächste Zeile",
        ["ribbon.automatic"] = "Automatisch",
        ["ribbon.moreColors"] = "Weitere Farben …",
        ["ribbon.shortcut.collapse"] = "Strg+F1",
        ["backstage.back"] = "Zurück",
        ["status.name"] = "Statusleiste",
        ["status.zoomIn"] = "Vergrößern",
        ["status.zoomOut"] = "Verkleinern",
        ["status.zoom"] = "Zoom",
        ["status.zoomLevel"] = "Zoomfaktor",
        ["status.percent"] = "{0} %",

        ["list.search"] = "Suchen",
        ["list.empty"] = "Keine Einträge",
        ["pager.range"] = "{0}–{1} von {2}",
        ["pager.position"] = "Seite {0} von {1}",
        ["pager.previous"] = "Vorherige Seite",
        ["pager.next"] = "Nächste Seite",

        ["detail.open"] = "Öffnen",
        ["detail.close"] = "Details schließen",
        ["detail.keys"] = "F6 wechselt zwischen Liste und Details",

        ["language.title"] = "Sprache",
        ["language.description"] = "Die Sprache des Programms.",
        ["language.system"] = "Wie das System ({0})",
        ["language.restart"] = "Gilt nach einem Neustart.",
        ["language.restartNow"] = "Jetzt neu starten",
        // fields and colours (Forms/)
        ["form.color"] = "Farbe",
        ["form.gradient"] = "Verlauf",
        ["form.fill"] = "Füllung",
        ["form.wheel"] = "Farbton und Sättigung",
        ["form.light"] = "Helligkeit",
        ["form.hex"] = "Farbe in Ziffern",
        ["form.take"] = "Vom Bildschirm aufnehmen",
        ["form.stops"] = "Farben des Verlaufs",
        ["form.stop"] = "Gewählte Farbe",
        ["form.stopPlace"] = "Position",
        ["form.stopRemove"] = "Farbe entfernen",
        ["form.angle"] = "Richtung",
        ["form.gradientHint"] = "Klick auf den Balken fügt eine Farbe hinzu.",
        ["form.ready"] = "Vorlagen",
        ["form.nothing"] = "Nichts gefunden.",

        ["chart.table"] = "Als Tabelle zeigen",
        ["chart.chart"] = "Als Diagramm zeigen",
        ["chart.partial"] = "laufend",
        ["chart.empty"] = "Keine Werte",
        ["chart.category"] = "Kategorie",
        ["chart.keys"] = "Die Pfeiltasten gehen durch die Werte.",
        ["chart.thousand"] = "{0} Tsd.",
        ["chart.million"] = "{0} Mio.",
        ["chart.billion"] = "{0} Mrd.",
    };

    /// <summary>The texts in English, by key.</summary>
    public static IReadOnlyDictionary<string, string> English => En;

    /// <summary>The texts in German, by key.</summary>
    public static IReadOnlyDictionary<string, string> German => De;

    /// <summary>"de" or "en" to override the choice by the system (a setting of the program); null follows <see cref="CultureInfo.CurrentUICulture"/>.</summary>
    public static string? Language { get; set; }

    /// <summary>True when the texts are German.</summary>
    public static bool IsGerman => ChoosesGerman(Language, CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.CurrentUICulture);

    /// <summary>The choice: the language of the setting when there is one, else German for a German user interface (<c>de</c>, <c>de-AT</c> ...) and English for every other.</summary>
    public static bool ChoosesGerman(string? language, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return (language ?? culture.TwoLetterISOLanguageName).Equals("de", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The text of a key in the language in force.</summary>
    public static string Get(string key) => (IsGerman ? De : En).TryGetValue(key, out var text) ? text : throw new KeyNotFoundException($"MatText has no text {key}.");

    /// <summary>The text of a key with its values filled in (numbers in the invariant culture).</summary>
    public static string Format(string key, params object?[] values) => string.Format(CultureInfo.InvariantCulture, Get(key), values);

    /// <summary>
    /// A whole number as the program writes it (<c>1.204</c> in German, <c>1,204</c> in English): in the formats of the program (<see cref="MatLanguage.Culture"/>) while they are of the language of
    /// the texts, else in those of that language, so that a sentence never mixes the two.
    /// </summary>
    public static string Number(long value)
    {
        var culture = MatLanguage.Culture;
        var isGerman = culture.TwoLetterISOLanguageName.Equals("de", StringComparison.OrdinalIgnoreCase);
        return value.ToString("N0", isGerman == IsGerman ? culture : CultureInfo.GetCultureInfo(IsGerman ? "de-DE" : "en-US"));
    }
}
