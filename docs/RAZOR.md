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
| `<mat-field name label kind …/>` | a form field: label, hint, the error of the server (`ModelState`) at the field, what was typed again after a refused post | kinds `text`, `password`, `number`, `url`, `search`, `email`, `date`, `time`, `textarea`, `select` (the select picker), `radios`, `switch`, `check`, `file` (the upload field); `required`, `optional`, `hint`, `placeholder`, `maxlength`, `options`, `full`, `show-if`/`show-value`, `msg-required` (FORM-01 … FORM-05) |
| `<mat-buttons save back delete-handler …>` | the row under a form, positive to negative: save, back, own buttons (the content), gap, delete (a submit with `formnovalidate` and `data-confirm`, its address keeps the page's query) | `mat-btn-row mat-btn-row--form`, `mat-btn--collapse` (on a phone the back and delete buttons show their icon only; a row of five or more the first one too) |
| `<mat-tabs label>`, `<mat-tab href active icon>` | the tab bar of an item whose tabs are pages: a `nav` named by its label, the current tab marked | `mat-tabs`, `mat-tab`, `is-active` |
| `<mat-table caption>` | a table with its wrapper and a caption for screen readers (TABLE-01 … 04) | `mat-table-wrap`, `mat-table`, `mat-sr-only` |
| `<partial name="_MatToolbar" model="ToolbarModel" />` | the toolbar of a list: search field, Filter and Sort dialogs, chips of the filters in effect, the views switch; one GET form (LIST-02 … 04) | `mat-toolbar`, `mat-toolbar__views`, `mat-chips`, `mat-dialog` |
| `<partial name="_MatPager" model="PagerModel" />` | the pager directly under a list (LIST-06): first, last and two around the page | `mat-pager` |
| `<partial name="_MatEmpty" model="EmptyStateModel" />` | the empty state (LIST-11): the first item to create, or reset the filters | `mat-empty` |
| `<partial name="_MatFormSummary" model="ViewData.ModelState" />` | what the server refused, at the top of a form, each message a link to its field (FORM-03) | `mat-alert--danger` |
| `ToolbarModel`, `FilterField`, `FilterOption`, `SortOption`, `ViewOption`, `PagerModel`, `EmptyStateModel`, `Choice` | the models of the above | |
| `ListQuery` | reads `page`, `q`, a choice and `dir` from the query as the toolbar writes them | |
| `UiHtml` | `Icon(name)` (a name that is no icon name is refused), `Initials`, `Number` (German thousands), `Bytes` (a size in German: `1,4 MB`) | |
| `UiAssets` | the package's own files under `/_content/MatUi/`: `Stylesheets` (the CSS parts in the order of the bundle, then `matui-razor.css`), `Script`, `BootScript`, `Sprite` – an app that takes the package links these and keeps no copy of the toolkit | |
| `UiDates` | dates in German in `Zone` (the server's unless the app sets one): `Stamp`, `Short`, `DayHeading`, `Ago`, `DayKey`, `Local` | |
| `UiPageModel` | a base for page models: `Flash` / `FlashError` (TempData `Flash` / `FlashError`, the layout shows them), `Back` (only to a local address), `AddError`, `Ct` | |

The texts are German, as in every Mat app. The partials carry the prefix `_Mat` so that they never meet a partial of an app of the same name (a Razor page
finds a partial by name in every library of the app). The library has no page, layout or `_ViewStart`: an app's own `_ViewStart` is never hidden.

## Rules

- Every class the helpers draw is a class of the toolkit (`matui.css` or `matui-razor.css`), `mat-` only, and `matui-razor.css` uses tokens only
  (`RazorKitTests`). A new helper or a new class follows that, and its change is a line under Unreleased in `CHANGELOG.md` like any change of `src/MatUi`.
- No app, product or host in it: no app's name, no data, no business layer.
- Generic first: a piece that only one app needs stays in that app.
