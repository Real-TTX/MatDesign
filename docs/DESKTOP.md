# Desktop programs, the tray, the setup and the agents

MatDesign was about web apps. This guide is about the programs of the family that are not web pages: a **desktop program** with windows (the model is ThixClip, Avalonia, Windows and
macOS), its **tray icon** and its **setup**, and the **agents**, programs that run as a service on a machine and show themselves through a tray and a setup (the Matmon Agent, the Windows
instance of Matmon, the Matgate Agent, the MatHub Agent). The rules are in the rulebook in four areas, `DESK`, `TRAY`, `SETUP` and `AGENT` (decided by the owner on 2026-11-15); the site
explains them under **Desktop and services** (`/Desktop`, `/Desktop/App`, `/Desktop/Tray`, `/Desktop/Setup`, `/Desktop/Agents`). This file says what each rule means in practice.

Nothing of it is in `src/MatUi`: the toolkit is CSS and a script for web pages. What a desktop program needs is **MatDesktop** (`src/MatDesktop`, section 1a): the theme with the tokens,
the window chrome, the menu, the tray, the Info window, the setup window and the controls as one Avalonia library, which programs copy like web apps copy MatUi.

## 1. What applies to which program

| Program | DESK | TRAY | SETUP | AGENT |
| --- | --- | --- | --- | --- |
| A desktop program (ThixClip, ThixCalendar) | all but `DESK-11` | when it has a tray | per user, no rights | no |
| A document program (ThixWrite, ThixCalc, ThixShow) | all; `DESK-11` (the ribbon) instead of the menu of `DESK-04` | when it has a tray | per user, no rights | no |
| An agent or a service (Matmon Agent, Matgate Agent, MatHub Agent) | its windows: tokens, icons, keyboard (`DESK-02`, `DESK-07`, `DESK-09`) | all | administrator rights once | all |

Where the programs stand on 2026-11-16, and what they still have to change, is at the end of this file.

## 1a. MatDesktop, the toolkit for desktop programs

MatDesktop is to a desktop program what MatUi is to a web page: one Avalonia library (Avalonia 11.3.22, .NET 10) in `src/MatDesktop`, built and tested in this repository
(`tests/MatDesktop.Tests`, headless with Skia), not part of the site or its image. Its README has the details and the code; in short:

- **Copy, do not reference** (`CODE-03`). `node tools/matdesktop-copy.js <folder of the program's project>` writes the files into `<folder>/MatDesktop/`, each with the line
  `// MatDesktop <version> – a copy from MatDesign, do not edit here` (an XML comment in `.axaml`), a manifest `matdesktop.version` with the SHA-256 of each file, and removes the files of an
  older copy. The version is `MatDesktopVersion` (0.10.2; its README lists what each version brought). **A program of two projects**, a core without a user interface and the program that references it, runs it
  twice: `<App>.Core --client` (the sign-in, the store of the key and a form as data) and `<App> --no-client` (everything else), so that no type is in both.
- **Generated from MatUi, never by hand.** `node tools/desktop.js` writes `Tokens/MatTokens.g.cs` from `matui.tokens.css` (the colours of light and dark, the sizes, the type, the motion and
  the rules by which the accent tokens are derived) and `Themes/MatIcons.axaml` from the sprite (every symbol as a geometry `MatIcon.<name>`), and the same icons as plain segments for WinForms (`Tokens/MatIconPaths.g.cs`: MoveTo, LineTo, CubicTo, Close; a test holds them to the geometries). CI runs it and fails on a difference.
  **A desktop window is used with a mouse, so the sizes are those of MatUi's compact density with a fine pointer**: controls 34 px, body type 14 px, the radii and the spacing of the tokens.
  Colour schemes (`COLOR-09`) are not part of 0.2.
