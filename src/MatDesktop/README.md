# MatDesktop

The toolkit for the desktop programs of the Mat apps: what MatUi is for a web page, MatDesktop is for a program with windows, a tray and a setup, or a document with a ribbon, written with
Avalonia 11 (11.3.22) on .NET 10. It implements the rules `DESK`, `TRAY`, `SETUP` and `AGENT` of the rulebook; [docs/DESKTOP.md](../../docs/DESKTOP.md) says what each
rule means in practice. It is not part of the site or its image: this folder is where it is built and tested (`tests/MatDesktop.Tests`), and programs copy it.

## What is in it

| Part | Files | Rules |
| --- | --- | --- |
| The tokens of `matui.tokens.css` as C#: colours in light and dark, sizes, type, motion, the rules of the accent | `Tokens/MatTokens.g.cs` (generated) | `DESK-02` |
| Colour maths like the CSS (OKLab `color-mix`, a tint with transparency, WCAG contrast) and the palette of one mode for one accent | `Tokens/MatColor.cs`, `Tokens/MatPalette.cs` | `DESK-02`, `IDENT-01` |
| The theme: Fluent in the colours of MatUi, a brush per token, the sizes, the control themes, System / Light / Dark | `MatTheme.cs`, `Themes/Controls.axaml` | `DESK-02`, `COLOR-08`, `A11Y-01` |
| Every icon of the sprite as a geometry, and the control that strokes it (or fills it: `IsFilled`) | `Themes/MatIcons.axaml` (generated), `Controls/MatIcon.cs` | `DESK-09` |
| Every icon of the sprite as plain segments for a program without Avalonia (WinForms) | `Tokens/MatIconPaths.g.cs` (generated) | `DESK-09`, `AGENT-05` |
| The window, the title bar with the caption buttons of the system (the traffic lights of macOS in its middle), the menu that folds to a rail | `Controls/MatWindow.cs`, `MatTitleBar.cs`, `MatNav.cs`, `Windows/MatMac.cs` | `DESK-03`, `DESK-04` |
| The menu as data: groups with a title, entries with a count, what stands below the line (what a web app could draw too) | `MatNavModel.cs` (only System), `Controls/MatNav.cs` | `DESK-13`, `DESK-07` |
| The page of a program: title, sentence, message, toolbar, content, actions at the left and the pager at the right | `Controls/MatPage.cs`, `MatInfoBar.cs`, `MatActionBar.cs` | `DESK-12`, `FORM-01` |
| The list: search and filters, the table in a card, the pager, the three joined for a list in memory | `Controls/MatListToolbar.cs`, `MatTable.cs`, `MatPager.cs`, `MatEntryList.cs` | `DESK-12`, `LIST-02`, `LIST-06`, `COLOR-08` |
| A list with the details of the chosen entry beside it: the two columns, the pane with its head and its sections | `Controls/MatMasterDetail.cs`, `MatDetailPane.cs` | `DESK-15`, `LIST-20` |
| Bars, lines and a ring with the same numbers as a table | `Controls/MatChart.cs`, `MatChartPlot.cs` | `COLOR-04`, `A11Y-10` |
| The sign-in at a server in the browser, and the store of the key it gives (DPAPI on Windows, the keychain on macOS) | `Client/MatDeviceClient.cs`, `MatTokenStore.cs` (only System) | `DESK-14` |
| The fields of a form with the error at its field, on the tab that opens for it | `Controls/MatFormFields.cs` | `DESK-12`, `FORM-03` |
| What changes something that is being edited: a form as data and the view that draws it (sliders, numbers, choices, tiles, long lists with a search, colours with a wheel and gradients), its small parts for a row of options, pictures and icons that come from elsewhere, and orders to somebody who works slower than one drags | `Forms/MatFormModel.cs`, `MatHsv.cs`, `MatGradient.cs`, `MatOrders.cs` (only System), `Forms/MatFormView.cs`, `MatOptions.cs`, `MatColorPane.cs`, `MatPickList.cs`, `MatPictures.cs`, `MatSprite.cs` and the controls beside them | `DESK-02`, `DESK-08`, `A11Y-01` |
| A state as a pill, a figure as a tile, an empty state, an icon with its word, a spinner; the tones they share | `Controls/MatStatePill.cs`, `MatEmptyState.cs`, `MatIconLabel.cs`, `MatSpinner.cs` | `TABLE-03`, `COLOR-04` |
| The menu of the program in the menu bar of macOS (About, the settings, hide, quit) | `MatAppMenu.cs` | `DESK-03`, `DESK-08` |
| Where a window starts: where it was, or centred when that lies outside the screens connected now; maximised or full screen again | `Windows/MatWindowPlacement.cs`, `Controls/MatWindow.cs` | `DESK-06` |
| Setting rows, form fields, facts, a value to copy, the state as a dot and a word | `Controls/MatSettingRow.cs`, `MatFacts.cs`, `MatCopyField.cs`, `MatStateDot.cs`, `MatState.cs` | `DESK-04`, `TRAY-02`, `COLOR-04`, `AGENT-02` |
| The version, the texts in English and German, the language of the program (the choice, the pairs `T(de, en)` and `{mat:T de, en}`, the setting row, the restart) | `MatVersion.cs`, `MatText.cs`, `MatLanguage.cs`, `MatRestart.cs`, `Controls/MatLanguageRow.cs` | `SETUP-07`, `DESK-08` |
| A script that has to outlive the program (an update on a Mac) | `MatDetached.cs` (only System) | `SETUP-06`, `DESK-01` |
| A start on a Mac whose display sleeps: wait for it, and postpone an automatic update | `MatDisplay.cs` (only System) | `DESK-01`, `SETUP-06` |
| The tray: the menu in the order of the rule, the icons with the dot of the state, the clicks, a notification of its own, the Info window | `Tray/MatTrayMenu.cs`, `MatTray.cs`, `MatTrayHost.cs`, `MatTrayIcons.cs`, `MatNotification.cs`, `Windows/MatInfoWindow.cs` | `TRAY-01` … `TRAY-05` |
| The header and the footer of a dialog (Info, the setup, a program's own dialogs) | `Windows/MatDialogChrome.cs` | `SETUP-01`, `SETUP-07`, `AGENT-05` |
| The setup window for Setup, Update and Uninstall, its steps as building blocks | `Setup/MatSetupWindow.cs`, `MatSetupStep.cs` | `SETUP-01`, `SETUP-02`, `SETUP-04`, `SETUP-07` |
| One instance per user session (a named mutex and a named pipe; .NET makes them a lock file and a Unix socket on macOS, a short path in a folder of the user; on Linux a lock on a file beside the socket, per desktop) | `MatSingleInstance.cs` | `DESK-05` |
| The definition of a ribbon, free of any user interface (tabs, groups, items, their state, the order in which groups shrink, the key tips): what a web app could draw too | `Ribbon/MatRibbonModel.cs` (only System) | `DESK-11` |
| The ribbon of a document program, drawn from the definition; the quick access of the title bar | `Ribbon/MatRibbon.cs`, `MatRibbonViews.cs`, `MatQuickAccess.cs` | `DESK-11`, `DESK-07`, `COLOR-08` |
| The backstage behind the file tab (the version at its foot opens About) and the status bar with the zoom | `Controls/MatBackstage.cs`, `MatStatusBar.cs` | `DESK-11`, `SETUP-07` |

`Tokens/MatTokens.g.cs`, `Themes/MatIcons.axaml` and `Tokens/MatIconPaths.g.cs` are written by `node tools/desktop.js` from `src/MatUi/wwwroot/css/matui.tokens.css` and
`src/MatUi/wwwroot/img/matui-icons.svg`; never edit them, change the CSS or the sprite and run the script (CI fails when they are stale). An icon the sprite lacks is
added to the sprite first (`tools/icons.js`), never drawn here.

**The sizes are those of MatUi's compact density with a mouse** (`data-density="compact"` with `pointer: fine`): controls 34 px, body type 14 px, the radii and the
spacing of the tokens. A desktop window is used with a mouse; the touch sizes of the web (44 px) do not apply.

**No colour schemes yet**: `data-scheme` (paper, contrast, oled, `COLOR-09`) is not part of MatDesktop 0.4; the accent text keeps all of the accent, as in the standard look.

## Use it in a program

1. Copy it: `node tools/matdesktop-copy.js <folder of the program's project>` (in MatDesign). Every file gets the first line
   `// MatDesktop 0.10.2 – a copy from MatDesign, do not edit here` (an XML comment in an `.axaml` file), `MatDesktop/matdesktop.version` lists the SHA-256 of each file,
   and the files of an older copy that the package no longer has are removed. The project needs `Avalonia`, `Avalonia.Themes.Fluent` and `Avalonia.Desktop` (the tool says so when they
   are missing) and `ImplicitUsings`. Never edit a copy: change MatDesktop here and copy again.

   **A program of two projects**, a core without a user interface that the program references, copies it in two parts, so that no type is in both assemblies (the compiler would warn, `CS0436`):

   ```
   node tools/matdesktop-copy.js <repo>/src/Example.Core --client        # Client/*.cs, a form as data and MatDesktopInfo.cs: only System, no package
   node tools/matdesktop-copy.js <repo>/src/Example --no-client          # everything else
   ```

   Together they are the whole package; run both with the same MatDesign, each folder has its own `matdesktop.version`. A program that had the whole copy loses the two parts of the core with `--no-client`.
2. Install the theme in `Application.Initialize`, with the app's accent from `matui.apps.css` (`IDENT-01`):

   ```csharp
   public override void Initialize() =>
       MatTheme.Install(this, new MatThemeOptions("#295cff", Appearance: settings.Appearance));
   ```

   `MatThemeOptions.Icon` (or `MatWindow.DefaultIcon`) is the icon of every window, the setup and Info included, so that no window has to set it.
   `MatTheme.SetAppearance(MatAppearance.System | Light | Dark)` switches later (the setting "Appearance", `DESK-02`). An app that sets its own text colours passes them
   (`OnAccent`, `AccentText`, as `--mat-app-on-accent` and `--mat-app-accent-text` of `matui.apps.css`).
3. Windows derive from `MatWindow`. Colours are `{DynamicResource Mat.Surface}` and never a literal (`DESK-02`); the named looks are control themes:
   `Theme="{DynamicResource MatButton.Primary}"` (in code `button.Themed("MatButton.Primary")`).
4. In `Main`, right before the start of Avalonia, and in the check that installs updates on its own (`MatDisplay`, a Mac whose display sleeps):

   ```csharp
   MatDisplay.WaitUntilOn(args);
   return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);

   private static async Task CheckInBackgroundAsync()
   {
       if (MatDisplay.PostponeUntilOn(CheckInBackgroundAsync)) return;
   ```

### The keys of the theme

| Kind | Keys |
| --- | --- |
| A brush per colour token (light and dark) | `--mat-surface-2` is `Mat.Surface2`, its colour `Mat.Surface2.Color`: `Mat.Bg`, `Mat.Bg2`, `Mat.Surface`, `Mat.Surface2`, `Mat.Surface3`, `Mat.Glass`, `Mat.NavBg`, `Mat.Overlay`, `Mat.Border`, `Mat.BorderStrong`, `Mat.Text`, `Mat.TextMuted`, `Mat.TextFaint`, `Mat.Danger`, `Mat.DangerBg`, `Mat.DangerText`, `Mat.OnDanger`, `Mat.Thumb`, `Mat.Success`, `Mat.SuccessBg`, `Mat.SuccessText`, `Mat.Warning`, `Mat.WarningBg`, `Mat.WarningText`, `Mat.Info`, `Mat.InfoBg`, `Mat.InfoText`, `Mat.ScrollThumb`, and of the accent `Mat.Accent`, `Mat.AccentHover`, `Mat.AccentActive`, `Mat.AccentSoft`, `Mat.AccentSoftStrong`, `Mat.AccentText`, `Mat.OnAccent`, `Mat.FocusRing`, `Mat.Selection` (`MatTheme.KeyOf(token)`) |
| Derived by MatDesktop | `Mat.DangerLine` (the line of a danger button); `Mat.CaptionCloseHover` and `Mat.CaptionCloseHoverGlyph` (the red close button of Windows, the one literal colour, with its reason in `MatTitleBar`) |
| Fluent's own | `SystemAccentColor` (by the palette), the `TextControl*`, `ComboBox*`, `ToggleSwitch*` and `CheckBox*` brushes, the flyouts and menus (`FlyoutPresenterBackground`, `FlyoutBorderThemeBrush`, `MenuFlyoutPresenter*`, `MenuFlyoutItem*`: the surface with a hairline, an item tinted under the pointer), `ControlCornerRadius`, `TextControlThemeMinHeight` |
| Sizes | `Mat.RadiusXs`, `Mat.RadiusSm`, `Mat.Radius`, `Mat.RadiusLg`, `Mat.RadiusXl`, `Mat.RadiusPill` (`CornerRadius`); `Mat.Space1` … `Mat.Space12` (numbers) and `Mat.Space4.All` (`Thickness`); `Mat.ControlHeight` (34), `Mat.ControlHeightSm`, `Mat.ControlHeightLg`; `Mat.FocusRingWidth` |
| Type | `Mat.FontSize` (14), `Mat.FontSizeXs` … `Mat.FontSize3xl`; `Mat.Font` (Segoe UI Variable on Windows, the system font on macOS, the one of the desktop on Linux: `MatFonts`) and `Mat.Mono` (`FontFamily`) |
| Control themes | the default `Button` (MatUi's secondary button), `MatButton.Primary`, `.Danger`, `.Warning` (a state that needs attention and the button that ends it: Resume while paused), `.Ghost`, `.Icon`, `.Pager` (the class `end` where it leads nowhere), `.Link`, `.Caption`, `.CaptionClose`; `MatText.PageTitle`, `.SectionTitle`, `.Muted`, `.Faint`, `.FieldLabel`; `MatCard`, `MatKeyCap`, `MatBadge`, `MatBadge.Soft` (the tint of the accent, `mat-badge--soft`), `MatBadge.Count` (grey: a count that only informs), `MatPill` and `MatPill.Large`, `MatStatTile`, `MatInfoBar`, `MatSearchBox`, `MatProgress`; `MatList` (a `ListBox` without a frame) with `MatChoiceRow` (a choice: chosen = the tint with the accent line all around, `COLOR-08`) or `MatCardRow` (a row as a card, chosen the same way) as its `ItemContainerTheme`; `MatTable` with `MatTableHead`, `MatTableHeading` and `MatTableRow`; `MatNav.GroupTitle`; `TabControl` and `TabItem`; `MatNavItem`, `MatSettingRow`, `MatFormField`; for a document program `MatRibbon.FileTab` (the file tab, filled with the accent), `MatRibbon.Tab` (a tab, class `context` for a contextual one), `MatRibbon.Item` (a command, class `open` while its menu is), `MatRibbon.Toggle` (checked: the tint of the accent), `MatRibbon.GalleryEntry`, `MatRibbon.Swatch` (a colour of a palette, class `chosen`), `MatRibbon.ComboBox`, `MatKeyTip`, `MatButton.Quick` (28 square, for the quick access of a title bar), `MatButton.Status` (a text of the status bar that acts) |
| Icons | `MatIcon.<name>` for every symbol of the sprite (`MatIcon.<name>.Fill` where the sprite fills a part); draw them with `<mat:MatIcon Icon="search" Size="16"/>` (the property is `Icon`: `Name` is the name of an element in Avalonia), filled with `IsFilled="True"` (a chosen star, a pinned pin: the same geometry) |

### The main window (DESK-03, DESK-04)

```csharp
var bar = new MatTitleBar { AppName = "Example", Logo = logo, CloseKey = "Esc", Center = searchBox };
bar.CloseRequested += (_, e) => { e.Handled = true; Hide(); };      // a program with a tray hides (DESK-06)
var nav = new MatNav { AppName = "Example", Version = "1.4.2", Channel = MatVersion.Release, TitleBar = bar, IsFolded = settings.MenuFolded };
nav.Items.Add(new MatNavItem("dashboard", "Overview", "Ctrl+1") { IsCurrent = true });
nav.Settings = new MatNavItem("settings", "Settings", "Ctrl+,");
nav.ItemInvoked += (_, item) => ShowPage(item);
nav.AboutRequested += (_, _) => ShowAbout();
nav.FoldChanged += (_, folded) => settings.MenuFolded = folded;  // remembered
nav.FoldShortcut = "Ctrl+B";                                       // named in the tooltip of the fold button (DESK-07); the window handles the key
nav.Foot = retentionCard;                                          // the program's own above the version: a card, the state of a connection
nav.UpdateVersion = "1.5.0";                                       // a link "Update to 1.5.0" above the version while one waits (SETUP-06)
nav.UpdateRequested += (_, _) => ShowAbout();
window.UseOwnTitleBar();                                           // in the constructor of the MatWindow
```

The menu is 248 px wide, 210 px in a window narrower than 900 px and 68 px folded; a long version (`Version local-20261115 · local`) is trimmed with an ellipsis and its tooltip has all of it; the title bar is 68 px high, its caption buttons 46 × 32 in the shape of Windows 11.

### A long menu: groups and counts (DESK-13)

A program with many pages gives the menu as data instead of `Items` and `Settings`. `MatNavModel` needs nothing but System, so its core can build it (from the modules and the rights of a server)
and a test can hold `Problems()` empty (a key that is there twice, an entry without a name):

```csharp
nav.Model = new MatNavModel(
[
    new MatNavSection(null, [new MatNavEntry("today", "home", "Today", "Ctrl+1"), new MatNavEntry("tasks", "check-square", "Tasks", Badge: 5)]),
    new MatNavSection("Sales",
    [
        new MatNavEntry("customers", "users", "Customers"),
        new MatNavEntry("invoices", "file-text", "Invoices", Badge: 3, BadgeTone: MatTone.Danger) { BadgeName = "3 overdue" },
    ]),
])
{
    Bottom = [new MatNavEntry("connections", "plug", "Connections"), new MatNavEntry("settings", "settings", "Settings", "Ctrl+,")],   // under the line
};
nav.CurrentKey = "today";
nav.EntryInvoked += (_, key) => ShowPage(key);                     // the entry is the current one now; set CurrentKey back when the program stays where it is
nav.SetBadge("invoices", 4, MatTone.Danger, "4 overdue");          // a count that changed, without drawing the menu again
```

- A new model draws the menu again; the current entry stays the current one by its key, and so does the entry with the focus. `null` shows `Items` and `Settings` again.
- A count is grey, and tinted for `MatTone.Warning` and `MatTone.Danger`; above 99 it reads `99+` (`SHELL-14`). `BadgeName` is the count in words: a screen reader hears "Invoices, 3 overdue", and the
  tooltip of the rail says it, where the count is a dot at the icon and the title of a group a line.
- `IsPrimaryAction` fills the first entry with the accent (`SHELL-19`); it carries no count, one that is given is not drawn. The groups scroll in a low window, to the current entry too; the entries of
  `Bottom` stay. Up, Down, Home and End walk all entries.

### The pages of a program (DESK-12)

`MatPage` is the frame: the title with buttons at its right (`AddHeaderButton`), a sentence, the message line (`Message`), the toolbar, the content, and below it the actions at the left and the pager at
the right. A list that lies in memory is one `MatEntryList<T>`:

```csharp
var list = new MatEntryList<Invoice>("Search invoices", "Invoices", () => store.All(), (i, search) => MatTable.Has(i.Number, search) || MatTable.Has(i.Customer, search), i => i.Id);
var states = list.Toolbar.AddChoice("State", ["All states", "Open", "Paid"]);          // AddSwitch("Overdue only"), AddItem(control)
list.Arrange = entries => states.SelectedIndex > 0 ? entries.Where(i => i.IsPaid == (states.SelectedIndex == 2)) : entries;
list.Table
    .AddColumn("Invoice", "3*", i => MatTable.TwoLineCell(i.Number, i.Subject))
    .AddColumn("Customer", "2*", i => MatTable.TextCell(i.Customer))
    .AddColumn("Amount", "110", i => MatTable.NumberCell(Formats.Money(i.Gross), isStrong: true), alignRight: true)   // the program formats
    .AddColumn("State", "150", i => new MatStatePill("Paid", "check-circle", MatTone.Success));
list.Table.EmptyText = "No invoice matches.";
list.Table.ItemActivated += (_, invoice) => Open(invoice);                               // a double click or Enter

var page = new MatPage("Invoices", "What you have billed this year.") { Body = list.Table };
page.SetToolbar(list.Toolbar);
page.SetFooter(actions, list.Pager);                                                     // actions: a MatActionBar; MatActionBar.SetSeparated(delete, true) keeps Delete away
list.Refresh();                                                                          // and again whenever the data changed: the chosen entry stays chosen, on the page where it stands now
```

Edit and Delete act on `list.ChosenKey` (or `list.Table.SelectedItem`): it is always the row that is chosen on screen. An entry the page just made is chosen by `list.ChosenKey = id; list.Refresh();`. A
refresh leaves the list where the person scrolled it, and `Table.SelectionChanged` comes only for another entry: details beside the list are drawn again after `Refresh`.

A list that a server pages takes `MatListToolbar`, `MatTable<T>` and `MatPager` on their own: `toolbar.Changed` and `pager.PageChanged` load a page, then `table.SetItems(items, i => i.Id, preferredKey: id)`
and `pager.Show(pageIndex, pageCount, totalCount, pageSize)` show it. Before the first `SetItems` and `Show` the two say nothing, so a list that is loading or failed does not look empty (`A11Y-10`): say in the message line what
happens. `SetItems` keeps the focus on the chosen row; when the pager had it and goes, because one page is left, call `table.FocusChosen()`. `page.ShowTools(false)` with a `MatEmptyState` as the
content is a page that has nothing yet.

A form registers its fields under the names that the business layer uses in its errors:

```csharp
var fields = new MatFormFields();
var server = new TabItem { Header = "Server" };
server.Content = fields.Add("ServerUrl", "Address", new TextBox(), "With https", server);
var page = new MatPage("Connection") { Body = MatPage.FormBody(new TabControl { ItemsSource = new[] { general, server } }) };   // scrolls, at most 760 wide
page.SetFooter(MatPage.FormActions(save, back, delete, openInBrowser));                  // Save, Back, the others, and away from them Delete

if (!fields.ShowError(error.Field, error.Message)) page.Message.Show(error.Message, MatInfoSeverity.Error);   // opens the tab; false: nobody would see it at a field
```

`ShowError` opens the tabs and expanders around the field and puts the focus into it, and while the error stands it is the help text of the input for a screen reader. An error that comes late, from a
server, leaves the focus where the person types: `takeFocus: false`. It returns false when the form has no such field, when the field, its group or its tab has `IsVisible` false or was taken out of the
page, and for tabs of an `ItemsSource` before their first layout. `page.Message` stays in the tree without a message and takes no room then (a hidden live region is not read, `A11Y-08`): ask `HasMessage`,
not `IsVisible`. A `MatInfoBar` elsewhere has a `Margin`; the `Spacing` of its panel would stay as a gap.

In XAML a field has its name in `mat:MatFormFields.Field="ServerUrl"`, and `MatFormFields.ShowError(page, field, message)` finds it. `Section`, `Row`, `SwitchRow` and `Pair` are the parts of a longer form.
The other blocks: `new MatIconLabel("plus", "New")` is the content of a button, `MatStatTile` a figure (`tile.Show("1,204.50 €", "3 invoices")`), `MatSpinner` something that works beside its words,
`MatInfoBar` a message anywhere else.

### A list with its details (DESK-15)

`MatMasterDetail` puts the page of a list and the details of the chosen entry beside each other. The program fills the details, the control does the rest: room, line, focus.

```csharp
var pane = new MatDetailPane();
pane.OpenRequested += (_, _) => Open(list.Table.SelectedItem);                           // the page of the entry, where it is changed
void ShowDetails(Invoice? invoice)
{
    pane.ClearSections();
    pane.Kind = "Invoice";
    pane.Title = invoice?.Number ?? "None chosen";
    if (invoice is null) return;
    pane.AddSection(null, new MatStatePill("Paid", "check-circle", MatTone.Success))
        .AddSection(null, new MatFacts { LabelWidth = 120, Facts = [new("Customer", invoice.Customer), new("Amount", Formats.Money(invoice.Gross))] })
        .AddSection("Lines", LinesOf(invoice));                                          // any control that only shows
}

list.Table.SelectionChanged += (_, _) => ShowDetails(list.Table.SelectedItem);           // and after a Refresh, which raises nothing for the same entry
var content = new MatMasterDetail { Master = page, Detail = pane, IsDetailOpen = settings.ShowsDetails };
content.DetailOpenChanged += (_, _) => settings.ShowsDetails = content.IsDetailOpen;
showDetails.Click += (_, _) => content.IsDetailOpen = !content.IsDetailOpen;              // a button of the page, icon "sidebar": Escape and Close only close
showDetails[!Visual.IsVisibleProperty] = content[!MatMasterDetail.IsDetailAvailableProperty];   // and gone where there is no room for details
```

The details are `DetailWidth` wide (420, at least 320) and drawn when the control has `MinWidthForDetail` (1100). That is the width of the control, not of the window: with the open menu (248) a window of 1348, with
the menu on its rail (68) one of 1168. In less room `IsDetailAvailable` is false and the list is alone; `IsDetailOpen` keeps the choice, so the details are back in a wide window, and `DetailOpenChanged` does not come for it.
A double click or Enter in the list opens the page at every width. F6 goes between the list and the details, Escape closes them (the next Escape is the window's), and the focus that was in them goes back to the
chosen row. There is no splitter to drag, and nothing is edited in the details.

### A chart

`MatChart` is the content of a card. It draws what it is given: a value per label for the drawing, and the same value as the program writes it for everything a person reads. It adds nothing up and formats
no value; only the marks of its axis are its own.

```csharp
var chart = new MatChart("Revenue per month")                                            // the name for a screen reader; the title belongs to the card
{
    Data = new MatChartData(MatChartKind.Bar, ["Jan", "Feb", "Mar"],
        [new MatChartSeries("2026", [18400, 16900, 4200], ["18,400.00 €", "16,900.00 €", "4,200.00 €"]),
         new MatChartSeries("2025", [15900, 17200, 18800], ["15,900.00 €", "17,200.00 €", "18,800.00 €"], IsComparison: true)]) { Partial = 2, Category = "Month" },
};
```

The button at its foot shows the numbers as a table in the same place (`IsTable`). The pointer or the arrow keys choose a category, and the line at the foot says its values. A ring has one series, its legend has the
texts, and its middle the `Total` the program gives it. More than four series, more than six parts and a ring with a part below zero cannot be told apart any more: they are the table alone. Before the first `Data` it is
blank, without values it says so. The height is `PlotHeight` (220).

### Signing in to a server (DESK-14)

The person signs in on the page of the server; the program gets a key for this computer. `MatDeviceClient` goes the whole way, `MatTokenStore` keeps the key. Neither has a user interface, a word for the person
or the name of a program:

```csharp
using var client = new MatDeviceClient(new MatDeviceClientOptions(serverUrl, "example-desktop", MatDeviceClient.DefaultDeviceName("Example")));   // the id under which the server knows the program
var progress = new Progress<MatDeviceStart>(start => ShowWaiting(start.UserCode, openAgain: () => MatBrowser.Open(start.VerificationUrl)));
var result = await client.SignInAsync(progress: progress, cancellationToken: cancel.Token);                                                      // opens the browser, polls until the person has decided
if (result.Outcome == MatDeviceOutcome.SignedIn)
{
    var store = new MatTokenStore("com.example.desktop.server");
    settings.Key = await Task.Run(() => store.Save(connectionId, result.Token!));         // what comes back belongs into the settings: protected on Windows, empty on macOS
    settings.Account = result.AccountName;
}
// later: store.Read(connectionId, settings.Key) → the key, or null: sign in again. store.Delete(connectionId) when the connection is removed.
```

- **Every end is a result**, not an exception: `SignedIn`, `Denied`, `Expired`, `Cancelled`, `Unreachable`, `NotSupported` (the server is older than this sign-in: 401, 404 or 405 at the start), `Failed`. Disposing
  the client while it signs in is `Cancelled` too. The program has a sentence for each; `Detail` is technical, English and for its log.
- **The server** has `POST {BasePath}/device/start` (`client`, `deviceName`, `platform`) and `POST {BasePath}/device/poll` (`deviceCode`). `BasePath` is `/api/apps/v1` unless the program says otherwise. Waiting is 428, the
  codes `access_denied` and `expired_token` are read from `code` (problem details) or from `error`; 429 or `slow_down` makes the pace 5 seconds slower. A poll that gets no answer is tried again, the third in a row ends it.
- **Only this server**: a redirect is not followed (an `http` address whose server moves everybody to `https` ends with `Failed` and `answered 308`): put `https` in front of an address that was typed without it.
- **Nothing else is opened**: only an `https` page, or an `http` one when the server's own address is `http`. A file, a script or the scheme of another program ends with `Failed`.
- **The key is in no text**: not in a `Detail`, an exception or a `ToString`, and never an argument of a process. `StartAsync` and `PollAsync` are the two calls on their own; they throw a `MatDeviceException`.
- **The store**: the name of the service belongs to the program (`com.example.desktop.server`); a renamed program names the old ones in `LegacyServices`. On Windows a value read under an old name stays as it is until the next
  `Save`; on macOS the entry moves at once. `Read` is null for a value that was changed or belongs to another user. **On Linux `IsProtected` is false** and the value is only encoded: say so where the person connects.
  `MatTokenStore.InMemory()` and `MatDeviceClientOptions.Handler` are for the tests of a program.
- **macOS**: the keychain is reached through `/usr/bin/security -i`, which reads the command with the secret from its standard input. Its option `-w` without a value asks at the terminal instead and cuts after 128 characters,
  and an entry made with `SecItemAdd` belongs to the signature of one build, so that macOS would ask again after every update of a program that is signed ad hoc. As with DPAPI, other programs of the same user can read it.

**OPEN: the keychain by hand on a Mac.** No test touches a real keychain. Until this ran once, in Terminal of a signed-in session (over SSH the keychain is locked), the part for macOS counts as not tried:

```sh
d=$(mktemp -d) && dotnet new console -o "$d/Probe" && node tools/matdesktop-copy.js "$d/Probe" --client && cat > "$d/Probe/Program.cs" <<'END'
using MatDesktop;
const string Secret = "key_\"quoted\" \\ and 'single' ones", Second = "größer – ü";
var old = new MatTokenStore("com.example.probe.old");
var store = new MatTokenStore("com.example.probe") { LegacyServices = ["com.example.probe.old"] };
void Is(string what, bool ok) => Console.WriteLine($"{(ok ? "ok    " : "FAILED")} {what}");
Is("save gives nothing for the settings", store.Save("anna", Secret) == "");
Is("read", store.Read("anna", null) == Secret);
Is("save again replaces", store.Save("anna", Second) == "" && store.Read("anna", null) == Second);
Is("delete", store.Delete("anna") && store.Read("anna", null) is null);
old.Save("anna", Secret);
Is("the renamed service is read", store.Read("anna", null) == Secret);
Is("and has moved", old.Read("anna", null) is null && new MatTokenStore("com.example.probe").Read("anna", null) == Secret);
Is("cleaned up", store.Delete("anna") && store.Read("anna", null) is null);
END
dotnet run --project "$d/Probe"; rm -rf "$d"
```

Seven times `ok` and no window of macOS in between is what it should say. While it runs, `ps -axww -o command | grep [s]ecurity` in a second window must not show the secret. Write the result and the version of macOS here.

### A document program: the ribbon, the backstage, the status bar (DESK-11)

A program that edits a document has a ribbon instead of `MatNav`. The ribbon is described by a definition that knows nothing of Avalonia (`Ribbon/MatRibbonModel.cs`, only System:
a web app could draw the same one) and drawn by `MatRibbon`:

```csharp
var ribbon = new MatRibbonDefinition();
var bold = new MatRibbonToggle("bold", "Fett", "bold", on => editor.SetBold(on)) { Shortcut = "Strg+Umschalt+F", KeyTip = "1" };
ribbon.Add(
    new MatRibbonTab("start", "Start").Add(
        new MatRibbonGroup("clipboard", "Zwischenablage") { Icon = "paste", Launcher = ShowClipboard }.Add(
            new MatRibbonSplitButton("paste", "Einfügen", "paste", editor.Paste,
                new MatRibbonButton("paste-text", "Nur den Text übernehmen", "type", editor.PasteText))
            { Size = MatRibbonSize.Large, MinSize = MatRibbonSize.Large, Shortcut = "Strg+V" },
            new MatRibbonButton("cut", "Ausschneiden", "cut", editor.Cut) { Shortcut = "Strg+X" },
            new MatRibbonButton("copy", "Kopieren", "copy", editor.Copy) { Shortcut = "Strg+C" }),
        new MatRibbonGroup("font", "Schriftart") { Icon = "type", ShrinkOrder = 3 }.Add(
            new MatRibbonStack("font-rows",
                new MatRibbonRow("font-row-1",
                    new MatRibbonComboBox("font-name", "Schriftart", fonts, editor.SetFont) { IsEditable = true, Width = 132 },
                    new MatRibbonComboBox("font-size", "Schriftgrad", sizes, editor.SetSize) { IsEditable = true, Width = 64 }),
                new MatRibbonRow("font-row-2",
                    bold,
                    new MatRibbonToggle("italic", "Kursiv", "italic", editor.SetItalic) { Shortcut = "Strg+Umschalt+K" },
                    new MatRibbonColorPicker("font-color", "Schriftfarbe", "font-colour", documentColours) { AutomaticLabel = "Automatisch" }))),
        new MatRibbonGroup("paragraph", "Absatz") { Icon = "align-left" }.Add(
            new MatRibbonToggle("align-left", "Linksbündig", "align-left") { GroupName = "align", IsChecked = true },
            new MatRibbonToggle("align-center", "Zentriert", "align-center") { GroupName = "align" })),
    new MatRibbonTab("table-layout", "Tabelle") { Context = "table" }.Add(/* … */));

var view = new MatRibbon(ribbon) { IsCollapsed = settings.RibbonCollapsed };          // the file tab says "Datei"/"File" (MatText) unless ribbon.FileLabel is set
view.CollapsedChanged += (_, collapsed) => settings.RibbonCollapsed = collapsed;   // remembered (Ctrl+F1, a double click on a tab, the chevron)
view.FileRequested += (_, e) => backstage.Open(byKeyboard: e.ByKeyboard);          // the file tab; the focus ring only after the keyboard

// on every change of the selection: only the controls whose state changes are touched, nothing is built again;
// a setter reaches every item of the id, the ribbon's and the quick access's
ribbon.SetChecked("bold", selection.IsBold);
ribbon.SetText("font-size", selection.FontSize);
ribbon.SetEnabled("cut", !selection.IsEmpty);
if (selection.InTable) ribbon.ShowContext("table"); else ribbon.HideContext("table");
```

- **Items**: `MatRibbonButton` (a command), `MatRibbonToggle` (stays pressed; one `GroupName` is one choice), `MatRibbonMenuButton` (a menu of items), `MatRibbonSplitButton` (a command and a
  menu), `MatRibbonColorPicker` (applies its colour, the arrow opens the palette; the colours are the document's, `#rrggbb`, given by the program), `MatRibbonComboBox` (editable or not),
  `MatRibbonNumber` (a number with its unit and two arrows), `MatRibbonGallery` (a row of entries in the ribbon, all of them in a flyout; `MatRibbon.GalleryEntryContent` draws an entry of
  the program's own), `MatRibbonSeparator`, `MatRibbonStack` (up to three rows in a column), `MatRibbonRow` (small icons side by side) and `MatRibbonCustom` (a control of the program's
  own, from `MatRibbon.CustomContent`). Every item has an id, a label, an icon of the sprite, a tooltip (`ToolTip`) and its shortcut (`Shortcut`, shown as `Fett (Strg+Umschalt+F)`), a key
  tip, `IsEnabled` and `IsVisible`. A program acts on the callbacks of its items or on `MatRibbonDefinition.Invoked` (every use, by id).
- **Sizes**: an item is drawn `Large` (the icon over the label, the full height), `Medium` (the icon and the label in one row, three rows in a column) or `Small` (the icon alone);
  `Size` is the largest, `MinSize` the smallest. In a narrow window the groups shrink in rounds, `ShrinkOrder` lower first and the same order from the right: every item one size smaller,
  then the smallest, then the group is one button that opens it in a flyout (`MatRibbonLayout.Fit`, pure; `MatRibbon.GroupState(id)`).
- **Keyboard**: Alt (or F10) shows the key tips of the tabs (`D` for Datei, `F` in English), the letter of a tab those of its commands (`MatRibbonKeyTips.Assign`: the given ones, a free
  letter of the label, then two letters), Escape goes back a step; Alt and a letter goes to a tab at once; the arrow keys walk the tabs and the commands, Escape from the commands goes to
  the tab; the wheel over the tabs changes the tab; Ctrl+F1 (⌥⌘R on macOS) folds the ribbon. `HandlesCollapseKey = false` leaves only that key to the program (it calls
  `ToggleCollapsed()`; Alt, F10 and the key tips stay the ribbon's); `HandlesWindowKeys = false` leaves all keys of the window to it.
- **Ids**: an id is unique inside the ribbon (`Problems()` names one that is there twice); the quick access shares the ids of the ribbon on purpose (`QuickAccess`, filled by
  `MatQuickAccess`). `SetEnabled`, `SetChecked`, `SetText` and `SetValue` set every item of the id, and a use (`Invoke`, `Commit` …) gives its new state to the others; `Find` and `Get<T>`
  return the ribbon's item first (then the quick access's), `FindAll` every one.
- **The definition knows no language** (only System): `FileLabel` and `FileKeyTip` are the program's words, or null for those of `MatRibbon` (`FileText`, `FileKeyTip`: Datei/D, File/F).
- The ribbon is 139 px high (a strip of tabs of 34, the commands 76 and their labels 18), 34 folded.

```csharp
var backstage = new MatBackstage { AppName = "Writer", Version = "1.0.0", Channel = MatVersion.Release };
backstage.AddPage(new MatNavItem("file-new", "Neu", "Strg+N"), newPage);
backstage.AddPage(new MatNavItem("folder-open", "Öffnen", "Strg+O"), openPage);
backstage.AddCommand(new MatNavItem("save", "Speichern", "Strg+S"), Save);                // runs and closes the backstage
backstage.AddPage(new MatNavItem("settings", "Optionen"), optionsPage, lower: true);      // below the line
backstage.AboutRequested += (_, _) => backstage.ShowPage(aboutPage);                       // the version at its foot (SETUP-07): a page without an entry
// put it into the window over everything below the title bar (Grid.Row 1, RowSpan the rest); Escape and the arrow back close it
// Open(item, byKeyboard: true) when a key opened it (a shortcut of the program): only then the entry shows the focus ring

var status = new MatStatusBar();
status.Left.Add(MatStatusBar.Text("Seite 2 von 5"));
status.Left.Add(MatStatusBar.Action("1.204 Wörter", ShowWordCount));
status.ZoomChanged += (_, zoom) => editor.Zoom = zoom;                                     // minus, slider (10–100 % left, 100–500 % right), plus
status.ZoomLevelRequested += (_, _) => ShowZoomDialog();                                   // the percent

var quick = new MatQuickAccess(ribbon);                                                    // in the title bar, beside the name of the document
quick.Add(new MatRibbonButton("save", "Speichern", "save", Save) { Shortcut = "Strg+S" });
quick.Add(undo);                                                                           // an item the editor turns on and off: the button follows
bar.Center = new StackPanel { Orientation = Orientation.Horizontal, Children = { quick, documentName } };
```

### The tray (TRAY-01 … TRAY-04)

```csharp
var menu = new MatTrayMenu("Example Agent", "1.4.2", quit: () => app.Shutdown())
{
    Open = ShowMainWindow, Info = ShowInfo, Settings = ShowSettings, LogFolder = OpenLogs, State = MatState.Running,
};
menu.AddService(MatServiceAction.Restart, RestartService);         // with the shield (administrator rights)
menu.OpenShortcut = "Ctrl+Shift+V";                                // at the right of Open
menu.TooltipText = "Synchronised at 14:32";                        // a second line of the tooltip, after "Example Agent: Running" (TRAY-02)
var tray = new MatTray(app, menu, mark);                           // mark: the app's mark, 64 px or more
tray.MenuOpening += (_, _) => FillLastEntries(menu);               // where the system says that the menu opens (macOS, Linux)
menu.State = MatState.Waiting; tray.Refresh();                     // the dot, the tooltip, the second line of the menu
MatNotification.Show("Connection lost", "It tries again every minute.", isWarning: true, onClick: ShowMainWindow);
```

`MatTrayMenu.Build()` puts the items in the order of `TRAY-01` whatever order the program gives them (its own items in groups: `AddOwnSeparator()` starts the next one, all in the place of the rule), leaves out what it does not have, never shows a separator twice and has
no Uninstall item; `Install update …` is there only while `InstallUpdate` is set. Avalonia's menu cannot draw the default item in bold: it is the first item that acts, and
a left click on Windows runs it (`TRAY-03`). `MatTrayIcons` draws the dot of the state into a cut-out of the mark (in colour, or as a shape on the template image of macOS); `Refresh()` draws it again only when the colour or the mark of the state changed, so a program may call it whenever its menu changes. Avalonia 11 on Windows builds the tray menu without saying that it opens: there the menu is what the last `Refresh()` left, so a program with changing items calls `Refresh()` when they change (cheap) and also fills them in `MenuOpening` for macOS and Linux.

### Info and the setup (TRAY-05, SETUP-01 … SETUP-07)

```csharp
new MatInfoWindow(new MatInfo("Example Agent", "1.4.2", "release", MatState.Running, "Connected since 09:12.",
    [new MatFact("Computer", machine), new MatFact("Data folder", folder, IsMono: true)]) { Logo = logo, Open = OpenPage, OpenLogFolder = OpenLogs }).Show();

var setup = new MatSetupWindow(new MatSetup("Example Agent", "1.4.2", "release", MatSetupMode.Setup,
    [
        MatSetupStep.Welcome("What happens, where to, with which rights."),
        MatSetupStep.Connect("The address and the code.", fields, check: CheckCodeAsync),     // a bad code installs nothing
        MatSetupStep.WithOptions(null, MatSetupOption.Autostart(), MatSetupOption.AutomaticUpdates(), MatSetupOption.DesktopShortcut()),
    ],
    run: async r => { r.Progress.Report(new MatSetupReport("Copy the program", MatSetupStepState.Done, 40)); await InstallAsync(r.Options); })
    { Logo = logo, WordMark = wordMark, DeleteDataText = "Also delete my history", Finish = MatSetupStep.Finish("Its icon is in the notification area.") });
setup.Finished += (_, _) => { if (setup.StartNow) StartProgram(); };
```

The window is 600 × 560 and cannot be resized; the footer shows `Version 1.4.2 · release` at the left and the primary action, Back and Cancel at the right. Progress cannot
be cancelled or closed. `MatSetupMode.Update` asks nothing and names the installed and the new version (`InstalledVersion`); `MatSetupMode.Uninstall` needs
`MatSetupStep.Uninstall("what goes")` and adds "Also delete my data" (off; `DeleteDataText` and `DeleteDataDescription` name the program's data) and a danger button. `WordMark` puts the program's word mark into the header instead of its name.

A dialog of the program's own takes the same header and footer: `MatDialogChrome.Header(logo, "Example", "Pause")`, `MatDialogChrome.Footer(null, ok, cancel)` and `MatDialogChrome.Compose(header, body, footer)` as the content of a `MatWindow`.

### A tray that stays WinForms (AGENT-05)

`node tools/matdesktop-copy.js <folder> --tokens-only` copies `Tokens/MatTokens.g.cs`, `Tokens/MatColor.cs` and `Tokens/MatPalette.cs`, which need nothing but System:

```csharp
var palette = MatPalette.For("#295cff", dark: false);
header.BackColor = Color.FromArgb(palette.Surface.R8, palette.Surface.G8, palette.Surface.B8);
var line = palette.Border.Over(palette.Surface);                   // WinForms has no transparency: paint a line over its surface first
```

`node tools/matdesktop-copy.js <folder> --winforms` copies every file that needs nothing but System: the three of the tokens, `Tokens/MatIconPaths.g.cs`, `MatText`, `MatVersion`,
`MatState`, `MatDesktopInfo`, `MatSingleInstance`, `Tray/MatTrayMenu.cs` (a WinForms tray builds its `ContextMenuStrip` from `MatTrayMenu.Build()`), `Ribbon/MatRibbonModel.cs` and `MatNavModel.cs` (the
definition of a ribbon and the menu as data need nothing but System either).

**The icons without Avalonia** (`DESK-09`): `MatIconPaths.Find(name)` is an icon of the sprite as segments on the grid of 24 (`MoveTo`, `LineTo`, `CubicTo`, `Close`; the generator turns
arcs and quadratic curves into cubic curves, and every figure starts with a `MoveTo`), `Stroke` to stroke with a line of 2 and round ends, `Fill` to fill. A test holds them to the
Avalonia geometry of the same icon. With GDI+, instead of a glyph of Segoe Fluent Icons:

```csharp
static void DrawIcon(Graphics g, string name, RectangleF box, Color colour)
{
    var icon = MatIconPaths.Find(name) ?? throw new ArgumentException($"The sprite has no icon {name}.", nameof(name));
    var scale = box.Width / (float)MatIconPaths.Grid;
    PointF P(double x, double y) => new(box.X + (float)x * scale, box.Y + (float)y * scale);
    GraphicsPath PathOf(IReadOnlyList<MatPathSegment> segments)
    {
        var path = new GraphicsPath();
        var at = PointF.Empty;
        foreach (var s in segments)
        {
            switch (s.Verb)
            {
                case MatPathVerb.MoveTo: path.StartFigure(); at = P(s.X, s.Y); break;
                case MatPathVerb.LineTo: path.AddLine(at, at = P(s.X, s.Y)); break;
                case MatPathVerb.CubicTo: path.AddBezier(at, P(s.X1, s.Y1), P(s.X2, s.Y2), at = P(s.X, s.Y)); break;
                case MatPathVerb.Close: path.CloseFigure(); break;
            }
        }

        return path;
    }

    g.SmoothingMode = SmoothingMode.AntiAlias;
    using var pen = new Pen(colour, (float)MatIconPaths.StrokeWidth * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    using var stroke = PathOf(icon.Stroke);
    using var fill = PathOf(icon.Fill);
    using var brush = new SolidBrush(colour);
    g.DrawPath(pen, stroke);
    g.FillPath(brush, fill);
}
```

`DrawIcon(e.Graphics, "power", new RectangleF(8, 8, 16, 16), text)` draws the power icon of the web at 16 px; draw it into a `Bitmap` for a `ToolStripMenuItem.Image`.

## Pictures

`MATDESKTOP_SHOTS=<folder> dotnet test tests/MatDesktop.Tests --filter GalleryTests` draws every window of this library without a screen from fixed sample data (the sample
program "Matmon Agent", the computer `ANNA-PC`, version 1.4.2), in light and dark: the site shows them on the pages of Desktop and services (`matdesktop-*.png`). The window of a
document program is the sample word processor "Writer" in German: `matdesktop-ribbon`, `-ribbon-narrow` (the groups shrunk), `-ribbon-keytips`, `-ribbon-insert` (with the contextual tab),
`-ribbon-collapsed` and `matdesktop-backstage`, each `-light` and `-dark`. The pages are a made-up program "Example": `matdesktop-pages-list`, `-pages-form` (an error at its field),
`-pages-today` (tiles, a message, an empty state), `-pages-narrow` (the list in a window of 880), `-pages-form-narrow` (the form at 390), `matdesktop-charts` (bars, lines, a ring, the table), `matdesktop-master-detail` (the list with its details in a window of 1360) and
`-master-detail-narrow` (the same at 1180: the list alone), `-nav-groups` (the menu alone) and `-nav-rail`.

## Versions

The version is `MatDesktopVersion` in `MatDesktop.csproj` and `MatDesktopInfo.Version` (a test holds them equal). A change that a program can see raises it and gets a
line here.

## 0.10.2

- On macOS the dots of a bold "Ö" are there again ("Öffnen" read "Offnen"). The line of the Mac's own font is lower than the letter, and a `TextBlock` of Avalonia cuts off what stands out of its line.
  `MatTheme.Install` adds a style there that cuts a text off at its left and right end only, so one that is too long for its field still does not run into what stands beside it. Windows and Linux are as they were.

To take it: copy again. A style of a program's own for it can go. A text with `ClipToBounds="True"` is cut off at its line as before.

## 0.10.1

- On macOS and Linux second starts in the same moment all arrive (`MatSingleInstance`). Of two files opened at once one could be lost, and nobody was told: all ends of a pipe share one listening socket there. It closed after
  each second start, and the others in its queue were gone, although `Knock` had said that they went out. Now the next end is open before the one that was taken closes. Windows never lost any and is as it was.

To take it: copy again.

## 0.10.0

- `MatChart`: bars, lines and a ring in the content of a card, in the colours of MatUi's `mat-chart`, with the same numbers as a table one click away. `MatText` has its words (`chart.*`).

Nothing of before changed. To take it: copy again.

## 0.9.5

- On Linux files out of the file manager can be dropped on a window (`MatFileDrop`). Avalonia 11 has no drag and drop between programs there: a page that takes files on Windows and on a Mac never heard of them.
  Now every `MatWindow` does it, with the events a page has already (`DragDrop.AllowDrop`, `DragOverEvent`, `DropEvent`, `DataFormats.Files`), under X11 and through Xwayland. Only files, and only into a window: what is
  dragged out of one still reaches nothing but the own program.

To take it: copy again. A window that is no `MatWindow` calls `MatFileDrop.Take(this)` in its constructor.

## 0.9.4

Two faults of a program with a tray icon on Linux, both seen on an Xfce desktop (`tests/MatDesktop.TraySample/tray-linux.js` starts a program there for real):

- **A second program instead of a second start** (`MatSingleInstance`). .NET keeps a named mutex per session of the kernel there, and the autostart, the menu of the applications and a terminal start programs in different
  ones: the program ran twice, with two icons, and the second one took the socket away from the first. Now a lock on a file beside the socket says who is first. Both are in the folder of the session (`XDG_RUNTIME_DIR`, else the
  temporary folder), and each desktop (`DISPLAY`) has its own: somebody signed in at two of them has the program once on each. Windows and macOS are as they were.
- **The icon was gone after the panel had started anew**, or after GNOME had been unlocked (`MatTray`). Avalonia 11 announces an icon to the first panel only. `MatTrayHost` sees when another one takes its place, and the icon
  announces itself again; one that the program hides stays hidden.

To take it: copy again. `MatTrayHost` uses the D-Bus package that `Avalonia.Desktop` brings, so a program needs no new reference. A program with a mutex of its own instead of `MatSingleInstance`, or with Avalonia's
`TrayIcon` instead of `MatTray`, has the faults still. `Knock` from a shell without a `DISPLAY` does not reach a program on a desktop any more.

## 0.9.3

- On Linux a window that is shown without activating (`ShowActivated = false`, so every `MatNotification`) really leaves the keyboard where it is: a notification took it from the program the user typed in, and a
  window that closes when it is left closed itself. For a plain `Window` call `MatWindow.TakeNoFocus(window)` before it shows. Nothing to do for a program but copy the files.

## 0.9.2

- The fonts on Linux (`MatFonts`). On an Ubuntu desktop every text stood in a font with serifs: Avalonia did not find the system's font and took the first one of the alphabet. And code had no fixed width, because
  Avalonia does not know the name `monospace` that a list of fonts ends with. `Mat.Font` and `Mat.Mono` now are what the system says (fontconfig), a font with a bold face of its own before a variable one.

To take it: copy again, and in `Program.BuildAvaloniaApp` add `UseMatFonts()`, which gives Avalonia the default font and the names `sans-serif`, `serif` and `monospace` (it changes nothing on Windows and macOS):

```csharp
AppBuilder.Configure<App>().UsePlatformDetect().UseMatFonts() ...
```

A program that draws text with Skia itself (a page for the printer) takes `MatFonts.Sans` and `MatFonts.Mono` on Linux: `SKTypeface.Default` is empty on such a desktop, and the page would be too.

## 0.9.1

- On Linux a window with its own title bar (`UseOwnTitleBar`) has no second one of the window manager: it draws a line around itself and has edges to drag. A notification goes to its corner once more after the window manager
  has placed it. Nothing to do for a program but copy the files.

## 0.9.0

**What changes something that is being edited** (2026-12-27). The options of a tool, the values of an adjustment, a colour: MatPixel had written them for itself, MatCan needs the same.

- `MatForm`, `MatField` and `MatFormState` (only System) are a form as data: what it asks, and apart from that what stands in it. A page, a server or a table of the program describes it, `MatFormView` draws it and
  says every change at once (`Filled(key, value, isMoving)`). Kinds: slider, number, text, choice, list, toggle, switch, colour, paint, steps, sizes, anchor, buttons, tiles, pick, keys, date, heading, note, hint. A program
  adds its own with `MatFormKinds`.

  ```csharp
  var view = new MatFormView(new MatForm("1", "blur", "Blur", "droplet", false, [new MatField("slider", "Radius", "radius", 0, 50, Unit: "px", Exact: true)], []));
  view.Filled += (key, value, isMoving) => orders.Send("fill", number => new { number, key, value, moving = isMoving }, isMoving);
  view.Show(new MatFormState("1", values, Hidden: []));     // while somebody holds or types a field, it is theirs
  ```
- `MatColorPane` and `MatColorButton`: the wheel, the light, the digits, colours that are ready (`MatColorSet`), none, and a gradient with up to five colours (`MatGradientBar`).
- `MatPickList`: a long list with a search and headings, made only where it is in view. `MatPictures` holds what it shows (the letters of a font) and asks for a picture once it is needed; a mask is drawn in the colour of the text. It holds a limited amount of memory (`Most`) and forgets what nobody has drawn for the longest time; `Draw` draws one inside the drawing of another control.
- `MatOptions`: the parts of a row of options, all of one size, none of which takes the keys. `MatChoiceBox`, `MatNumberField`, `MatValueSlider`, `MatHexField`, `MatTextField`, `MatFreshMenu` stand there too.
- `MatDateField`: a day or none, with its month, by mouse and by keys.
- `MatOrders` (only System) sends what somebody drags to a side that answers later: one order on its way, the newest one next, and nothing waits for an answer that never comes.
- `MatSprite.Add` takes the icons of an SVG sprite the program carries, for names a page uses and MatDesktop does not have.
- The icons `pipette` and `droplet`. The core of a program (`--client`) also gets the four files of a form as data.

To take it: copy again, a program of two projects both parts. Nothing that was there has changed.

## 0.8.2

**What has to outlive a program on a Mac** (2026-12-24). The script that replaces the bundle after the end of the program was a plain child, and macOS ends what a program leaves behind:

- A program started at sign-in is the job of a LaunchAgent, and launchd kills the rest of its process group when it ends. The update was never installed and the program was away until the next sign-in.
  Seen with ThixBar and ThixCleaner on a Mac, shown again with MatDrive.
- A program in the Dock that was opened by hand is cleaned up after by the login window about a second later, with SIGTERM. A quick script was done by then, a slow one was not.

- `MatDetached.Start("/bin/sh", script)` (only System): the script in a process group of its own that ignores SIGTERM. `MatLegacyInstall.StartRename` uses it. A program that starts the script of its
  update in its Core does the same there (`MacAppBundle.StartDetached`).
- `MatRestart.Start` (the language) opens the bundle with `open -n` on a Mac instead of starting a child, which ended the same way.

To take it: copy again. The same is in 0.6.4, for the programs that have not taken 0.7.0 yet.

## 0.8.1

**A Mac whose display sleeps** (2026-12-23): Avalonia cannot start then ("not able to start the RenderTimer", -6661), and the program ended. A program that runs is not disturbed, but an
automatic update at night ended the old version, and the new one stayed away until somebody signed in again. Seen with MatBu and MatDrive on a Mac.

- `MatDisplay` (only System): `WaitUntilOn(args)` right before the start of Avalonia waits until somebody wakes the display; a start that does a job and ends (`--configure`, `--self-test`) is not held back.
  `PostponeUntilOn(work)` is the first line of the check that installs updates on its own: while the display sleeps it returns true and calls the check again when the display has been on for a minute,
  so that the running version keeps working through the night. `IsOn` for a rule of the program's own. On Windows and Linux nothing changes.

To take it: copy again and add the two lines ("Use it in a program").
The same as 0.6.3 (branch `matdesktop-0.6`) for a program that has not taken 0.7.0 yet.

## 0.8.0

**Signing in to a server, and a list with its details** (2026-12-23, `DESK-14`, `DESK-15`).

- `MatDeviceClient` (`MatDeviceClientOptions`, `MatDeviceStart`, `MatDevicePoll`, `MatDeviceSignInResult`, `MatDeviceOutcome`, `MatDeviceException`), `MatBrowser.Open` and `MatTokenStore` in `Client/`, only System: a program that wrote
  the sign-in and the store of the key itself can change over. A value protected by `ProtectedData.Protect` for the current user is read when the text of its entropy is the name of the service or one of `LegacyServices`.
- `tools/matdesktop-copy.js --client` and `--no-client` for a program of two projects. `--winforms` copies the two new files as well; a switch the tool does not know copies nothing now.
- `MatMasterDetail` and `MatDetailPane`; `MatText` has their words (`detail.*`).
- **Open:** the keychain of macOS was not tried on a Mac yet (the script is in "Signing in to a server").

A program that copies the new version without using any of it sees no difference.

## 0.7.0

**The pages of a program and a menu from data** (2026-12-22, `DESK-12`, `DESK-13`): what the programs of the family each carried as a copy of their own.

- `MatNavModel`, `MatNavSection`, `MatNavEntry` (only System) and `MatNav.Model`, `CurrentKey`, `EntryInvoked`, `SetBadge`: groups, counts, entries below the line, the arrow keys through all of them. A program that
  uses `Items` and `Settings` sees no difference; a label that is too long for the menu now ends with an ellipsis.
- `MatPage`, `MatInfoBar`, `MatActionBar`, `MatListToolbar`, `MatTable<T>` (cells in `MatTable`), `MatPager`, `MatEntryList<T>`, `MatFormFields`, `MatStatePill`, `MatStatTile`, `MatEmptyState`, `MatIconLabel`, `MatSpinner`,
  with `MatTone` and `MatTones` for their colours. `MatText` has their words (`list.*`, `pager.*`) and `MatText.Number`.
- Control themes: `MatButton.Pager`, `MatBadge.Count`, `MatPill`, `MatPill.Large`, `MatStatTile`, `MatInfoBar`, `MatTable`, `MatTableHead`, `MatTableHeading`, `MatTableRow`, `MatNav.GroupTitle`.

A program with blocks of its own (`PageFrame`, `DataTable`, `ActionBar` …) keeps them until it changes over: every name here begins with `Mat`. What reads differently then: the cells are in the static class
`MatTable`, `MatTable.SelectionChanged` is raised once by `SetItems` and only when another entry is chosen (another key; the same entry loaded again raises nothing), a column has no width `Auto`, and the
toolbar has no margin of its own (the page has it). `MatEntryList.ChosenKey` is always the key of the row on screen; setting it takes effect with the next `Refresh`. `ShowError` takes the focus unless it
is told `takeFocus: false`, and never while another window is active.

## 0.6.2

**The word of a badge stands in its middle** (2026-12-22): `MatBadge` and `MatBadge.Soft` are at least 20 high, but a text in them was drawn at the top, on macOS 4 px too high.
The themes now centre the child (`MatBadge.CentresChild`); a `VerticalAlignment` set on the child itself wins. Their
padding evens out the font of the system (Helvetica draws capitals 1 px above the middle of the line, Segoe UI 1 px below), so leave `Padding` to the theme. To take it: copy again.

## 0.6.1

**The language of the process, not of a thread** (2026-12-15, the rollout to MatPhoto): `MatLanguage.IsGerman`, `T`, `F` and `MatText` read the cultures `Apply` set for the
process (`CultureInfo.DefaultThreadCurrentUICulture`, `MatLanguage.UiCulture` and `Culture`), not the thread's: work in a timer, a worker or an async flow that began before `Apply`
(and kept the culture it began with) spoke the old language. A core library's one line reads the same (`CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.CurrentUICulture`).
To take it: copy again.

## 0.6.0

**German and English in the program, not only in its shell** (2026-12-15, `DESK-08`, [docs/LANGUAGES.md](../../docs/LANGUAGES.md)): every program had set `MatText.Language = "de"` to match its
German-only pages. Now:

- `MatLanguage` (only System): `Apply(setting)` at the start of `App.Initialize` (`de`, `en` or null = the system) sets the UI culture and the culture of formatting of the process and of every later
  thread, and `MatText.Language`; `T(de, en)` and `F(de, en, values)` are the pairs of a program's texts, German first; `Code` for a domain package; `Choices` the three entries of the setting.
  The formats keep the system's culture when it has the chosen language, else the language with the system's region (`en-DE`).
- `{mat:T Einstellungen, Settings}` in AXAML (`TExtension`).
- `MatLanguageRow`: the setting row Language (Sprache) for the settings page; `LanguageChanged` to save, *Restart now* while another language is chosen (`RestartRequested`).
- `MatRestart` (only System): `Start()` and, in the first line of `Main`, `WaitForPrevious(args)`, so the new process waits until the old one has ended and is the first instance.
- `MatText`: `language.*`.

To take it: copy again and follow the checklist of docs/LANGUAGES.md (section 5). A program that copies it and changes nothing else still shows German pages, but its shell now follows the
system until it calls `MatLanguage.Apply`; keep `MatText.Language = "de"` until its pages are in both languages.

## 0.5.3

**One instance with a long temporary folder on macOS** (2026-12-13): a socket path may have 103 bytes on macOS (107 on Linux), and `$TMPDIR` of macOS alone is about 50; with the
product, the hash of a data folder and the user in the name of the pipe the path was longer, and MatPhoto started with its own `MATPHOTO_DATA_DIR` ended at once (the listener
thread threw). On macOS and Linux `PipeName` is now the absolute path `<temp>/mat-<user hash>/<product>-<hash>` (`MatSingleInstance.SocketPath`), in a folder made with 0700 and
taken only when it is the user's and no link; when that path is too long, the same under `/tmp`. A socket that still cannot be made never ends the program: the first instance runs on
without hearing second starts (`ListenFailure`). Windows keeps its named pipe as it was. Nothing to change in a program: copy again.

## 0.5.2

**A renamed program takes over its old installation** (2026-12-13; ThixPhoto → MatPhoto, ThixPaper → MatPaper, ThixDo → MatDo, ThixBill → MatBill, ThixDesk → MatDesk,
ThixGate → MatGate): `Setup/MatLegacyInstall.cs`, plain C# (System and the registry of Windows). CI writes the old update manifest (`thixphoto-update.json`) as a copy of the new one,
so the old updater installs the new program; the new program then, at its start:

- `OldBundleToRename` / `StartRename` (macOS): the old updater put the new bundle into `ThixPhoto.app`; it moves itself to `MatPhoto.app` and opens again.
- `StopOldProcesses`, then `AdoptData(ownDataFiles)`: the old data folder is **moved** into the new one (instant, an index of gigabytes too), without updates, logs and downloads,
  `FileRenames` applied (`thixphoto.db` → `matphoto.db`, with `-wal` and `-shm`); only when the new program has none of `ownDataFiles` yet, once (the marker `adopted-from-old-name.txt`).
- `ChoicesOfOldInstallation` (Windows, the first install): the old autostart and desktop shortcut.
- `RemoveOldInstallation(own, enableAutostart, enableDesktopShortcut)`: carries autostart and desktop shortcut over through the program's callbacks, removes the old autostart (Run value,
  LaunchAgent), shortcuts, uninstall entry, PATH entry (`OldProgramFolderOnPath`), program folder, old bundles that are still the old app and, once adopted, the rest of the old data folder.

Secrets stay with the program's token store: it reads the old DPAPI entropy and the old Keychain service when the new ones fail. To take it: copy again and call it (see MatPhoto's
`LegacyInstallation`).

## 0.5.1

What the first programs on 0.5.0 found (2026-12-11):

- **A program with Mac options of its own** (`.With(new MacOSPlatformOptions { ShowInDock = false })`, a tray program) does not call `UseMatAppMenu()`: Avalonia keeps only the last options
  of a type, so the two undid each other. It sets `DisableDefaultApplicationMenuItems = true` in its own options; `MatAppMenu.HasOwnStandardItems` now reads that too and the menu gets its own items.
- **⌘Q of a program with a tray**: `MatAppMenu.Install(..., quit: ExitApplication)` – "beenden" runs the program's own way to end. Without it the item asks the windows to close, which a
  program that only hides its window on closing refuses, so ⌘Q only hid it.

To take it: copy again.

## 0.5.0

What a look at the programs on a Mac found (2026-12-11, ThixWrite on macOS 27):

- **The traffic lights in the middle of the title bar.** AppKit put them at the top of its own title bar of 28 px (their middle at 14) while the name, the quick access and the search stood
  in the middle of the bar of 68. `MatWindow.UseOwnTitleBar` now makes the container of the system's title bar as high as the bar and centres the three buttons in it, 20 from the left
  (`MatTitleBar.MacTrafficLightsLeft`), as Electron does for `trafficLightPosition`; AppKit lays the title bar out again when the window changes, so the window places them again when it opens,
  is resized, maximised, restored, activated or deactivated (not in full screen, where macOS shows them on its own). The rest of the container lets the clicks through to the window (checked
  with AppKit's hit test). `MatTitleBar.MacTrafficLights`, the room the bar leaves for them, is 92 (was 78).
- **The text of an editable combo box in the middle of the field** (Schriftart, Schriftgrad): Fluent's `PART_EditableTextBox` kept it at the top, which the type of a Mac showed plainly.
  `MatTheme.Install` adds a style that centres it in every editable combo box of the program.
- **No "About Avalonia" in the menu of the program.** Without a menu of its own Avalonia showed "About Avalonia" (its own dialog) and "Hide Avalonia Application" under the name of the program.
  `MatTheme.Install` now gives every program a menu without them and names the program after its assembly when it has no name. `MatAppMenu.Install(app, name, about, settings)` adds
  "Über ThixWrite" and "Einstellungen …" (⌘,), and `UseMatAppMenu()` on the `AppBuilder` replaces Avalonia's standard items (in English) with the program's own: "ThixWrite ausblenden" (⌘H),
  "Andere ausblenden" (⌥⌘H), "Alle einblenden", "ThixWrite beenden" (⌘Q, which closes the windows as Avalonia's Quit did). The texts are `menu.*` of `MatText`.

To take it: copy again. The first two come with the copy; for the menu a program adds, in `Program.BuildAvaloniaApp` and in `Application.Initialize` after `MatTheme.Install`:

```csharp
AppBuilder.Configure<App>().UsePlatformDetect().UseMatAppMenu() ...
MatAppMenu.Install(this, "ThixWrite", about: () => ShowAbout(), settings: () => ShowSettings());
```

A program whose bar is not 68 high passes its height to `UseOwnTitleBar(height)`, as before: the traffic lights are centred in that height.

## 0.4.0

Where a window starts (2026-12-03, on top of 0.3.2: the ribbon line and grid-small together): `MatWindowPlacement` (plain C#) remembers a window – its top left corner in the units of the desktop, its normal size in
device-independent pixels, `MatWindowMode` Normal, Maximized or FullScreen – and `MatWindowPlacement.Restore(saved, defaultWidth, defaultHeight, screens)` is the rule of the next start:

- a window that lies wholly in the work areas of the screens connected now starts where it was (8 px past an edge still count: the invisible frame of a window snapped by Windows);
- one that lies wholly or partly outside of them (a screen unplugged, a smaller resolution, a window larger than the screen) gets the default size centred on the primary screen,
  never larger than its work area; a window never placed is centred there in its size when that fits;
- a maximised or full screen window starts so again, on the screen where it was visible (the one with the most of it), else on the primary screen; its normal bounds – the ones it
  goes back to – are kept when they lie wholly on the screens, else it gets the default size centred on that screen.

`MatWindow.RestorePlacement(saved, defaultSize)` applies it in the constructor (`ScreenAreas()` gives the screens: on macOS the desktop counts in points), and
`PlacementChanged` tells where the window is once it stood still for 600 ms after a move, a resize or a change of its state (never while minimised or hidden; while
maximised the normal bounds it goes back to). To take it: copy again; a program on 0.2.0 or 0.3.x changes nothing else. A program stores the placement in its settings (`X`, `Y` as numbers or null, `Mode.ToString()`, read back with `MatWindowPlacement.ParseMode`):

```csharp
RestorePlacement(new MatWindowPlacement(settings.WindowX, settings.WindowY, settings.WindowWidth, settings.WindowHeight, MatWindowPlacement.ParseMode(settings.WindowMode)),
    new Size(1180, 760)); // the size of the first start
PlacementChanged += (_, placement) => SettingsService.Remember(current => current with
{
    WindowX = placement.X, WindowY = placement.Y, WindowWidth = placement.Width, WindowHeight = placement.Height, WindowMode = placement.Mode.ToString(),
});
```

## 0.3.2

The word mark beside the logo stays (2026-12-03, `DESK-03`):

- `MatTitleBar` no longer takes the word mark out of the bar and puts it back on every change of the window state (and of the name, the logo or the close key). On Windows it
  could come back unmeasured after a minimised or maximised window, and only the logo showed until the menu was folded and opened (ThixPhoto on 2026-12-02, ThixSense on
  2026-12-03, seen in the dark theme). The word mark is now taken out only when `WordMark` names another control; a change of the window state refreshes only the caption buttons.
- `IsNameVisible = false` (a folded menu) holds for a name or a word mark set later too: a new name or word mark no longer shows beside the rail.
- The icon `MatIcon.grid-small` (also in `MatIconPaths`): nine small squares 3 × 3, the symbol of a view of small tiles (an app grid like a phone's home screen) beside
  `grid` (big tiles, 2 × 2) and `list`. It came first on the branch `feature/desktop-and-services` as a 0.3.0 of its own (2026-12-03, without the ribbon), which
  ThixLauncher copied; 0.3.2 brings both lines together.
- The icons `MatIcon.vote` and `MatIcon.commit-graph` that the sprite got with MatUi 0.13.0 and 0.13.2.

To take it: copy again. A program that hides and shows the word mark after a change of the window state, the theme or the activation to get it back drops that
(ThixPhoto: `PhotoSidebar.RefreshTitleBar`, ThixSense: `MainWindow.RefreshWordMark`). A program on the 0.3.0 with `grid-small` (MatLauncher) also gets the ribbon of 0.3.0
and 0.3.1 with it; nothing to change.

## 0.3.1

What the first document program found (2026-11-19, ThixOffice; `DESK-11`, `DESK-07`):

- `Ribbon/MatRibbonModel.cs` needs nothing of MatDesktop any more (it named `MatText`): `MatRibbonDefinition.FileText` is gone, `MatRibbon.FileText` and `MatRibbon.FileKeyTip` give
  `FileLabel`/`FileKeyTip` or the words of MatDesktop when they are null.
- `MatRibbon.HandlesCollapseKey` (true): false leaves only Ctrl+F1 / ⌥⌘R to the program, the key tips stay; `HandlesWindowKeys = false` still gives up all keys.
- `MatRibbon.FileRequested` is an `EventHandler<MatRibbonFileEventArgs>` with `ByKeyboard`; `MatBackstage.Open(item, byKeyboard)` shows the focus ring only when it is true (false by default:
  opened by the mouse, the entry has the focus without the ring).
- `MatBackstage.ShowPage(page, byKeyboard)`: a page without an entry (About from the version at the foot); no entry is current, the arrow and Escape close the backstage.
- `MatRibbonDefinition.QuickAccess` (the items of `MatQuickAccess`, which adds them), `FindAll(id)`; `SetEnabled`, `SetChecked`, `SetText`, `SetValue` and a use reach every item of the id,
  `Find`/`Get<T>` the ribbon's first; `Problems()` still names an id twice inside the ribbon, not the sharing of the quick access.

To take it: copy again. A handler `(_, _) => backstage.Open()` still compiles (opened by the keyboard, it shows no ring then: pass `e.ByKeyboard`); a program that read
`definition.FileText` reads `ribbon.FileText`; `HandlesWindowKeys = false` only to keep Ctrl+F1 becomes `HandlesCollapseKey = false`; an About entry of its own in the backstage becomes
`ShowPage`.

## 0.3.0

Document programs (2026-11-18, for the office programs ThixWrite, ThixCalc and ThixShow; `DESK-11`):

- `MatRibbonDefinition` and its items (`Ribbon/MatRibbonModel.cs`, only System, also copied by `--winforms`): tabs, groups, the items listed above, contextual tabs, the state as properties
  that tell when they change, `Invoke`/`ChooseColor`/`Choose`/`Commit`/`ChangeValue` and `Invoked`, `Problems()`, `MatRibbonLayout.Fit`, `MatRibbonKeyTips.Assign`.
- `MatRibbon`: the file tab (`FileRequested`), the tabs, the groups that shrink, folding (`IsCollapsed`, `CollapsedChanged`, Ctrl+F1, a double click, the chevron; folded, a tab shows its
  commands over the document), key tips and the arrow keys, `ViewOf(id)`, `GroupState(id)`, `TrailingContent`.
- `MatBackstage` (pages and commands, a lower group, `Foot`, the version that opens About, Escape), `MatStatusBar` (items left and right, the zoom), `MatQuickAccess`.
- Control themes `MatRibbon.*`, `MatKeyTip`, `MatButton.Quick`, `MatButton.Status`; Fluent's flyouts and menus in the colours of the tokens.
- Texts `ribbon.*`, `backstage.back`, `status.*`.
- The sprite has the icons of office documents (73: `bold` … `animation`, the list in `CHANGELOG.md` of MatUi).

Nothing to change in a program that takes 0.3.0 but copying it: no public name of 0.2.0 changed. A menu or a flyout of Fluent now has the surface of the tokens with a hairline.

## 0.2.0

What moving four programs onto it showed (2026-11-16; ThixClip uses it, the WinForms trays of Matmon, Matgate and MatHub take its plain part):

- `MatNav`: `Foot`, a place for the program's own above the version (a card, the state of a cloud); `UpdateVersion` and `UpdateRequested`, a link "Update to 1.5.0" above the
  version while an update waits (the icon on the rail); `FoldShortcut`, named in the tooltip of the fold button; a long version is trimmed with an ellipsis and the tooltip has all of it.
- `MatIcon.IsFilled`: the same geometry filled (a chosen star, a pinned pin).
- `MatTray`: `MenuOpening` where the system says that the menu opens; `Refresh()` draws the icon again only when the colour or the mark of the state changed (`IconDraws` counts it).
- `MatTrayMenu`: `AddOwnSeparator()` (the program's own items in groups), `OpenShortcut` (shown at the right of Open), `TooltipText` and `Tooltip` (the name and the state first, then more,
  127 characters at most).
- `MatWindow.DefaultIcon` and `MatThemeOptions.Icon`: the icon of every window.
- `MatSetup.WordMark`, `DeleteDataText`, `DeleteDataDescription`; `MatDialogChrome` (the header and the footer, public now: a program's own dialogs use them).
- Control themes: `MatButton.Warning`, `MatBadge.Soft`, `MatList`, `MatChoiceRow`, `MatCardRow`.
- `Tokens/MatIconPaths.g.cs`: every icon of the sprite as plain segments for WinForms, copied by `--winforms`. The sprite has `zoom-in` and `zoom-out`.
- Texts `nav.update`, `nav.updateAvailable`.

Nothing to change in a program that takes 0.2.0 but copying it: no public name of 0.1.0 changed. One thing reads differently: the content of `MatNav.VersionButton` is a text block
now (it trims); a test reads `MatNav.VersionText`. A program drops what it wrote around the gaps (ThixClip: the menu foot it put into the dock of
`MatNav`, its own update link and fold tooltip, its filled icon, its window icons, its control themes of a choice, a card row and a paused button).

## 0.1.0

The first version (2026-11-16): the generated tokens and icons, the palette, the theme with its control themes, the window, the title bar, the menu, the controls, the
texts in English and German, the version, the tray (menu, icons, clicks, notification), the Info window, the setup window and the single instance.
