# German and English in the desktop programs

A concept (2026-12-15), with MatDo (repository ThixDo) as the pilot. It says how a desktop program of the family speaks German and English (`DESK-08`), what MatDesktop gives it for
that (0.6.0) and how every other program follows.

## 1. Where the programs stand

On 2026-12-15 every desktop program of the family (the 26 Thix repositories and MatDriveDesktop) shows German only, whatever the system:

- MatDesktop itself is in both languages (`MatText`: title bar, menu, tray, setup, About, ribbon, status bar), but every program set `MatText.Language = "de"` in `App.Initialize`, so that its
  shell would match its pages.
- The pages, dialogs, tray items, notifications and the messages of the business layer are German strings in the code: about 200 to 1,100 per program, ThixOffice about 3,500.
- No program has a setting for the language.
- Domain packages are partly ready: `MatDo.Domain` has its texts in both languages (`Languages.Current`) and its quick add reads German and English words.

`DESK-08` (Should) asked for both languages and named `Strings.resx` as the way. None of the programs went that way, because it means a key per text, a second file per language and
a generated class that only Visual Studio writes. This concept replaces the way, not the goal.

## 2. The decisions

1. **Two languages, German and English.** A third is not planned. If one comes, section 7 says how the pairs become a catalogue.
2. **The system decides, a setting may override it.** By default, German for a German user interface (`de`, `de-AT`, `de-CH` ...) and English for every other one. The setting **Language**
   (Sprache) offers *Like the system (Deutsch)*, *Deutsch* and *English*. A language is named in itself and never translated. The setting belongs to the computer (the settings file of the
   program), not to a list, an account or the cloud.
3. **A change takes effect at the next start.** The row says *Takes effect after a restart* and offers *Restart now*. The pages of the programs are built in code once, and building every
   window again after a switch would be a source of bugs that a setting used once in a program's life does not justify. A restart takes a second and keeps the state (lists, the window place).
4. **A text is a pair at the place where it is used, German first.** In C# `T("Speichern", "Save")`, with values `F("{0} Aufgaben", "{0} tasks", count)`, in AXAML
   `Text="{mat:T Speichern, Save}"`. This is the same order as `T(de, en)` of MatPlatform, which the web apps use for their descriptions.
   - *Why not resx:* no key that can drift from its text, no file that can miss a text (a pair without its English does not compile), nothing to generate, no satellite assembly for the
     trimmed publish, and whoever reads the code sees both languages where the text is used. With two languages the pair is the smaller thing.
   - *The cost:* both languages are in the code. A review reads them there, and section 6 has the checks that find a text that is still German only.
5. **One choice for the whole process.** `MatLanguage.Apply(setting)` runs first in `App.Initialize`. It sets `CultureInfo.CurrentUICulture` and `CurrentCulture` and the defaults of every
   later thread. Everything else follows that one place without a reference to MatDesktop:
   - MatDesktop's own texts (`MatText.Language` is set too),
   - the program's pairs in its UI project (`MatLanguage.T`),
   - its core library, which has no MatDesktop: a copy of the one line `T(de, en) => (CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName == "de" ? de : en` (the culture of the process first: 0.6.1),
   - a domain package: `Languages.Current = MatLanguage.Code` for MatDo.Domain, the same for the others.
