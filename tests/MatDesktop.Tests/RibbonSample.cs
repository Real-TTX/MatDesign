using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace MatDesktop.Tests;

/// <summary>
/// The sample of the ribbon tests and pictures: a word processor's ribbon in German (Start like an office program's, Einfügen, Layout, Ansicht and the contextual tab Tabelle), a window with
/// the title bar, the quick access, the ribbon, a page and the status bar, and a backstage. Fixed sample data only (DESKTOP.md, section 6).
/// </summary>
internal static class RibbonSample
{
    public const string App = "Writer";

    public const string Document = "Quartalsbericht.docx";

    /// <summary>The colours of the palette: the document's, data like a swatch (never colours of the theme).</summary>
    public static readonly string[] Palette =
    [
        "#c00000", "#ff0000", "#ffc000", "#ffff00", "#92d050", "#00b050", "#00b0f0", "#0070c0", "#002060", "#7030a0",
        "#ffffff", "#f2f2f2", "#d9d9d9", "#bfbfbf", "#a6a6a6", "#808080", "#595959", "#404040", "#262626", "#000000",
    ];

    public static MatRibbonDefinition Definition()
    {
        var definition = new MatRibbonDefinition();
        definition.Add(Start(), Insert(), Layout(), View(), Table());
        return definition;
    }