- **The theme** (`DESK-02`). `MatTheme.Install(app, new MatThemeOptions(accent))` in `Application.Initialize` adds Fluent in the colours of MatUi, a brush per colour token in a light and a
  dark dictionary (`--mat-surface-2` is `Mat.Surface2`; the accent tokens computed from the app's accent like the CSS computes them, `MatPalette`), the sizes (`Mat.Radius`,
  `Mat.ControlHeight`, `Mat.FontSize`, `Mat.Font` ...) and the control themes of the flat look: the default button (MatUi's secondary), `MatButton.Primary`, `.Danger`, `.Warning`, `.Ghost`, `.Icon`,
  `.Link`, the text looks `MatText.PageTitle` ..., `MatCard`, `MatKeyCap`, `MatBadge`, `MatBadge.Soft`, `MatSearchBox`, `MatProgress`, the tabs, and the lists `MatList` with `MatChoiceRow`
  or `MatCardRow` (chosen: a tint with the accent line all around, `COLOR-08`). `MatThemeOptions.Icon` is the icon of every window. `MatTheme.SetAppearance` is System, Light or Dark.
  A window derives from `MatWindow` and uses `{DynamicResource Mat.Surface}`, never a literal colour.
- **The chrome and the controls**: `MatTitleBar` (`DESK-03`: logo and name, a slot in the middle, the caption buttons of Windows 11 drawn by the program, on
  macOS the traffic lights of the system moved into the middle of the bar by `MatWindow.UseOwnTitleBar`, drag and double click; on Linux the window then has no frame of the window manager, but a line and edges to drag of its own), `MatAppMenu` (the menu under the name of the program in the
  menu bar of macOS: About, the settings, hide and quit in the language of the program, never Avalonia's "About Avalonia"), `MatNav` and `MatNavItem` (`DESK-04`: the current item a tint, Settings below a line, the version at the foot that opens About, the fold to a rail of
  68 px; a place of the program's own at its foot, a link while an update waits, the fold shortcut in the tooltip), `MatIcon` (`DESK-09`, `IsFilled` for a chosen star), `MatStateDot` (a dot and a word), `MatSettingRow`, `MatFormField`, `MatFacts`, `MatCopyField`, `MatVersion` (`SETUP-07`), `MatText` (every text of the library
  in English and German, `DESK-08`), `MatSingleInstance` (`DESK-05`).
- **A long menu** (`DESK-13`): `MatNav.Model` takes the menu as data (`MatNavModel`, plain C#): groups with a title, entries with a count and its tone, the entries below the line. `EntryInvoked` names the key
  of the entry, `SetBadge` changes a count, `Problems()` is what a test of the program holds empty.
- **The pages** (`DESK-12`): `MatPage` is the frame (title, sentence, `MatInfoBar` as the message line, toolbar, content, `MatActionBar` at the left, `MatPager` at the right). A list is `MatListToolbar`, `MatTable<T>` and
  `MatPager`, or the three as one `MatEntryList<T>` when it lies in memory; its cells are `MatTable.TextCell`, `TwoLineCell`, `NumberCell` and `MatStatePill`. A form is `MatPage.FormBody`, `MatFormFields` (the error of the
  business layer at its field, on the tab that opens for it; `takeFocus: false` when it comes late, from a server) and `MatPage.FormActions`. Edit and Delete act on `MatEntryList.ChosenKey`, always the row
  chosen on screen. `MatStatTile` is a figure of a start page, `MatEmptyState` a list that has nothing yet, `MatIconLabel` the content of a button, `MatSpinner` something that works. The README has the
  code.
- **What changes something that is being edited**: `MatFormView` draws a `MatForm` (plain C#, so a page or a server can describe it) and says every change at once; `MatColorButton` with its wheel and gradients, `MatPickList`
  for a long list with a search, `MatOptions` for the parts of a row of options. The keys stay with what is being edited: only a field one types in takes them, and gives them back with Enter, Escape or a click elsewhere.
- **A list with its details** (`DESK-15`): `MatMasterDetail` puts the page of the list and a `MatDetailPane` beside each other, when there is room for both and the person wants to see them:

  ```csharp
  var pane = new MatDetailPane();
  pane.OpenRequested += (_, _) => Open(list.Table.SelectedItem);
  list.Table.SelectionChanged += (_, _) => ShowDetails(list.Table.SelectedItem);          // Kind, Title, ClearSections, AddSection
  var content = new MatMasterDetail { Master = page, Detail = pane, IsDetailOpen = settings.ShowsDetails };
  content.DetailOpenChanged += (_, _) => settings.ShowsDetails = content.IsDetailOpen;
  ```
- **A chart**: `MatChart` draws bars, lines or a ring from the values and the texts the program gives it, in the colours of the web chart; the same numbers are a table one click away.
- **Signing in to a server** (`DESK-14`): `MatDeviceClient` goes the whole way (the server gives a code and a page, the browser opens, the program polls until the person has decided) and `MatTokenStore` keeps the key
  of this computer (DPAPI, the keychain; on Linux `IsProtected` is false and the program says so). Both need nothing but System, name no program and have no words of their own: every end is an `Outcome`,
  and the program has the sentence. The server has the two addresses `device/start` and `device/poll` under its API path (`BasePath`); an error is read from `code` (problem details) or from `error`.
  A .NET server has them from MatPlatform (`MatDeviceSignIn`, [PLATFORM.md](PLATFORM.md) "Devices").

  ```csharp
  using var client = new MatDeviceClient(new MatDeviceClientOptions(serverUrl, "example-desktop", MatDeviceClient.DefaultDeviceName("Example")));
  var result = await client.SignInAsync(progress: new Progress<MatDeviceStart>(start => page.ShowCode(start.UserCode, start.VerificationUrl)), cancellationToken: cancel.Token);
  if (result.Outcome != MatDeviceOutcome.SignedIn)
  {
      page.Message.Show(SentenceFor(result.Outcome), MatInfoSeverity.Error);                // the log gets result.Detail: no key is in it
      return;
  }

  var store = new MatTokenStore("com.example.desktop.server");
  settings.Key = store.Save(connectionId, result.Token!);                                   // later: store.Read(connectionId, settings.Key), store.Delete(connectionId)
  ```
- **Document programs** (`DESK-11`, section 2a): `MatRibbon` draws a `MatRibbonDefinition` (tabs, groups and items as plain C#, free of any user interface, so that a web app can draw
  the same definition), `MatBackstage` is the view behind the file tab, `MatStatusBar` the bar under the document with the zoom, `MatQuickAccess` the small buttons of the title bar.
- **The tray**: `MatTrayMenu` builds the menu of `TRAY-01` in its order whatever order a program adds its items in (and has no Uninstall), `MatTray` shows it with Avalonia's tray icon and
  handles the clicks of `TRAY-03`, `MatTrayIcons` draws the dot of the state (`TRAY-02`), `MatNotification` is the notification of `TRAY-04` and `MatInfoWindow` the Info window of `TRAY-05`; `MatDialogChrome` is the header and the footer of Info and the setup, for a program's own dialogs too.
- **The setup**: `MatSetupWindow` is the one window of `SETUP-01` for Setup, Update and Uninstall, with the steps of `SETUP-02` as building blocks (`MatSetupStep.Welcome`, `Role`, `Connect`,
  `WithOptions`, `Finish`, `Uninstall`; Progress is the window's) and the work as a callback that reports its steps.
- **A tray that stays WinForms** (`AGENT-05`) takes the part without Avalonia: `tools/matdesktop-copy.js <folder> --winforms` copies the tokens (`MatPalette.For(accent, dark).Surface` ...),
  the icons of the sprite as segments (`MatIconPaths`, stroked into a `GraphicsPath`: the README has the lines, instead of Segoe Fluent glyphs, `DESK-09`), `MatText`, `MatVersion`, `MatState`,
  `MatTrayMenu` and `MatSingleInstance`; `--tokens-only` takes the three files of the tokens.

## 2. Desktop programs (DESK)

- **Avalonia, once for every system** (`DESK-01`, Should). C#, Avalonia 11, the current .NET (10), one project for Windows, macOS and Linux. What differs (title bar, tray, autostart,
  paths, installer) sits behind `OperatingSystem.IsWindows()` / `IsMacOS()` in one class each, never in a second project. WinForms and WPF are not used for new programs.
- **Colours from the tokens** (`DESK-02`). `matui.tokens.css` is the source of names and values; MatDesktop generates them into its theme, a light and a dark dictionary whose brushes are
  named after the tokens (`Mat.Surface`, `Mat.Surface2`, `Mat.Border`, `Mat.Text`, `Mat.TextMuted`, `Mat.Accent`, `Mat.AccentSoft`, `Mat.Success`, `Mat.Warning`, `Mat.Danger` ...); a window uses
  `{DynamicResource ...}` and never a literal colour. A program writes no theme file of its own. The appearance is a setting **System / Light / Dark** ("Erscheinungsbild": Wie das System, Hell, Dunkel),
  saved per user; System follows the operating system and changes with it. Selected is a tint, never a bar (`COLOR-08`).
- **A title bar of its own** (`DESK-03`). `ExtendClientAreaToDecorationsHint` with the chrome hints that the system needs. Left: the logo (32 px) and the name or word mark. Middle: the search
  or the main actions (ThixClip: the search, Pause, the global shortcut as a chip). Windows: minimise, maximise/restore and close at the right, drawn by the program in the shape of the
  system, each with a tooltip and a name (`Schließen (Esc)`). macOS: the traffic lights belong to the system; the program hides its own caption buttons and leaves room at the left. The bar is dragged with `BeginMoveDrag`, a double click
  maximises. `Title` is still set (task bar, Alt+Tab, screen readers).
- **The menu of the web** (`DESK-04`). The left menu of the shell (`SHELL-01`): items with icon and label, the current one tinted, a separator, Settings. At the foot the version
  (`Version 1.4.2 · release`, `SETUP-07`), which opens About, and the button that folds the menu to a **rail of 68 px** (remembered; the open menu is 248 px, 210 px in a window narrower than 900 px).
  Settings and About are pages of the main window. Settings are rows of a title, a sentence and a control at the right, grouped in tabs when there are many (ThixClip: General, Recording,
  Cloud, Updates, Advanced).
- **A long menu has groups and counts** (`DESK-13`, Should), as the menu of the web has: the entries of no group first (Today, Tasks), then groups with a quiet title in sentence case, below the line
  connections and Settings. A count is grey while it only informs and tinted when something waits; above 99 it reads `99+` (`SHELL-14`). On the rail the title is a line and the count a dot, and the tooltip
  says it in words ("Invoices, 3 overdue"), as a screen reader does. In a low window the groups scroll and the entries below the line stay.
- **The pages of the web** (`DESK-12`, Should). Every page has the same frame, 32/24/32/20 around it: the title (26 px) with its buttons at the right, a sentence, the message line, the toolbar, the content, and in one
  line below it the actions (New, Edit, a gap of 32, Delete) at the left and the pager at the right. In a window the filters and the order may be choices in the toolbar: they act at once, and there is no link
  to share (`LIST-03` keeps them in dialogs on the web). A row is chosen with the tint and the line of the accent (`COLOR-08`) and opened by a double click or Enter. An error of a form stands at its field,
  opens the tab the field is on and puts the focus into the field (`FORM-24`); an error without a field, or whose field is hidden, stands in the message line.
- **A list may have details beside it** (`DESK-15`, May), the preview of the web (`LIST-20`) in a window: 420 px at the right, on the second surface behind a line, from 1100 px that list and details have together (the menu
  is not counted: with the open menu of 248 px a window of 1348). They only show; `Open` leads to the page, and so do a double click and Enter in the list, at every width. F6 goes to and fro, Escape closes them.
  A button of the page opens them again (the icon `sidebar`), and the program remembers the choice.
- **Sign in in the browser** (`DESK-14`, Should). The page Connections asks for the address of the server, then the browser does the rest: no password and no key in the program. While it waits the page shows the code, a button
  that opens the page again and Cancel. The key goes into the store of the user and nowhere else; an agent without a person in front of it is paired with a code instead (`AGENT-02`, `AGENT-03`).
- **One instance** (`DESK-05`). A named mutex and a named pipe per user (ThixClip: `ThixClip.ShowWindow.<user>`); the second process writes to the pipe (show the window) and ends. On
  macOS and Linux a lock file and a Unix socket do the same, in a folder of the user; on Linux not the named mutex of .NET, which knows only the starts of its own session of the kernel (a terminal, the menu and the
  autostart are three). Somebody signed in at two desktops has the program once on each. On macOS and Linux the next end of the pipe opens before the one that was taken closes: the socket goes with the last end, and
  with it the second starts in its queue.
- **Close hides, Quit ends** (`DESK-06`). `ShutdownMode.OnExplicitShutdown`. Close, Escape in the main window and Alt+F4 hide the window. Only **Quit / Beenden** in the tray menu (and the app
  menu of macOS, ⌘Q) ends the program. Started by autostart (`--autostart`, `--tray`) the program starts hidden in the tray.
  The main window starts where it was (`MatWindow.RestorePlacement`, the rule of `MatWindowPlacement`): wholly on the screens connected now it keeps its place, size and state; wholly or partly
  outside of them it gets its default size centred on the primary screen; maximised or in full screen it starts so again, on the screen where it was visible or else on the primary one, with normal bounds that fit.
- **The keyboard** (`DESK-07`). Tab order, arrows in lists, Enter for the default action, Escape to close or go back, a visible focus ring in the accent. A shortcut is in the tooltip:
  `Anheften (Strg+P)` / `Pin (Ctrl+P)`, on macOS `⌘P`. A list may name its keys in a line at its foot (ThixClip: ↵ Einfügen, ↑↓ Auswählen, Strg D Favorit ...). Icon-only buttons have
  `AutomationProperties.Name` and a tooltip with the same words.
- **German and English** (`DESK-08`, Should). Every text in both languages, as a pair where it is used (`T("Speichern", "Save")`, `{mat:T Speichern, Save}`), chosen by the system (German for
  `de-*`, English otherwise) or by the setting Language (`MatLanguageRow`), which takes effect at the next start (`MatRestart`). `MatLanguage.Apply` sets the cultures of the process, so MatDesktop,
  the core library and a domain package follow one choice. The concept, the checklist for a program and the checks: [LANGUAGES.md](LANGUAGES.md).
- **Icons from the sprite** (`DESK-09`). MatDesktop carries every symbol of `matui-icons.svg` as a geometry (`MatIcon.search`, `MatIcon.pin` ..., generated by `tools/desktop.js`), which the
  control `MatIcon` strokes like the web does (2 units on the grid of 24, round caps). No Segoe Fluent Icons, no Font Awesome, no emoji. An icon the sprite lacks is added to MatDesign first.
  The app icon, the tray icon and the logo are drawn from the same mark (`tools/render-icons.js`).
- **Policies** (`DESK-10`, May). Windows: `HKLM\SOFTWARE\Policies\<Product>` (DWORD values), macOS: a configuration profile for the bundle id. Names say what they do: `LockConfiguration`,
  `DisableCloud`, `DisableUpdates`. A locked setting is shown, turned off, with "Von deiner Organisation festgelegt" / "Set by your organisation".

- **A ribbon instead of the menu in a document program** (`DESK-11`, Should). A program whose main window edits one document (a text, a sheet, slides) shows its commands in a ribbon
  under the title bar, not in the menu of `DESK-04`; section 2a says how.

## 2a. Document programs (DESK-11)

The office programs (ThixWrite, ThixCalc, ThixShow) edit one document in one place; people who come from an office program look for its functions in a ribbon. Their main window is, from the
top (MatDesktop has every part):

1. **The title bar** (`MatTitleBar`, `DESK-03`): logo and name, the **quick access** (`MatQuickAccess`: Speichern, Rückgängig, Wiederholen; small icon buttons `MatButton.Quick` that share
   the state of the ribbon's items), the name of the document, in the middle the search ("Was möchten Sie tun?": commands and the document), the caption buttons. `BrandWidth` is the width of
   the logo and the name (there is no menu to stand over).
2. **The ribbon** (`MatRibbon`) **takes the place of the menu** of `DESK-04`: Datei | Start | Einfügen | Layout | … | Ansicht.
   - **Datei** is the first tab, filled with the accent; it shows no commands but opens the **backstage**.
   - A tab is groups with their **labels** under them (sentence case), the dialog of a group behind the small arrow at its label. A command is large (the icon over the label: the main
     commands, Einfügen, Neue Folie), medium (the icon and the label in a row, three rows in a column) or small (the icon alone, in rows: Fett, Kursiv). Every command has a tooltip with its
     label and its shortcut (`Fett (Strg+Umschalt+F)`, `DESK-07`) and its label as the name for a screen reader.
   - **Contextual tabs** (Tabelle, Bild) show only while their object is selected, after the other tabs and a thin line, in the accent text on a tint of the accent.
   - Checked is the **tint of the accent** behind the whole command (`COLOR-08`); one of a choice (the alignments) stays checked when it is pressed again. A gallery's chosen entry is the
     tint with the accent line all around.
   - **Folding**: Ctrl+F1 (⌥⌘R on macOS), a double click on a tab, the chevron at the bottom right; folded, a click on a tab shows its commands over the document until one is used, and the
     pin puts the ribbon back. The program **remembers** the choice (`CollapsedChanged`).
   - **A narrow window**: the groups shrink in rounds in an order the program gives (`ShrinkOrder`, lower first, the same order from the right): large commands become medium, medium ones
     small, then a group becomes one button with its icon and label that opens the group in a flyout. Never a scroll bar.
   - **Keyboard**: Alt (or F10) shows the **key tips** of the tabs (Datei is `D`, in English `F`), the letter of a tab those of its commands, Escape goes back a step and at last gives the
     focus back to the document; Alt with the letter of a tab goes there at once. The arrow keys walk the tabs and the commands; the wheel over the tabs changes the tab.
   - The commands of the ribbon are **described as data** (`MatRibbonDefinition`: plain C#, nothing but System, no language of its own): the web apps of the office programs draw the same
     definition, and the editor pushes the state of the selection into it (enabled, checked, a value) on every change without building anything again; a state reaches every item of its id,
     the ribbon's and the quick access's.
3. **The document** on the background (`Mat.Bg`), its pages on the surface.
4. **The status bar** (`MatStatusBar`): at the left what the document says (Seite 2 von 5, 1.204 Wörter; in a sheet the sum and the count of the selection), at the right the zoom: minus,
   a slider (10–100 % on its left half, 100–500 % on its right half), plus, and the percent, which opens the zoom dialog.

**The backstage** (`MatBackstage`) covers the window **below the title bar** (the window can still be moved and closed): a column at the left like the menu, the arrow back at its top,
the entries Neu, Öffnen (Dieser PC, the cloud, Zuletzt verwendet), Speichern, Speichern unter, Drucken, Exportieren (PDF), below a line Konto and Optionen; **at its foot the version
(`Version 1.0.0 · release`, `SETUP-07`), which opens About** as the version at the foot of the menu does in the other programs. At the right the page of the entry; About is a page without
an entry (no entry is current while it shows). Speichern runs and closes the backstage; Escape and the arrow close it. Opened by the keyboard (Alt, D; Enter on Datei) the focus ring stands on
the entry, opened by the mouse it does not (`DESK-07`: the ring shows where the keyboard is). Lists inside it (Zuletzt verwendet, a dialog of the files of the drive) follow the rules of lists: the toolbar above, the actions under the list at
the left, Delete apart (`LIST-03`).

### Window sizes

Sizes in device-independent pixels.

| Window | Size | Notes |
| --- | --- | --- |
| Main window | 1180 × 760 at the first start, at least 760 × 460 | size and place remembered |
| Title bar | 68 high | logo 32 |
| Menu | 248 wide (210 under 900), rail 68 | |
| Ribbon of a document program | 139 high (tabs 34, commands 76, their labels 18), 34 folded | `DESK-11`; rows of 24 |
| Backstage | the window below the title bar; its column 248 | `DESK-11` |
| Status bar | 28 high | `DESK-11` |
| Setup | 600 × 560, fixed | `SETUP-01` |
| Info window of a tray | about 630 × 500 | `TRAY-05` |
| Notification of the program's own | 360 wide, 7 s | bottom right above the task bar, a click opens the program |
| A small dialog (Pause) | 400 wide | Cancel and the primary button at the bottom |

## 3. The tray (TRAY)

**The menu** (`TRAY-01`), in this order; items a program does not need are left out, the order stays:

| # | English | German | When |
| --- | --- | --- | --- |
| 1 | `<App> 1.4.2` (disabled) | `<App> 1.4.2` | always |
| 2 | the state in words (disabled) | `Läuft`, `Wartet`, `Gestoppt`, `Nicht eingerichtet` | always |
| | separator | | |
| 3 | **Open `<App>`** (bold, default) | **`<App>` öffnen** | always: the window, or the web page, or Info |
| 4 | the program's own items (recent entries, Pause / Resume) | `Pausieren` / `Fortsetzen` | between separators |
| 5 | `Info …` | `Info …` | |
| 6 | `Set up …` / `Settings …` | `Einrichten …` / `Einstellungen …` | |
| 7 | `Open log folder` | `Log-Ordner öffnen` | |
| 8 | `Install update …` | `Update installieren …` | only while an update waits |
| | separator | | |
| 9 | `Start service …`, `Stop service …`, `Restart service …` with the shield | `Dienst starten …`, `Dienst beenden …`, `Dienst neu starten …` | services only |
| | separator | | |
| 10 | `Quit` | `Beenden` | always, last |

There is **no Uninstall** in a tray (owner, 2026-10-30): a program is removed in Installed apps, which opens its setup (`SETUP-04`). An agent's tray may offer "Hide icon" ("Symbol
ausblenden") before Quit; it ends the tray like Quit and is undone in the setup.

**The states** (`TRAY-02`) are a dot at the bottom right of the icon, with a gap between the dot and the mark (a cut-out, so that it works on any task bar), drawn at runtime: green running (`--mat-success`), amber waiting or attention (`--mat-warning`), red stopped or error (`--mat-danger`), grey not set up. A desktop program may add its own (ThixClip:
paused, a pause sign in amber). The state is also in words: the second line of the menu, the tooltip (`Monitoring Agent: connected`) and the Info window. macOS uses a template image (black
on transparent, `@2x` too); a state there is a black shape (a pause sign), not a colour. Windows uses an `.ico` with 16, 20, 24, 32, 40, 48, 64 and 256 px.

**Clicks** (`TRAY-03`): Windows, left click = the default item, right click = the menu; macOS and Linux, any click = the menu.

**Notifications** (`TRAY-04`) only for what the user did not cause: the connection was lost or came back, an update is ready, an approval came through. Never for Pause, a restart or a
setting the user just changed; never with a token. A notification of the program's own (Avalonia has none of the system on every platform) is 360 px, stays 7 s, and a click opens the
program.

**Info** (`TRAY-05`) is the one window of a tray: a header (logo, name, "Info"), the state as a dot, a word and one sentence, the facts as rows (machine, server or port, mode, started,
version, data folder, what else matters), and the footer with `Version 1.4.2 · release` at the left and **Open** (if there is a page), **Log folder**, **Close** at the right. Further
windows (connection details, set up) are reached from the menu or from a button of Info.

## 4. The setup (SETUP)

**One window** (`SETUP-01`) for Setup, Update and Uninstall ("Einrichtung", "Update", "Deinstallation"): 600 × 560, fixed. Header: logo (44), the name, the mode. Footer: `Version x ·
channel` at the left, the buttons at the right: the primary action, Back, Cancel. The look is a wizard of the web (`FORM-26`): one step, its title, what it asks.

**The steps** (`SETUP-02`): **Welcome** (what will happen, where to, with which rights) → **Role** (only if the program has roles: the Matmon instance asks for Server or Probe) →
**Connect** (only where it pairs, `AGENT-02`: the address and the code, checked at once) → **Options** (switches with the safe choice set: start at sign-in, desktop shortcut, automatic
updates, file types – a desktop program builds them from its `installer.json`, `SETUP-08`; for a service the port, the firewall rule, run as user / system / service) → **Progress** (a bar, the list of steps with ✓; no Cancel, the window cannot be closed) →
**Finish** ("`<App>` ist bereit", "`<App>` jetzt starten" on; an agent that others connect to shows host, port, password and fingerprint, each with Copy). An **update** asks nothing:
Welcome says which version is installed and which comes, then Progress and Finish; the settings are kept.

**Rights** (`SETUP-03`). A desktop program installs **per user without administrator rights** to `%LocalAppData%\Programs\<Product>` (macOS `~/Applications`), the single file is its own
setup: started from anywhere else it shows the setup, `--uninstall` removes it. The Welcome step says it: "Wird für dein Benutzerkonto installiert – ohne Administratorrechte – nach ...".
An agent or service needs administrator rights, says so on Welcome and elevates once when the install starts (UAC); the tray and Info never run elevated.

**Installed apps** (`SETUP-04`). Every program writes its uninstall entry (per user under HKCU for a desktop program, HKLM for a service): DisplayName, Publisher, DisplayVersion,
DisplayIcon, EstimatedSize, UninstallString, QuietUninstallString. The uninstall opens the same window in the mode Uninstall: what will be removed, **"Auch meine Daten löschen" /
"Also delete my data"** off (ThixClip: "Auch meinen Verlauf löschen"), a danger button ("Deinstallieren" / "Entfernen"), Cancel.

**Without a window** (`SETUP-05`):

| Command | What it does |
| --- | --- |
| `<product>.exe --quiet [options] [--start]` | a desktop program installs itself for the user without a window; `--start` starts it afterwards (a tray program hidden in the tray) |
| `<product>.exe --update [options]` | updates the installed program without a window (what the program does after an update stays, e.g. the restart in the tray) |
| `<product> --configure [options]` | applies the options to the installed program, copies nothing and ends; Windows and macOS (`<App>.app/Contents/MacOS/<App> --configure …` after the bundle was copied) |
| options (`SETUP-08`) | `--desktop-shortcut=yes\|no`, `--autostart=yes\|no`, `--automatic-updates=yes\|no`, `--file-types=.a,.b\|none\|default` (with or without the dot, any case, only extensions of `installer.json`) |
| `<product>.exe --uninstall [--quiet]` | removes it (quiet: without a window, the data kept) and its file types |
| `<product>.exe --autostart` / `--tray` | how autostart starts it: hidden, in the tray |
| `<product>-agent install --quiet --url <server> --code <code>` | an agent enrols, then installs the service and the tray |
| `<product>-agent uninstall [--delete-data]` | removes the agent; its data (token, certificate, log) stays unless `--delete-data` (`SETUP-04`) |
| `msiexec /i <product>-agent.msi /qn URL=<server> KEY=<rollout key>` | the same as an MSI, for Intune, GPO and the like |
| the Matmon instance: `setup.exe /silent ...` | the existing form; new setups use `install --quiet` |

Exit code 0 when it worked, anything else with a message on stderr and in the log. A quiet install that lacks a value fails at once. An option that is not given takes its default on a
first install and keeps what an installed program has. An unknown option, a wrong value, an option or an extension the program does not offer, or options without `--quiet` / `--update` /
`--configure` end with **exit code 2**, the message on stderr and in the log, and **nothing installed**. A bare `--autostart` (no `=`) stays the argument of the start at sign-in.

**Updates** (`SETUP-06`). A manifest per channel (`release`, `nightly`):
`{ "version": "1.4.2", "channel": "release", "buildNumber": 212, "installer": { ... }, "packages": { "win-x64": { "file": "<Product>Setup.exe", "sha256": "..." }, "osx-arm64": { ... } } }`
(`installer` is the program's `installer.json`, `SETUP-08`). The program downloads,
checks the SHA-256, runs nothing that differs, starts the new version, which has to confirm its start (a file or a call) within a set time; otherwise the old version is put back and
the version is marked failed, so that it is not tried again and again (the agents keep `pending.json` and `last-update.json` for it). Users and the policy `DisableUpdates` can switch automatic updates off.

**A Mac ends what a program leaves behind.** A program started at sign-in is the job of a LaunchAgent, and launchd kills the rest of its process group when it ends; after a program of the Dock
that was opened by hand, the login window sends SIGTERM about a second later. The script that replaces the bundle therefore starts with `MatDetached.Start("/bin/sh", script)` (its own process
group, SIGTERM ignored), and the program itself starts again with `open` (`MatRestart`), never as a plain child. Try an update from the autostart too, not only from Finder:
`launchctl bootstrap gui/$(id -u) ~/Library/LaunchAgents/<label>.plist`.

**A Mac whose display sleeps** starts no window: Avalonia ends the program with "not able to start the RenderTimer", -6661. A program that runs is not disturbed, so an automatic update
must not replace it then: `MatDisplay.PostponeUntilOn(…)` is the first line of the check that installs updates on its own, and `MatDisplay.WaitUntilOn(args)` stands right before the start of
Avalonia for every other start (autostart, a restart by the system). Try it on a Mac: `pmset displaysleepnow`, then `open -n <App>.app`; `caffeinate -u -t 5` wakes the display.

**Installed by MatLauncher** (`SETUP-06a`, MatLauncher `docs/MANAGED-APPS.md`). A program MatLauncher installed does not update itself: MatLauncher keeps a file per app in
`%LOCALAPPDATA%\Thix\MatLauncher\managed` (macOS `~/Library/Application Support/Thix/MatLauncher/managed`) that names the app's program and the launcher. Every
desktop program carries `LauncherLink` in its Core (a copy of MatLauncher `tools/app-side/LauncherLink.cs`; a new program: `node tools/managed-rollout.mjs <repo>`
there): while `LauncherLink.IsManaged`, `UpdateService.CanUpdate` is false and Settings › Updates shows the card "Updates kommen über den MatLauncher" with "Im MatLauncher
öffnen" (`--show-app <id>`). The launcher never updates a program while it is open – it waits until it is closed or asks. Without the launcher the program updates itself.

**The version** (`SETUP-07`) reads `Version 1.4.2 · release` (`Version nightly-212-20261115 · nightly`, `Version local-20261115 · local`) at the foot of the menu, in About, in the footer of
the setup, in Info, and in Installed apps; the first line of the tray menu is the name and the number. A local build says that it gets no updates.

**Install options** (`SETUP-08`). Every desktop program has an `installer.json` (camelCase; an option that is missing is not offered; `"fileTypes": []` when it has none):

```json
{
  "desktopShortcut": { "default": false },
  "autostart": { "default": true },
  "automaticUpdates": { "default": true },
  "fileTypes": [ { "extension": ".md", "name": "Markdown-Notiz", "default": true } ]
}
```

It is embedded in the program (a resource `installer.json`) and is the `installer` of its update manifest (`SETUP-06`, CI copies the file into the manifest). The Options step of the
setup (`SETUP-02`) builds its switches from it (a file type is a switch of its own); MatLauncher and ThixInstall read it from the manifest, ask the same questions with the same defaults
and pass the answers to the quiet install (`--quiet` / `--update` / `--configure` with the options of `SETUP-05`). File types are registered **per user, without administrator rights**:
on Windows a ProgID `<Product>.<ext>` under `HKCU\Software\Classes` (the name, `DefaultIcon`, `shell\open\command` = `"<exe>" "%1"`), the ProgID in `.<ext>\OpenWithProgids` and as the
default of `.<ext>`, `Applications\<exe>\SupportedTypes`, then `SHChangeNotify`; on macOS the bundle's `Info.plist` declares every file type of `installer.json` (`CFBundleDocumentTypes`,
`LSHandlerRank` Alternate, role Editor or Viewer, written by the packaging script) and the chosen ones get the program as their default handler in Launch Services
(`LSSetDefaultRoleHandlerForContentType`). The uninstall removes them. A program with file types **opens a file given as its first argument**, and a second start with a file hands it
to the running instance (`DESK-05`). The model is ThixFred (`InstallerOptions`, `FileAssociations`, `MacFileAssociations`).

## 5. Agents (AGENT)

**Names** (`AGENT-01`), for a product called Matmon:

| What | Name |
| --- | --- |
| Service and display name | `Matmon Agent` |
| Program | `matmon-agent.exe` (`matmon-agent` on Linux and macOS) |
| Autostart value of the tray (HKLM\...\Run) | `Matmon Agent Tray` |
| Data on Windows | `%ProgramData%\Matmon Agent` (an ACL of SYSTEM and Administrators, not inherited) |
| Data on Linux | `/etc/matmon-agent`, `/var/lib/matmon-agent`; the unit `matmon-agent.service` |
| Status channel | the pipe `matmon-agent-status` |
| Start menu, Installed apps | `Matmon Agent` |

**Pairing** (`AGENT-02`). The server gives out an **enrolment code** (single use, short-lived, `K7QM-4TXC-9RHA-B2NW-P6FE`) or a **rollout key** with a prefix (`mmr_...`) for many machines,
which may wait for an administrator's approval (the tray shows Waiting, amber). The setup **enrols first and installs after**: a bad code installs nothing. An agent that is itself the
server (the Matgate Agent: Matgate connects to it like to an RDP host) shows host, port, password and the SHA-256 fingerprint of its certificate on Finish and in "Connection details",
each with Copy.

**Secrets** (`AGENT-03`). The token stays in the service and its data folder. The status pipe carries a snapshot (state, version, server, last contact) and never the token, so any local
user may read it. No secret in a notification, a log, Info or the tooltip. Where the user must copy one, it stands in one window with Copy and the sentence "Das Token ist der einzige
Schlüssel zu diesem Rechner – nur in Matgate eintragen."

**Service and tray** (`AGENT-04`). The work is a Windows service, a systemd unit or a launchd daemon. The tray is a separate process in the user's session (autostart `<Product> Agent Tray`),
it reads the pipe and asks the service, elevated, to start, stop or restart. Quit ends the tray only.

**WinForms** (`AGENT-05`, Should). The trays and setups of the Matmon Agent, the Matmon instance and the Matgate Agent are WinForms and may stay so. They share one chrome (a header
of 84 px on the surface with the mark, a footer of 58 px on the second surface with the version at the left and the buttons at the right) and follow TRAY, SETUP and AGENT; their colours come from the tokens. A new tray,
setup or agent is Avalonia.

## 6. Pictures of the windows

Every desktop program and agent can **draw its windows into PNG files without a screen**, from fixed sample data and a pinned clock, **never from the data of the machine it runs on** (no real
computer name, user name, path or token). The pictures in each README, in `docs/images` and on the pages of Desktop and services are made that way, again after every change, in light and
dark mode:

- ThixClip (on MatDesktop): `ThixClip.exe --snapshot <folder>` writes `setup-welcome|options|progress|finish|update|uninstall-{light,dark}.png`, `main-history|settings|about|folded|paused-{light,dark}.png`,
  `dialog-pause|clear-history|viewer-{light,dark}.png`, `toast-{light,dark}.png` and the tray icons `tray-icon-windows[-paused].png`, `tray-icon-macos[-paused].png` (sample computer `ANNA-PC`, version 1.0.0).
  The headless UI tests (`Avalonia.Headless`) use the same sample data.
- Matgate Agent: `matgate-agent setup-preview <folder>` draws the setup steps, the uninstall, Info, the connection details and the tray menu (WinForms `DrawToBitmap`), light and dark,
  from sample data only (computer `ANNA-PC`, user `Anna`, a sample password, version 0.8.0.42). This site shows its Info, Finish with the connection details and Copy, the connection
  details, the update and the uninstall, each light and dark.

- MatDesktop: its tests draw every window of the library with a sample agent (`Matmon Agent`, computer `ANNA-PC`, version 1.4.2) when `MATDESKTOP_SHOTS=<folder>` is set:
  `dotnet test tests/MatDesktop.Tests --filter GalleryTests` writes `matdesktop-{info,setup-welcome,setup-connect,setup-options,setup-progress,setup-finish,setup-uninstall,main-open,main-folded,notification}-{light,dark}.png`
  and the tray icons `matdesktop-tray[-macos]-{running,waiting,stopped,notsetup}.png`; the window of a document program is a sample word processor in German ("Writer",
  `Quartalsbericht.docx`): `matdesktop-{ribbon,ribbon-narrow,ribbon-keytips,ribbon-insert,ribbon-collapsed,backstage}-{light,dark}.png`.
  The pages and the long menu are a made-up program "Example": `matdesktop-{pages-list,pages-form,pages-today,pages-narrow,pages-form-narrow,master-detail,master-detail-narrow,nav-groups,nav-rail}-{light,dark}.png`.

On this site the pictures are data: `src/MatDesign.Web/Services/DesktopFigures.cs` (page, file, alt text, caption, size, rules, the dark twin) and the files in
`src/MatDesign.Web/wwwroot/img/desktop` (named `app-*` for the desktop program, `agent-*` for the agent, `matdesktop-*` for MatDesktop). A new picture is a line there and its files; `DesktopPagesTests` holds the list, the
files and their sizes together. A pair is shown by the theme of the site (two `img` with `mat-brandmark--light` / `--dark`, lazy, so the hidden one is not loaded). The pictures are sample
material of the demo: on another template the pages show only their drawn specimens, with the company's names (`IDENT-09`).

## 7. Where the programs stand (2026-11-16)

- **MatDesktop** 0.3.2 (the toolkit, section 1a). ThixClip is on 0.2.0; 0.3.0 brings the ribbon, the backstage and the status bar of document programs (`DESK-11`), 0.3.1 what the first
  of them found (2026-11-19), 0.3.2 a word mark in the title bar that stays after a change of the window state (2026-12-03).
- **ThixWrite, ThixCalc, ThixShow** (the repository ThixOffice, planned 2026-11-18): document programs on MatDesktop 0.3.x, a ribbon instead of the menu (`DESK-11`).
- **ThixClip** is on MatDesktop (branch `feature/matdesktop`) and follows DESK, TRAY and SETUP. Left: German only (`DESK-08`); the DisplayVersion in Installed apps lacks the channel
  (`SETUP-07`); two notifications are for events the user caused (`TRAY-04`); macOS is not checked on a Mac.
- **ThixTunnel** differs: dark only, the Fluent icon font, its own colours, separate windows, a tray icon drawn in code with a status dot. It needs the tokens (`DESK-02`), the sprite
  (`DESK-09`), the menu in pages (`DESK-04`).
- **Matmon Agent and the Matmon instance**: the tray and the setup take their colours from the tokens. Left: light only (`DESK-02`); an update still asks through Options; administrator
  rights are asked at the start; the setup of the agent is not a wizard (`SETUP-02`); the progress bar is the green one of the system. The tray of the instance has no log folder, by design.
- **Matgate Agent** (branch `feature/agent-desktop-rules`): the tray menu in the order of `TRAY-01`, the amber state (`TRAY-02`), Quit, the tokens in light and dark; `setup-preview`
  draws sample data only (section 6). Left: German only (`DESK-08`); it knows no address of Matgate, so the default item is Info instead of Open (`TRAY-01`); the mode as the signed-in user
  is a sign-in task, not a service (`AGENT-04`).
- **MatHub Agent** (branch `feature/agent-desktop-rules`): an entry in Installed apps (`SETUP-04`), a tray with the state, Info and Quit (`TRAY-01`, `TRAY-02`, `TRAY-05`), the tokens.
  Left: light only (`DESK-02`); Segoe glyphs instead of the sprite (`DESK-09`; MatDesktop 0.2.0 has the sprite's icons as plain C# segments for WinForms, `MatIconPaths`); no setup
  window, the command line only (`SETUP-01`); no MSI (`SETUP-05`). Its start menu entry is "MatHub Kiosk": a decision of the owner against `AGENT-01`.
