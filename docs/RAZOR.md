# MatUi's Razor helpers (.NET apps)

The toolkit draws its markup on the server for the .NET apps: the same classes as the catalogue, written once in `src/MatUi/Razor` (namespace
`MatUi.Razor`) and `src/MatUi/Pages/Shared`, so that no app and no product library keeps a copy of a form field, a toolbar or a pager. They know nothing of
an app or of a host: no data, no business layer, no app's CSS. MatCloud's modules from their products (docs/PRODUCT-MODULES.md: ThixContacts.Web,
ThixClip.Web, ThixCalendar.Web, MatDo.Web) take them from here instead of copying MatCloud.Core's.

## Taking it

- The NuGet package **`MatUi`** (GitHub Packages of Real-TTX, the version of the toolkit, `MatUiVersion`; tag `matui-v<version>`, published by
  `.github/workflows/matui-package.yml`), or a project reference to `src/MatUi` inside this repository.
- `_ViewImports.cshtml`: `@using MatUi.Razor` and `@addTagHelper *, MatUi`.
- The layout links the helpers' own few styles after its `matui.css`: `<link rel="stylesheet" href="~/_content/MatUi/css/matui-razor.css" />` (a library
  whose pages live in another app's layout links it from its pages, as it links its own stylesheet). Everything else the helpers draw is in `matui.css`.
- The page carries MatUi's sprite inline (`UiHtml.Icon` writes `<use href="#mat-i-<name>">`).
- An app that takes the package may take the whole toolkit from it instead of copying it (since 0.17.0): its head links `UiAssets.BootScript` and then every
  `UiAssets.Stylesheets` (the ten parts in the order of the bundle, then `matui-razor.css`), its body ends with `UiAssets.Script`, and it reads the sprite from
  `UiAssets.Sprite` in its web root. Without Studio data these files are byte for byte what a copy of the same version holds (the bundle joins the same parts in
  the same order). MatCloud does so.

## What is in it