6. **Dates and numbers follow the same choice.** When the system has the chosen language its culture is kept (the user's own formats). Otherwise it is the chosen language with the region of
   the system (`en-DE`: English words, the euro, the week from Monday), else the language's default culture. A program never writes a date with a fixed pattern such as `dd.MM.yyyy` for a
   person to read; it uses the culture (`d`, `D`, `t`) or the dates of its domain package. Fixed patterns stay for files and logs (invariant culture).

## 3. What MatDesktop 0.6.0 gives a program

| Part | What it does |
| --- | --- |
| `MatLanguage` (only System) | `Apply(setting)`, `IsGerman`, `Code`, `Setting`, `T(de, en)`, `F(de, en, values)`, `Choices` (the three entries of the setting), `CultureFor` (section 2.6) |
| `TExtension` | `{mat:T Deutsch, English}` in AXAML; quotes around a text with a comma: `{mat:T 'Ja, gern', 'Yes, please'}` |
| `MatLanguageRow` | The setting row, ready for a settings page: the choices, the one in force chosen, `LanguageChanged` (to save), *Restart now* (`RestartRequested`) while another language is chosen |
| `MatRestart` (only System) | `Start()` starts the program again with the id of this process, and `WaitForPrevious(args)` in the first line of `Main` waits until the old process has ended, so the new one is the first instance (`DESK-05`) |
| `MatText` | The texts of the row in both languages (`language.*`) |

`MatLanguage` and `MatRestart` are in the `--winforms` copy too, so a WinForms tray takes the same choice.

## 4. What stays as it is

- **Data.** Names of files and folders a program writes (the folders of a list, `Eingang`), the JSON of a format, the records of a list. The built-in inbox is *Eingang* in the data and is
  shown as *Inbox* in English: a display name, chosen where it is drawn (`project.IsInbox ? T("Eingang", "Inbox") : project.Name`), never written into the record.
- **Names of products and of the user's things.** MatDo, MatCloud, a list called *Privat*, a project the user named.
- **Logs, problem reports and command line output.** They are written for the developer (English, invariant culture), as before.
- **The contracts** (MatCloud's, MatPlatform's): they carry their own words where a person reads them.
- **Words a user types into a program that reads them** (the quick add's *morgen* / *tomorrow*): the parser reads both languages whatever the setting.

## 5. How a program follows (the checklist)

1. Copy MatDesktop 0.6.0 (`node tools/matdesktop-copy.js <project>`).
2. `Program.Main`: `args = MatRestart.WaitForPrevious(args);` as the first line.
3. The settings: a value `Language` (`string?`, null = the system) in the program's settings record.
4. `App.Initialize`: replace `MatText.Language = "de";` with `MatLanguage.Apply(settings.Language);` before the theme and the first window, and set the domain package's language
   (`Languages.Current = MatLanguage.Code`).
5. The settings page: `<mat:MatLanguageRow x:Name="Language" />` right under *Appearance*; save on `LanguageChanged`, restart on `RestartRequested` (`if (MatRestart.Start()) ExitApplication();`).
6. Every text a person reads becomes a pair: pages, dialogs, the tray's own items, notifications, the setup's own words, the messages of the business layer that reach a person (a
   `BusinessException`), tooltips, `AutomationProperties.Name`, watermarks, the shortcuts written in a tooltip (`Strg` / `Ctrl`). Use `using static MatDesktop.MatLanguage;` in the UI project
   (a generic class with a type parameter `T` writes `MatLanguage.T(...)`) and `using static <Product>.Core.Infrastructure.Texts;` in the core library.
7. Plurals are written out: `count == 1 ? T("1 Aufgabe", "1 task") : F("{0} Aufgaben", "{0} tasks", count)`.
8. Fixed date patterns for a person become the culture's.
9. The tests (section 6), the snapshots in English, and one look at the English program on both systems.

## 6. How it is checked

- **The tests stay German.** A program's test projects call `MatLanguage.Apply("de")` once (a module initialiser), so the texts they look for are the same on a German computer and on the
  English runners of CI.
- **Every window in English.** A test per program opens every page, dialog and form in English and collects the texts that are drawn (`TextBlock`, `Content`, `Watermark`, tooltips,
  `AutomationProperties.Name`). It fails for a text with ä, ö, ü or ß or with a German word of a short list (`und`, `oder`, `nicht`, `keine`, `Aufgabe`, `Liste`, `Einstellungen` ...), except the
  sample data and names it lists. This finds what a review overlooks.
- **The source.** A test of the core library lists the string literals with ä, ö, ü or ß that are not the first argument of `T` or `F`, except the files and lines it lists with a reason (the
  data of a format, a parser's keywords). It keeps a new German-only text from coming back.
- **The snapshots** are drawn in both languages (`--snapshot <folder> --language en`), and someone looks at the English ones before the program is released.

## 6a. What the pilot taught (MatDo, 2026-12-15)

MatDo (repository MatDoDesktop, branch `feature/languages`) has about 800 texts: 550 in the windows, 250 in the core library. With the checklist they became pairs in four
independent parts (pages, more pages, controls and dialogs, core) without one failing German test, and the English check found three texts that a review had missed. Notes for the next program:

- **Journal and history lines are data.** A list's journal keeps German summaries ("Datum, Priorität geändert"), the same on every computer. The history shows the ones it knows in
  English (`TaskService.SummaryText`); the journal itself is not changed.
- **The sample data follows the language** (the list *Personal*, the projects *Home and garden*, *Work* ...). So everything that finds a sample by its name (the snapshot, the self test)
  finds it through the same pair. The self test runs in German.
- **A comparison with a text breaks in English.** For example `group.Title == "Überfällig"` became `T("Überfällig", "Overdue")`. Search for `== "` before calling a program done.
- **Constants become properties.** A `const string` with a text becomes `static string X => T(...)`, and a value computed once at start is fine because the language only changes with a restart.
- **A generic class with a type parameter `T`** writes `MatLanguage.T(...)`. The compiler says where.
- **Names on the disk stay German and say so.** In English: "MatDo creates readable folders here, named in German: Projekte, Aufgaben ...". The English check lists such parts as allowed.
- **Data a domain package has in one language** (MatDo.Domain's palette names) is mapped in the program until the package has both.
- **The snapshot stores the language it draws in** (`AppSettings.Language`), else the setting row offers a restart in the pictures.
- **The test app starts the program again.** `App.Initialize` applies the language of the settings, so a test that pinned German before the app started is English again on an English runner of CI
  (it passed on the German development computer and failed in CI). The program has a language for tests that `Initialize` takes first (`App.LanguageForTests`), and a variable that plays an
  English system on any computer (`MATDO_TEST_SYSTEM_CULTURE=en-US`): run the tests once with it before a push.
- **Dates:** the date pickers take `ShortDatePattern` of the culture. In English on a German system that is `09/12/2026` (en-DE), as section 2.6 intends.

## 6b. MatPhoto, the second program (2026-12-16)

About 1,500 texts in six independent parts (four of the windows, two of the core library), done the same way; the English check found four things, none of them a missed text:

- **Work begun before the choice kept the old language.** A worker, a timer or an async flow keeps the culture it began with. The English test runs after German tests in one process,
  so a page drawn from such a flow was German. **MatDesktop 0.6.1** reads the cultures of the process (`DefaultThreadCurrentUICulture`), and a core library's one line does the same (section 2.5).
  In a program, the language is chosen before anything else starts, so this was only visible in the tests. It is still the safer rule.
- **Something read once per process** (the video engine's reason, "the video libraries are missing") keeps the language of its first reading. The test lists it as allowed.
- **Names a program makes once count as data.** The default presets of a new installation are named in the language of the program; after that they belong to the person and are synced as they are.
- **Names from a table of countries** (`RegionInfo` in German for the album names) are shown in the language of the program wherever they are only shown (`CountryDisplayName`). The album names on the disk stay German.
- **AI prompts** have a language setting of their own (`AiSettings.Language`); the program's language does not change them.

## 6c. MatPaper, MatBill and MatDesk (2026-12-16)

- **The tests need German formats, not only German words.** On the macOS runner (a US system) the German program formats numbers as the US region does (`29.99`), which is right
  for a person and wrong for a test that compares `29,99`. Every test project pins the formats to de-DE before the first `Apply` (`GermanTexts`); the variable that plays an
  English runner sets only the UI language.
- **Business documents are not the program (MatBill).** The paper, the PDF, the e-invoice, the mail draft to a customer, the defaults printed on them and the export's files stay
  German whatever the program speaks. Where the UI shows such a value (a payment method), the form stores the German value and shows a pair (`MethodLabel`).
- **Names of a library's catalog are data (MatPaper).** The default document types a new library gets stay German; the English check treats the catalog as data.
- **A program without settings follows the system (QuickDesk).** `MatLanguage.Apply(null)`; texts shared by two programs (`src/Shared`) use `T` of MatDesktop in both.
- **Word tables that already had both languages** (MatDesk's `DeskSettingsWords`, `UsbWords`, `AnonymousWords`) follow the program's language now instead of a language of their own.
- **Texts from another repository** (Mat.Agent in Matgate's submodule) stay as they are until that repository follows: the agent's report messages and installer names are German.

## 7. If a third language comes

The German text of a pair is its key. A tool can read every `T("…", "…")`, `F(…)` and `{mat:T …}` of a program into a catalogue (`de`, `en`, a column for the new language) and turn the calls into
`T("…")` that look the German text up. Nothing else of this concept changes. Until then the pair is simpler.

## 8. The rollout

1. **MatDesktop 0.6.0** (this branch): `MatLanguage`, `TExtension`, `MatLanguageRow`, `MatRestart`, the texts, tests; `DESK-08` names the pair instead of resx.
2. **MatDo (MatDoDesktop), the pilot** (done 2026-12-15, branch `feature/languages`): every page in both languages, the setting, the checks of section 6; what it taught is section 6a.
3. **The others, one pull request each**, in the order of use: MatPhoto (done 2026-12-16, section 6b), MatPaper, MatBill and MatDesk with QuickDesk (done 2026-12-16, section 6c), MatBill, MatDesk, MatDrive, MatLauncher, ThixOffice (the largest: the ribbon's words, the functions of
   ThixCalc already have locales of their own), then the rest. A program with a domain package raises it first when its texts are German only.
4. **The Mat web apps are not part of this.** MatUi and MatPlatform already speak both languages by the request; a web app's own pages are their own matter.