    private static MatRibbonTab Start()
    {
        var clipboard = new MatRibbonGroup("clipboard", "Zwischenablage") { Icon = "paste", ShrinkOrder = 2, Launcher = () => { } }.Add(
            new MatRibbonSplitButton("paste", "Einfügen", "paste", () => { },
                new MatRibbonButton("paste-keep", "Ursprüngliche Formatierung beibehalten", "paste"),
                new MatRibbonButton("paste-text", "Nur den Text übernehmen", "type"),
                new MatRibbonSeparator(),
                new MatRibbonButton("paste-special", "Inhalte einfügen …") { Shortcut = "Strg+Alt+V" })
            { Size = MatRibbonSize.Large, MinSize = MatRibbonSize.Large, Shortcut = "Strg+V", ToolTip = "Fügt den Inhalt der Zwischenablage ein." },
            new MatRibbonButton("cut", "Ausschneiden", "cut") { Shortcut = "Strg+X" },
            new MatRibbonButton("copy", "Kopieren", "copy") { Shortcut = "Strg+C" },
            new MatRibbonToggle("format-painter", "Format übertragen", "format-painter") { ToolTip = "Übernimmt das Format der Auswahl für den nächsten Text, den Sie markieren." });

        var font = new MatRibbonGroup("font", "Schriftart") { Icon = "type", ShrinkOrder = 3, Launcher = () => { } }.Add(
            new MatRibbonStack("font-rows",
                new MatRibbonRow("font-row-1",
                    new MatRibbonComboBox("font-name", "Schriftart", ["Aptos", "Calibri", "Cambria", "Georgia", "Segoe UI"]) { Text = "Aptos", IsEditable = true, Width = 132 },
                    new MatRibbonComboBox("font-size", "Schriftgrad", ["8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36", "48", "72"]) { Text = "11", IsEditable = true, Width = 64 },
                    new MatRibbonButton("font-grow", "Schriftgrad vergrößern", "font-grow") { Shortcut = "Strg+>" },
                    new MatRibbonButton("font-shrink", "Schriftgrad verkleinern", "font-shrink") { Shortcut = "Strg+<" },
                    new MatRibbonMenuButton("change-case", "Groß-/Kleinschreibung", "change-case",
                        new MatRibbonButton("case-sentence", "Ersten Buchstaben im Satz großschreiben"),
                        new MatRibbonButton("case-lower", "kleinbuchstaben"),
                        new MatRibbonButton("case-upper", "GROSSBUCHSTABEN")),
                    new MatRibbonButton("clear-format", "Alle Formatierungen löschen", "clear-format")),
                new MatRibbonRow("font-row-2",
                    new MatRibbonToggle("bold", "Fett", "bold") { Shortcut = "Strg+Umschalt+F", KeyTip = "1" },
                    new MatRibbonToggle("italic", "Kursiv", "italic") { Shortcut = "Strg+Umschalt+K", KeyTip = "2" },
                    new MatRibbonToggle("underline", "Unterstrichen", "underline") { Shortcut = "Strg+Umschalt+U", KeyTip = "3" },
                    new MatRibbonToggle("strikethrough", "Durchgestrichen", "strikethrough"),
                    new MatRibbonToggle("subscript", "Tiefgestellt", "subscript") { Shortcut = "Strg+#" },
                    new MatRibbonToggle("superscript", "Hochgestellt", "superscript") { Shortcut = "Strg++" },
                    new MatRibbonSeparator(),
                    new MatRibbonColorPicker("highlight", "Texthervorhebungsfarbe", "highlight", Palette.Take(10)) { Color = "#ffff00", AutomaticLabel = "Keine Farbe" },
                    new MatRibbonColorPicker("font-color", "Schriftfarbe", "font-colour", Palette) { Color = "#c00000", AutomaticLabel = "Automatisch", MoreColors = () => { } })));

        var paragraph = new MatRibbonGroup("paragraph", "Absatz") { Icon = "align-left", ShrinkOrder = 3, Launcher = () => { } }.Add(
            new MatRibbonStack("paragraph-rows",
                new MatRibbonRow("paragraph-row-1",
                    new MatRibbonSplitButton("bullets", "Aufzählungszeichen", "list"),
                    new MatRibbonSplitButton("numbering", "Nummerierung", "list-ordered"),
                    new MatRibbonButton("outdent", "Einzug verkleinern", "outdent"),
                    new MatRibbonButton("indent", "Einzug vergrößern", "indent"),
                    new MatRibbonSeparator(),
                    new MatRibbonButton("sort", "Sortieren", "sort-asc"),
                    new MatRibbonToggle("marks", "Alle anzeigen", "pilcrow") { Shortcut = "Strg+*", ToolTip = "Zeigt Absatzmarken und andere ausgeblendete Formatierungssymbole." }),
                new MatRibbonRow("paragraph-row-2",
                    new MatRibbonToggle("align-left", "Linksbündig", "align-left") { GroupName = "align", IsChecked = true, Shortcut = "Strg+L" },
                    new MatRibbonToggle("align-center", "Zentriert", "align-center") { GroupName = "align", Shortcut = "Strg+E" },
                    new MatRibbonToggle("align-right", "Rechtsbündig", "align-right") { GroupName = "align", Shortcut = "Strg+R" },
                    new MatRibbonToggle("align-justify", "Blocksatz", "align-justify") { GroupName = "align", Shortcut = "Strg+B" },
                    new MatRibbonSeparator(),
                    new MatRibbonMenuButton("line-spacing", "Zeilen- und Absatzabstand", "line-spacing",
                        new MatRibbonToggle("spacing-1", "1,0") { GroupName = "spacing" },
                        new MatRibbonToggle("spacing-115", "1,15") { GroupName = "spacing", IsChecked = true },
                        new MatRibbonToggle("spacing-15", "1,5") { GroupName = "spacing" },
                        new MatRibbonToggle("spacing-2", "2,0") { GroupName = "spacing" }),
                    new MatRibbonColorPicker("shading", "Schattierung", "fill", Palette) { AutomaticLabel = "Keine Farbe" },
                    new MatRibbonMenuButton("borders", "Rahmen", "borders",
                        new MatRibbonButton("border-bottom", "Rahmenlinie unten"),
                        new MatRibbonButton("border-all", "Alle Rahmenlinien"),
                        new MatRibbonButton("border-none", "Kein Rahmen")))));

        var styles = new MatRibbonGroup("styles", "Formatvorlagen") { Icon = "template", ShrinkOrder = 1, Launcher = () => { } }.Add(
            new MatRibbonGallery("style-gallery", "Formatvorlagen", "template",
            [
                new MatRibbonGalleryEntry("normal", "Standard") { Sample = "AaBbCc" },
                new MatRibbonGalleryEntry("no-spacing", "Kein Leerraum") { Sample = "AaBbCc" },
                new MatRibbonGalleryEntry("heading-1", "Überschrift 1") { Sample = "AaBbCc", SampleSize = 17, SampleIsAccent = true },
                new MatRibbonGalleryEntry("heading-2", "Überschrift 2") { Sample = "AaBbCc", SampleSize = 15, SampleIsAccent = true },
                new MatRibbonGalleryEntry("title", "Titel") { Sample = "AaBb", SampleSize = 22 },
                new MatRibbonGalleryEntry("subtitle", "Untertitel") { Sample = "AaBbCc", SampleIsItalic = true },
                new MatRibbonGalleryEntry("quote", "Zitat") { Sample = "AaBbCc", SampleIsItalic = true },
                new MatRibbonGalleryEntry("strong", "Fett") { Sample = "AaBbCc", SampleIsBold = true },
            ])
            { SelectedId = "normal" });

        var editing = new MatRibbonGroup("editing", "Bearbeiten") { Icon = "search", ShrinkOrder = 0 }.Add(
            new MatRibbonSplitButton("find", "Suchen", "search", () => { },
                new MatRibbonButton("find-go", "Suchen", "search") { Shortcut = "Strg+F" },
                new MatRibbonButton("find-advanced", "Erweiterte Suche …"))
            { Shortcut = "Strg+F" },
            new MatRibbonButton("replace", "Ersetzen", "replace") { Shortcut = "Strg+H" },
            new MatRibbonMenuButton("select", "Markieren", "check-square",
                new MatRibbonButton("select-all", "Alles markieren") { Shortcut = "Strg+A" }));

        return new MatRibbonTab("start", "Start").Add(clipboard, font, paragraph, styles, editing);
    }