| Piece | Use | Draws |
| --- | --- | --- |
| `<mat-field name label kind …/>` | a form field: label, hint, the error of the server (`ModelState`) at the field, what was typed again after a refused post | kinds `text`, `password`, `number`, `url`, `search`, `email`, `tel`, `date`, `time` (the browser's own), `textarea`, `select` (the select picker), `picker` (the select picker with a search; `multiple`, `select-all`, `clearable`, `create-url`, `suggest-url`), `tags` (a field of chips; the `options` are the suggestions; `max`, `strict`), `colour` (swatches and the free choice; `swatches="#b4235f:Beere,…"`, `clearable`), `date-picker` and `time-picker` (the toolkit's pickers, FORM-15: an optional one can be cleared; `min`, `max`, `step`), `radios`, `switch`, `check`, `file`, `otp` (a code of `length` digits, FORM-19); `min`, `max`, `step`, `pattern` on an input; `picker="sep=; max-length=20 duplicates"` passes more options of a toolkit picker as data attributes (names only); a `Choice` with a `Colour` (#rrggbb) draws its dot (COLOR-10). `required`, `optional`, `hint`, `placeholder`, `maxlength`, `options`, `full`, `show-if`/`show-value`, `msg-required` (FORM-01 … FORM-05) |
| `<mat-buttons save back delete-handler …>` | the row under a form, positive to negative: save, back, own buttons (the content), gap, delete (a submit with `formnovalidate` and `data-confirm`, its address keeps the page's query); a button whose attribute is not given is left out (`save="@(may ? "Speichern" : null)"`), and delete always asks | `mat-btn-row mat-btn-row--form`, `mat-btn--collapse` (on a phone the back and delete buttons show their icon only; a row of five or more the first one too) |
| `<mat-tabs label>`, `<mat-tab href active icon>` | the tab bar of an item whose tabs are pages: a `nav` named by its label, the current tab marked; a `class` of the page stands beside the toolkit's | `mat-tabs`, `mat-tab`, `is-active` |
| `<mat-table caption>` | a table with its wrapper and a caption for screen readers (TABLE-01 … 04); the other attributes of the element are the wrapper's, a `class` beside the toolkit's | `mat-table-wrap`, `mat-table`, `mat-sr-only` |
| `<partial name="_MatToolbar" model="ToolbarModel" />` | the toolbar of a list: search field, Filter and Sort dialogs, chips of the filters in effect, the views switch; one GET form (LIST-02 … 04); without a search (`ShowSearch = false`) the buttons at the left, the count at the right end | `mat-toolbar`, `mat-toolbar__views`, `mat-chips`, `mat-dialog` |
| `<partial name="_MatViews" model="SavedViewsModel" />` | the saved views of a list (LIST-19), the first child of `div.mat-list` before the toolbar: a link per view with its count, the form that saves the current one while it is `Changed`, the dialogs New view and Views (order, rename, delete); an action that is null leaves out its button | `mat-views`, `mat-dialog`, `mat-itemlist` |
| `<partial name="_MatColumns" model="ColumnsModel" />` | the dialog that chooses and orders the columns of a table (LIST-19), a GET with `cols`; the toolbar draws its button when `ToolbarModel.ColumnsDialogId` is `ColumnsModel.DialogId` | `mat-dialog`, `mat-itemlist` |
| `<partial name="_MatPager" model="PagerModel" />` | the pager directly under a list (LIST-06): first, last and two around the page | `mat-pager` |
| `<partial name="_MatEmpty" model="EmptyStateModel" />` | the empty state (LIST-11): the first item to create, or reset the filters | `mat-empty` |
| `<partial name="_MatFormSummary" model="ViewData.ModelState" />` | what the server refused, at the top of a form, each message a link to its field (FORM-03) | `mat-alert--danger` |
| `ToolbarModel`, `FilterField`, `FilterOption`, `SortOption`, `ViewOption`, `SavedViewsModel`, `SavedView`, `ColumnsModel`, `ColumnChoice`, `PagerModel`, `EmptyStateModel`, `Choice` | the models of the above (a `ViewOption` is list or tiles, a `SavedView` a saved list) | |
| `ListQuery` | reads `page`, `q`, a choice and `dir` from the query as the toolbar writes them, and `Columns(request, allowed, defaults, fixedKeys)`: `cols` repeated or with commas, only known keys, the fixed ones always there | |
| `UiHtml` | `Icon(name)` (a name that is no icon name is refused), `Initials`, `Number` (`12.345` / `12,345`), `Bytes` (`1,4 MB` / `1.4 MB`), `Text(key, args)` (a text of `UiTexts` as markup: the text escaped like a literal of the page, the arguments encoded like a Razor expression) | |
| `UiAssets` | the package's own files under `/_content/MatUi/`: `Stylesheets` (the CSS parts in the order of the bundle, then `matui-razor.css`), `Script`, `BootScript`, `Sprite` – an app that takes the package links these and keeps no copy of the toolkit | |
| `UiDates` | dates in the language of the texts in `Zone` (the server's unless the app sets one): `Stamp`, `Short`, `DayHeading`, `Ago`, `DayKey`, `Local` | |
| `UiTexts` | every word of the helpers in German and English: `Get`, `Format`, `Current`, `Add`, `Language`, `FallbackLanguage`, `BuiltIn`; `services.AddMatUiTexts(…)` | |
| `UiPageModel` | a base for page models: `Flash` / `FlashError` (TempData `Flash` / `FlashError`, the layout shows them), `Back` (only to a local address), `AddError`, `Ct` | |

## Attributes that are not given

An attribute that is empty counts as not given, so an expression can leave it out: `hint="@(isNew ? "…" : null)"`. Razor hands the null on as an empty
text, a helper cannot tell the two apart. Two take an empty text as their value: `show-value` of a field (shown while the other field is empty) and `href` of
a tab (this page). An option in `picker="…"` that is to be empty is written with its equals sign (`picker="swatches="`: a colour field without swatches).
A new attribute that takes a text takes it through `Given.Text` (`src/MatUi/Razor/Given.cs`); `RazorKitTests` try every one.

## Languages

Every text of the helpers, the partials, the models' defaults (the toolbar's label, nouns, the names of the orders), the dates, the numbers and sizes is
looked up in **`UiTexts`**, which has German and English built in:

- **The language** is the two letters of the request's `CultureInfo.CurrentUICulture` when the table knows them, else the **fallback language, German**: a host
  that sets no culture (MatCloud runs with `InvariantGlobalization`) draws exactly the German it drew before (`RazorKitGoldenTests` hold German byte for
  byte, with a German culture and without one). An app that is English or two-language sets the UI culture per request as it does for its own texts
  (`UseRequestLocalization`, or its own setting), or fixes one: `services.AddMatUiTexts(t => t.Language = "en")`. `FallbackLanguage` changes the fallback.
- **An app's own words**, without a copy of the toolkit: `services.AddMatUiTexts(t => t.Set("en", "Toolbar.Filter", "Filters"))` or
  `UiTexts.Add("en", "Toolbar.Filter", "Filters")` at its start overrides a text; a language that is not built in (`t.Set("fr", "Buttons.Back", "Retour")`) is
  chosen for that culture, and what it does not say comes from the fallback language. The table is the process's: what several libraries add adds up, the
  last one wins, so a library adds only what it means for every page of its host. The keys are listed in `UiTexts.BuiltIn` (`Area.Thing`, placeholders `{0}`).
- The texts an app writes into the helpers (labels, options, `save="Speichern"`, `ToolbarModel.Noun`) are the app's, in its own language: the helpers never
  translate them.

## Notes

The partials carry the prefix `_Mat` so that they never meet a partial of an app of the same name (a Razor page
finds a partial by name in every library of the app). The library has no page, layout or `_ViewStart`: an app's own `_ViewStart` is never hidden.

## Rules

- Every class the helpers draw is a class of the toolkit (`matui.css` or `matui-razor.css`), `mat-` only, and `matui-razor.css` uses tokens only
  (`RazorKitTests`). A new helper or a new class follows that, and its change is a line under Unreleased in `CHANGELOG.md` like any change of `src/MatUi`.
- No app, product or host in it: no app's name, no data, no business layer.
- Generic first: a piece that only one app needs stays in that app.
