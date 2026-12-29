# Rolling German and English out to a desktop program

The runbook of the rollout of [LANGUAGES.md](LANGUAGES.md) (read its sections 2, 4, 5 and 6a–6d first; 6d lists the traps the English check found in 21 programs). It is what was done for MatDo, MatPhoto, MatPaper, MatBill and MatDesk,
written down so that every other program goes the same way. `<App>` is the program's name as in its projects (`MatDo`, `MatPhoto` …), `<repo>` its folder under
`C:\Users\Matthias\Desktop\Development` (often still the old `Thix…` name). The finished programs are the models: their branch `feature/languages` is merged into `dev`,
the files are in `..\_wt\MatPaper-lang` (or the repository's `dev`).

## 1. The worktree

```
git -C <repo> fetch
git -C <repo> worktree add -b feature/languages ..\_wt\<App>-lang origin/dev   (git submodule update --init where the repository has submodules)
```

Never work in the repository's own checkout (other sessions use it), never on `main`.

## 2. The frame (one commit)

1. MatDesktop 0.6.1 or later: `node ..\_wt\MatDesign-lang\tools\matdesktop-copy.js src\<App>` (or MatDesign's `dev`). A program that links MatDesktop from another project (QuickDesk) takes it from there.
2. The core library's helper: a copy of `MatPaper-lang\src\MatPaper.Core\Infrastructure\CoreLanguage.cs` with the namespace changed. In the core `.csproj`:
   `<Using Include="<App>.Core.Infrastructure.CoreLanguage" Static="true" />`; in the UI `.csproj`: `<Using Include="MatDesktop.MatLanguage" Static="true" />`.
   A program without a core library needs only the second.
3. `AppSettings`: `public string? Language { get; init; }` next to `Theme`.
4. `Program.Main`, first line: `args = MatDesktop.MatRestart.WaitForPrevious(args);`.
5. `App.Initialize`: replace `MatText.Language = "de";` with `ApplyLanguage(LanguageForTests ?? SettingsService.Get().Language);` and add to `App`:
   `internal static string? LanguageForTests`, `public static string ApplyLanguage(string? setting)` (`MatLanguage.Apply`; also the domain package's `Languages.Current` where
   there is one) and `public void Restart()` (`if (MatRestart.Start()) ExitApplication();`). See MatPaper's `App.axaml.cs`.
6. The settings page: `<mat:MatLanguageRow x:Name="LanguageRow" />` right under *Erscheinungsbild*; in the code behind `LanguageRow.LanguageChanged` saves `Language`,
   `RestartRequested` calls `App.Instance.Restart()`, `Load` calls `LanguageRow.Show(settings.Language)`, the row is in the list of controls a locked configuration turns off.
   A program without settings (QuickDesk) calls `MatLanguage.Apply(LanguageForTests)` (the system decides).
7. `SelfTest.RunAsync`, first line: `App.ApplyLanguage(MatDesktop.MatLanguage.German);`.
8. `Snapshot`: the argument `--language <de|en>` (German without it), `App.ApplyLanguage(language)` after `SetupWithoutStarting`, and where the sample data is made
   `SettingsService.Update(settings => settings with { Language = MatDesktop.MatLanguage.Setting });`. See MatPaper's `Snapshot.cs`.
9. The tests: `GermanTexts.cs` in every test project, copied from MatPaper (`tests\MatPaper.Tests\GermanTexts.cs` for a project without UI, `tests\MatPaper.UiTests\GermanTexts.cs`
   for one with the app; the variable becomes `<APP>_TEST_SYSTEM_CULTURE`). They pin German words AND German formats (the macOS runner is a US system).
10. `dotnet build <App>.slnx` (0 warnings), commit: "MatDesktop 0.6.1 and the setting Language: …".

## 3. The texts (in parallel)

Count the German texts per file (a grep for string literals with ä/ö/ü/ß or common German words) and split the files into four to six parts of about the same size that do not
share a file: pages, more pages, the shell (settings, About, main window, App, setup, tray, `Ui.cs`) with controls and dialogs, the core's business layer, the rest of the core.
Each part goes to its own agent with the brief of section 6 (the agent edits only its files, builds nothing, runs nothing, commits nothing, and reports constants it turned into
properties, comparisons with texts and what it was unsure about). Then build, fix what the compiler says (a `const` used where a constant is needed, a generic `T`, a missing
space in AXAML after a long `{mat:T}`), and go through the reports: a comparison with a text in another file, a fixed text in `Snapshot.cs`, a word two agents translated in two ways.

## 4. The check

1. `tests\<App>.UiTests\LanguageTests.cs`: copy MatPaper's (or MatBill's for a program with records full of user text, MatDesk's for one with few pages) and change the pages it
   opens (`MainWindow.Show…`) and what counts as data (the sample's names, the catalog, the settings - collected, not typed).
2. `dotnet test <App>.slnx` (German) and once more with `<APP>_TEST_SYSTEM_CULTURE=en-US` (the UI language of an English runner): everything green, `LanguageTests` too.
   A German word the English check finds is either a missed text (pair it) or data (add it to what the test treats as data, with the reason).
3. `dotnet run --project src\<App> -- --snapshot <folder> --language en` and look at the main pages; `--snapshot docs\images` (German) and keep only the pictures that changed
   for a reason (the settings page with the row *Sprache*) - the rest differ by the date in a calendar icon or random colours.
4. `CLAUDE.md` of the program: the UI language sentence ("UI in **German and English** …"), the MatDesktop version, a bullet "Texts: German and English" (see MatPaper's), the
   snapshot option.
5. Commit "German and English: every text a pair (T/F, {mat:T}), the setting Language with restart, …", rebase on `origin/dev`, push `HEAD:dev`.
6. CI: `gh run list -R Real-TTX/<repository> --branch dev -L 1`; a repository that builds only by hand: `gh workflow run desktop.yml -R Real-TTX/<repository> --ref dev`.
   Watch it to the end (Windows and macOS); a red macOS job is most often a format (`29.99`).

## 5. What stays as it is

Data (files and folders on the disk, journal lines, JSON, records, the sample data), business documents (an invoice, its PDF, a mail to a customer), log lines and problem reports,
developer exceptions, protocol texts sent to another computer or a server, names of products, copies of other repositories (`MatDesktop/`, `MatCloud/`, submodules).

## 6. The brief of a text agent

Give each agent its files, the program's own words for its glossary, and this:

> Convert the German-only UI texts of `<App>` (worktree `<path>`) into German+English pairs, German first. Read `MatDesign\docs\LANGUAGES-ROLLOUT.md` section 6 and the
> program's `CLAUDE.md` (what is data). Edit ONLY these files: …  Do not build, run tests or commit (others edit other files at the same time). Report: files, how many texts,
> constants turned into properties, comparisons with texts (also in other files), what you were unsure about. Helper scripts in your own scratchpad folder.

**Helpers.** UI project: `T("Speichern", "Save")`, `F("{0} Aufgaben", "{0} tasks", count)` (string.Format in the culture in force; replace a `$"…"` a person reads), in a class or
method with a type parameter `T` write `MatLanguage.T(...)`, `MatLanguage.IsGerman` for a branch. AXAML: `Text="{mat:T Einstellungen, Settings}"`, quotes around a text with a
comma: `{mat:T 'Ja, gern', 'Yes, please'}`, an apostrophe in English as ’; `xmlns:mat="using:MatDesktop"` on the root; a text with a backslash (a registry path) is set from code.
Core: the same `T`/`F` (`CoreLanguage`; `CoreLanguage.T` in a generic method).

**Rules.**
1. Never change the German text: the first argument is byte for byte the old string (the tests look for it).
2. Natural, short UI English (sentence case, US spelling, "you"), the glossary below and the program's own words, the same word everywhere.
3. Plurals both ways: `n == 1 ? T("1 Aufgabe", "1 task") : F("{0} Aufgaben", "{0} tasks", n)`.
4. Dates and numbers a person reads follow the culture (`"d"`, `"t"`, `"g"`, `CultureInfo.CurrentCulture`); German output stays the same. Fixed formats stay for files, JSON, logs.
5. Keys: `T("Strg", "Ctrl")`, Umschalt Shift, Entf Del, Eingabe Enter.
6. Leave section 5's things as they are, comments, identifiers, XML doc comments.
7. Pair page titles, labels, buttons, menus, tooltips, watermarks, empty states, dialogs, notifications, tray items, setup texts, the messages of `BusinessException`/`StorageException`
   and every other message a person sees, `AutomationProperties.Name`, column headers.
8. A `const string` with a text becomes `static string X => T(...)`, unless a `case`, a pattern, an attribute or a parameter default needs a constant (then wrap where it is shown,
   or make the default null and choose the text in the body). A comparison with a shown text uses the same pair or compares something that is not a text.
9. Minimal edits, line endings as they were. If unsure whether a string is data or UI: look how it is used; still unsure: leave it and report it.

**Glossary.** Einstellungen Settings · Allgemein General · Erweitert Advanced · Erscheinungsbild Appearance · Hell Light · Dunkel Dark · Wie das System Like the system ·
Speichern Save · Zurück Back · Löschen Delete · Abbrechen Cancel · Schließen Close · Öffnen Open · Neu New · Bearbeiten Edit · Umbenennen Rename · Hinzufügen Add ·
Entfernen Remove · Papierkorb Trash · Wiederherstellen Restore · Ansicht View · Suchen Search · Ordner Folder · Datei(en) File(s) · Bibliothek Library · Liste List ·
Netzwerkfreigabe Network share · Freigabe Share · Anmelden Sign in · Abmelden Sign out · Im Browser anmelden Sign in in the browser · Verbindungen Connections ·
Verbinden Connect · Trennen Disconnect · Konto Account · Passwort Password · Benutzername User name · Adresse Address · Aktualisieren Refresh · Jetzt abgleichen Sync now ·
Nach Updates suchen Check for updates · Automatisch installieren Install automatically · Bei der Anmeldung starten Start at sign-in · Infobereich notification area ·
Menüleiste menu bar · Anwendung ins Tray minimieren Minimize to tray · Beenden Quit · Über <App> About <App> · Nur lesen Read only · Favorit Favorite · Farbe Color ·
Name Name · Beschreibung Description · Von deiner Organisation festgelegt Set by your organization · Importieren Import · Exportieren Export · Vorschau Preview ·
Verlauf History · Aufgabe Task · Erledigt Done/Completed · Heute Today · Morgen Tomorrow.

## 7. When the program is done

The program's line in LANGUAGES.md section 8 (with the date) and, when it taught something new, a line in section 6d - in MatDesign's `dev`.