    private static MatRibbonTab Insert() => new MatRibbonTab("insert", "Einfügen").Add(
        new MatRibbonGroup("pages", "Seiten") { Icon = "file" }.Add(
            new MatRibbonButton("page-break", "Seitenumbruch", "page-break") { Size = MatRibbonSize.Large, Shortcut = "Strg+Eingabe" }),
        new MatRibbonGroup("tables", "Tabellen") { Icon = "table" }.Add(
            new MatRibbonMenuButton("table", "Tabelle", "table",
                new MatRibbonButton("table-insert", "Tabelle einfügen …", "table"),
                new MatRibbonButton("table-draw", "Tabelle zeichnen", "edit"))
            { Size = MatRibbonSize.Large }),
        new MatRibbonGroup("illustrations", "Illustrationen") { Icon = "image" }.Add(
            new MatRibbonButton("picture", "Bilder", "image") { Size = MatRibbonSize.Large },
            new MatRibbonMenuButton("shapes", "Formen", "shapes") { Size = MatRibbonSize.Large },
            new MatRibbonButton("chart", "Diagramm", "chart-column") { Size = MatRibbonSize.Large }),
        new MatRibbonGroup("links", "Links") { Icon = "link" }.Add(
            new MatRibbonButton("link", "Link", "link") { Size = MatRibbonSize.Large, Shortcut = "Strg+K" }),
        new MatRibbonGroup("comments", "Kommentare") { Icon = "comment" }.Add(
            new MatRibbonButton("comment", "Kommentar", "comment") { Size = MatRibbonSize.Large }),
        new MatRibbonGroup("header-footer", "Kopf- und Fußzeile") { Icon = "header" }.Add(
            new MatRibbonMenuButton("header", "Kopfzeile", "header"),
            new MatRibbonMenuButton("footer", "Fußzeile", "footer"),
            new MatRibbonMenuButton("page-number", "Seitenzahl", "page-number")),
        new MatRibbonGroup("text", "Text") { Icon = "text-box" }.Add(
            new MatRibbonButton("text-box", "Textfeld", "text-box") { Size = MatRibbonSize.Large },
            new MatRibbonButton("symbol", "Symbol", "symbol") { Size = MatRibbonSize.Large }));

    private static MatRibbonTab Layout() => new MatRibbonTab("layout", "Layout").Add(
        new MatRibbonGroup("page-setup", "Seite einrichten") { Icon = "file", Launcher = () => { } }.Add(
            new MatRibbonMenuButton("margins", "Seitenränder", "margins") { Size = MatRibbonSize.Large },
            new MatRibbonMenuButton("orientation", "Ausrichtung", "orientation") { Size = MatRibbonSize.Large },
            new MatRibbonMenuButton("columns", "Spalten", "columns") { Size = MatRibbonSize.Large },
            new MatRibbonMenuButton("breaks", "Umbrüche", "page-break")),
        new MatRibbonGroup("layout-paragraph", "Absatz") { Icon = "line-spacing", Launcher = () => { } }.Add(
            new MatRibbonNumber("indent-left", "Einzug links") { Icon = "indent", Unit = "cm", Decimals = 1, Step = 0.1, Maximum = 20 },
            new MatRibbonNumber("indent-right", "Einzug rechts") { Icon = "outdent", Unit = "cm", Decimals = 1, Step = 0.1, Maximum = 20 },
            new MatRibbonSeparator(),
            new MatRibbonNumber("space-before", "Abstand vor") { Unit = "pt", Maximum = 200, Step = 6 },
            new MatRibbonNumber("space-after", "Abstand nach") { Unit = "pt", Maximum = 200, Step = 6, Value = 8 }));

    private static MatRibbonTab View() => new MatRibbonTab("view", "Ansicht").Add(
        new MatRibbonGroup("show", "Anzeigen") { Icon = "eye" }.Add(
            new MatRibbonToggle("ruler", "Lineal", "ruler") { IsChecked = true },
            new MatRibbonToggle("gridlines", "Gitternetzlinien", "grid"),
            new MatRibbonToggle("navigation", "Navigationsbereich", "sidebar")),
        new MatRibbonGroup("zoom-group", "Zoom") { Icon = "zoom-in" }.Add(
            new MatRibbonButton("zoom", "Zoom", "zoom-in") { Size = MatRibbonSize.Large },
            new MatRibbonButton("zoom-100", "100 %", "search") { Size = MatRibbonSize.Large }),
        new MatRibbonGroup("custom", "Eigenes") { Icon = "sliders" }.Add(
            new MatRibbonCustom("word-count", "Wörter")));

    private static MatRibbonTab Table() => new MatRibbonTab("table-layout", "Tabelle") { Context = "table" }.Add(
        new MatRibbonGroup("rows-columns", "Zeilen und Spalten") { Icon = "row-insert" }.Add(
            new MatRibbonButton("row-above", "Darüber einfügen", "row-insert") { Size = MatRibbonSize.Large },
            new MatRibbonButton("column-left", "Links einfügen", "column-insert") { Size = MatRibbonSize.Large }),
        new MatRibbonGroup("merge", "Zusammenführen") { Icon = "merge-cells" }.Add(
            new MatRibbonButton("merge-cells", "Zellen verbinden", "merge-cells"),
            new MatRibbonButton("split-cells", "Zellen teilen", "split-cells")));

    /// <summary>The main window of a document program: the title bar with the quick access and the name of the document, the ribbon, a page on the background, the status bar, and the backstage over all of it but the title bar.</summary>
    public static (MatWindow Window, MatRibbon Ribbon, MatBackstage Backstage, MatStatusBar Status) Window(double width = 1320, double height = 520)
    {
        var definition = Definition();
        var quick = new MatQuickAccess(definition);
        quick.Add(new MatRibbonButton("save", "Speichern", "save") { Shortcut = "Strg+S" });
        quick.Add(new MatRibbonButton("undo", "Rückgängig", "undo") { Shortcut = "Strg+Z" });
        quick.Add(new MatRibbonButton("redo", "Wiederholen", "redo") { Shortcut = "Strg+Y", IsEnabled = false });
        var name = new TextBlock { Text = Document, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        var bar = new MatTitleBar
        {
            AppName = App,
            Logo = ThemeTests.Mark(64),
            ShowCaptionButtons = true,
            BrandWidth = 150,
            Center = new StackPanel { Orientation = Orientation.Horizontal, Children = { quick, name } },
        };
        var ribbon = new MatRibbon(definition) { CustomContent = c => MatStatusBar.Text("1.204 Wörter") };
        var status = new MatStatusBar();
        status.Left.Add(MatStatusBar.Text("Seite 2 von 5"));
        status.Left.Add(MatStatusBar.Action("1.204 Wörter", () => { }));
        status.Left.Add(MatStatusBar.Text("Deutsch (Deutschland)"));
        status.Right.Add(MatStatusBar.Text("Gespeichert"));

        var page = new Border
        {
            Width = 620,
            Margin = new Thickness(0, 24, 0, 0),
            Padding = new Thickness(64, 48),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            BorderThickness = new Thickness(1),
            Child = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = "Quartalsbericht", FontSize = 26, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                    new TextBlock { Text = "Im dritten Quartal sind die Bestellungen um zwölf Prozent gestiegen. Die neuen Filialen in Leipzig und Bremen tragen ein Drittel dazu bei.", TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    new TextBlock { Text = "Die Lieferzeiten blieben unter drei Tagen; die Reklamationen gingen leicht zurück.", TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                },
            },
        };
        page.Use(Border.BackgroundProperty, "Mat.Surface");
        page.Use(Border.BorderBrushProperty, "Mat.Border");

        var backstage = Backstage();
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto") };
        Grid.SetRow(ribbon, 1);
        var scroll = new ScrollViewer { Content = page };
        Grid.SetRow(scroll, 2);
        Grid.SetRow(status, 3);
        grid.Children.Add(bar);
        grid.Children.Add(ribbon);
        grid.Children.Add(scroll);
        grid.Children.Add(status);

        // the backstage covers everything under the title bar: the window can still be moved, maximised and closed
        Grid.SetRow(backstage, 1);
        Grid.SetRowSpan(backstage, 3);
        grid.Children.Add(backstage);
        ribbon.FileRequested += (_, e) => backstage.Open(byKeyboard: e.ByKeyboard);
        return (new MatWindow { Width = width, Height = height, Title = $"{Document} – {App}", Content = grid }, ribbon, backstage, status);
    }

    public static MatBackstage Backstage()
    {
        var backstage = new MatBackstage { AppName = App, Version = "1.0.0", Channel = MatVersion.Release };
        backstage.AddPage(new MatNavItem("file-new", "Neu", "Strg+N"), Page("Neu", "Ein leeres Dokument oder eine Vorlage."));
        backstage.AddPage(new MatNavItem("folder-open", "Öffnen", "Strg+O"), Page("Öffnen", "Zuletzt verwendet: Quartalsbericht.docx, Angebot Müller.docx, Protokoll 14.11.docx."));
        backstage.AddCommand(new MatNavItem("save", "Speichern", "Strg+S"), () => { });
        backstage.AddPage(new MatNavItem("save-as", "Speichern unter"), Page("Speichern unter", "Dieser PC oder die Cloud."));
        backstage.AddPage(new MatNavItem("print", "Drucken", "Strg+P"), Page("Drucken", "Drucker, Seiten, Kopien."));
        backstage.AddPage(new MatNavItem("export", "Exportieren"), Page("Exportieren", "Als PDF oder in einem anderen Format."));
        backstage.AddPage(new MatNavItem("user", "Konto"), Page("Konto", "Angemeldet als Anna."), lower: true);
        backstage.AddPage(new MatNavItem("settings", "Optionen"), Page("Optionen", "Die Einstellungen des Programms."), lower: true);
        return backstage;
    }

    private static Control Page(string title, string text) => new StackPanel
    {
        Spacing = 8,
        MaxWidth = 720,
        HorizontalAlignment = HorizontalAlignment.Left,
        Children =
        {
            new TextBlock { Text = title }.Themed("MatText.PageTitle"),
            new TextBlock { Text = text }.Themed("MatText.Muted"),
        },
    };
}
