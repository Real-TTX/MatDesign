# Moving an app onto MatUi

For the owner of an app of the family. The aim is not to copy a look but to **delete code**: the menu, the dialogs, the toolbar, the buttons, the colours and the dark mode
come from the toolkit, and what is left in the app is what only this app does.

Look first at where the app stands: **Identity → Audit** on the site (a static scan of its repository, one column per rule) and **Identity → Apps → your app** (the accent, its
contrast, what was found in the app).

## 1. Put the toolkit into the app

Download the archive on the **Download** page and copy `matui.css`, `matui.js`, `matui.boot.js` and `matui-icons.svg` into the static files of the app. **Copy, do not link**
(`CODE-03`): the app has to work offline and as a PWA. Update by copying again; the version is the first line of `matui.css`.

Layout (the skeleton of a whole page is on the **Shell** page):

```html
<html lang="en" data-app="yourapp">
<head>
  <script src="/matui.boot.js"></script>
  <link rel="stylesheet" href="/matui.css" />
</head>
<body>
  <!-- the contents of matui-icons.svg, inline, once -->
  ...
  <script src="/matui.js"></script>
</body>
</html>
```

`data-app` and `data-theme` belong on `<html>`. In a .NET solution you can reference the `MatUi` project instead (it is a Razor class library; its files are under `/_content/MatUi/`).

The script builds its controls when the document has been read (`DOMContentLoaded`), and a browser may paint the page before that. The CSS keeps that first frame
the same as the finished page where it can: a list with `data-itemlist` draws no options of its sliding rows and keeps the room of the More button until it is `is-ready`,
and a picker is an empty field of the size of its button until it is `is-ready`; only what the script writes into them (the text of a picker, the icon of the More button)
comes a frame later. This holds when scripts run (`@media (scripting: enabled)`), so load `matui.js` on every page that uses these controls; without scripts the options
stay buttons in the row. Do not hide a page until the script is done: that is the flash this avoids.

## 2. One colour

The app sets one colour and nothing else:

```css
[data-app="yourapp"] { --mat-app-accent: #2f6feb; }
```

- White text on it must reach 4.5:1. If the colour is too light, also set `--mat-app-on-accent: #0b1020` (and `--mat-app-accent-text` for links, see `matarchive` in `matui.apps.css`).
- The colour has to be in the **registry** (`AppRegistry.cs`) and in `matui.apps.css` of this repository; a test fails when the two differ and when the contrast is not AA.
- Check it in the **Builder** (derived colours, contrast in light and dark, the nearest app) and on **Identity → Palette** (is it too close to another app, `IDENT-04`).
- If the app already has a colour users know, keep it where AA allows and say so in the registry (`FoundAccent`); the site then shows what changed and why.

## 2b. Density (optional)

A back office with a long menu, many fields and long tables needs less air than a sparse page. One attribute on `<html>` makes the app compact:

```html
<html lang="en" data-app="yourapp" data-density="compact">
```

- **What changes.** The menu is 236 px wide, the top bar 52 px, the body type 14 px and the page padding 28 / 24 / 16 px by width; with a **mouse** the controls are 34 px (large 40 px), a menu row 32 px,
  the page title 22 px, a card has 16 px of padding (its head 10 px) and tables, toolbars, saved views, the preview beside a list, lists of rows, forms, tabs, alerts, empty lists, dialogs, pickers and the calendar are tighter to match.
  A **touch screen** keeps the 44 px targets (`MOBILE-04`), the 16 px type of a field (`MOBILE-06`) and the spacing of the components, so a phone looks nearly the same either way.
- **Your own values still win.** The compact sizes are the fallbacks of the component properties: `--mat-card-pad`, `--mat-table-pad-y`, `--mat-alert-pad-x`, `--mat-dialog-pad`, `--mat-tabs-pad-x` … set by the app
  apply in both densities, and so do the variants (`mat-avatar--lg`, `mat-itemlist--compact`, `mat-table--compact`).
- **Opt-in, per app, not per user.** Without the attribute, or with any other value, the app looks as it always did. Set it in the layout of the app's own pages; leave it off pages that are not the back office (a sign-in card, a public page).
- Used by MatCMS, Matmon, Matmon.Cloud, MatDock and Schulio. The tokens it sets are in `matui.tokens.css`; every other compact size stands next to its component (search the parts for "Density compact").

## 2a. Colour schemes (optional, `COLOR-09`)

An app can let its users choose the surfaces besides the standard look: **`paper`** (warm, slightly yellowed), **`contrast`** (pure white or pure black, strong lines instead of shadows, the borders of controls at 3:1 or
more) and **`oled`** (a black page and menu, near-black surfaces; dark mode only, in light mode it is the standard look). It is one more attribute on `<html>`, next to `data-theme`, `data-app` and `data-accent`:

```html
<html lang="en" data-app="yourapp" data-theme="dark" data-scheme="oled">
```

- **Opt-in.** Without `data-scheme`, with `standard` or with any other value the app looks as it always did. A scheme changes surfaces (backgrounds, lines, text, the status texts, shadows, the dim layer, the scrollbar) and
  never the accent, so it works with every accent, every preset and both modes. Every combination of scheme, mode and accent is checked for AA: **Foundations → Colour** shows the numbers, the **Builder** takes a scheme next to your accent.
- **From the account.** Write `data-scheme` on every page from the user's setting on the server, `standard` too: an attribute that is there is the account's, and what the browser saved does not override it. Without an account
  the browser keeps the choice (`localStorage` `mat-scheme`) and `matui.boot.js` applies it before the first paint, so the page does not flash.
- **The control.** A segmented control in the settings. Each button is `data-scheme-set="standard|paper|contrast|oled"` (`aria-pressed` follows the choice); where the choice is kept per user, `data-scheme-save-url` on a button or on the
  group around them posts `scheme=<name>` (`standard` for none) with the anti-forgery token of the page, exactly like `data-theme-save-url`. `MatUi.scheme.get()` and `.set(name)` do the same from code, and `mat:scheme` is fired on
  `<html>` when it changes.

```html
<div class="mat-seg" role="group" aria-label="Colour scheme" data-scheme-save-url="/Account/Scheme">
  <button type="button" class="mat-seg__btn" data-scheme-set="standard" aria-pressed="true">Standard</button>
  <button type="button" class="mat-seg__btn" data-scheme-set="paper" aria-pressed="false">Paper</button>
  <button type="button" class="mat-seg__btn" data-scheme-set="contrast" aria-pressed="false">High contrast</button>
  <button type="button" class="mat-seg__btn" data-scheme-set="oled" aria-pressed="false">Black (OLED)</button>
</div>
```

- A scheme is a set of surfaces only. An app that has a second dark mode or its own greys deletes them (`COLOR-02`) and offers a scheme instead.

## 2c. A look (optional, `COLOR-12`)

Besides the flat standard look an app can take a **look**, which changes depth and shape, not the controls: **`depth`** (the page and the menu in a cool zinc grey, cards on a soft
shadow, the main button and the logo on a shadow of the accent, fields with an inner shadow, radii of 8 px for controls and 12 px for cards and dialogs, a page title of 28 px) or
**`airy`** (depth on a page tinted with 6 % of the accent and a soft glow of it behind the corner of the menu, with no line beside the menu, under the header bar or around a card,
a toolbar, a table or an empty list, and fields filled instead of outlined). One more attribute on `<html>`:

```html
<html lang="en" data-app="yourapp" data-look="airy">
```

- **The app's choice.** Write `data-look` from the server on every page (the shell and the pages without it, such as the sign-in). Without it, with `standard` or with any other value the
  app is flat as before. A look is not a setting of the user's (that is the colour scheme, 2a): an app keeps it in its own settings, for example a setting of the installation that an administrator changes.
- **The apps of the family take `airy`** (the owner, 2026-12-02, from MatUi 0.13.0): every layout of the app writes `data-look="airy"`, unless the app offers the choice itself (MatDo has it on its admin page System).
- **What wins.** A brand (`COLOR-11`) and its component properties win over a look; a colour scheme wins over both, and under `contrast` a look keeps only its radii. Light, dark and the system
  work as always.
- **Nothing to do in the markup.** The look comes from the tokens and from a few rules at the end of `matui.dialogs.css`, each inside `:where()`, so the states of every control (hover, focus, invalid,
  disabled, selected) still win. The sample app shows both: `/Preview?look=depth` and `/Preview?look=airy`.
- **The status bar follows (from 0.13.1).** Under a look the script writes the colour of the header bar into `<meta name="theme-color">` (every one of them, or a new one where the page has none), so the
  status bar of an installed app on a phone and the bar of a browser have the colour of the page, also after a change of the theme or the scheme. The metas of the app stay as the colour of the first
  paint; they need no change. On a phone (900 px and narrower) and in an installed app (`display-mode: standalone`) `airy` has no glow, because the bar above it can show only one colour.
- **A shell of its own keeps its colour (from 0.14.0).** A page whose top is not the header bar of the toolkit and that writes `theme-color` itself (MatOS's home screen: a status bar of its own
  that follows the wallpaper and the theme) takes the look and keeps its metas with `data-theme-color="own"` on `<html>`. The script then writes no theme-color meta; the rest of the look applies. Taken away, it gives the metas back to the script at once.

  ```html
  <html lang="en" data-app="matos" data-look="airy" data-theme-color="own">
  ```

## 2b. Colours a user chooses (`COLOR-10`)

A tag, a project or a folder can have a colour that the user picked. That colour is **data**, shown as a mark next to the name and set with one attribute, `data-colour="#rrggbb"` (`#rgb` works, in any case), never with an
inline style:

```html
<span class="mat-tag" data-colour="#d6336c">Invoices</span>                                    <!-- a tag with a dot before its text -->
<span class="mat-dot" data-colour="#0d9488" aria-hidden="true"></span> Receipts                <!-- a dot of its own, 10 px -->
<svg class="mat-icon" data-colour="#7c3aed" aria-hidden="true" focusable="false"><use href="#mat-i-folder"></use></svg> Project Alpha  <!-- the icon in that colour -->
<button type="button" class="mat-picker__option" data-value="7" data-colour="#2563eb">…</button>  <!-- a dot before the name of an option, also in the closed field -->
```

- The script writes the colour into `--mat-swatch` when the page loads and in `MatUi.refresh(scope)`, so markup that is added later (a row from a request) needs one call. Anything that is not a hex colour is ignored: no dot,
  nothing inherited. `MatUi.picker.addOption(wrapper, { value, name, colour })` and the answer of a create endpoint (`{ value, name, colour }`) take a colour too.
- The colour is a mark, never the text: the text of a tag stays muted and reaches AA whatever the colour, a thin ring in the colour of the text keeps a white dot visible in light mode and a black one in dark mode, and the name
  is always beside it (`COLOR-04`). So any colour a user can choose is safe, and the toolkit never works out a text colour from it.

## 3. The shell (`SHELL-*`)

Replace the app's own frame with the shell:

| What | Where it is written |
|---|---|
| Menu on the left, logo and name above it | `SHELL-01` |
| Items: icon + label, the current one marked, groups with small headings, counts as badges | `SHELL-02` |
| A list the user can change (folders, lists): its action is a small icon at the right end of the group heading, `<li class="mat-nav__group mat-nav__group--action" role="presentation"><span class="mat-nav__group-title">…</span><a class="mat-nav__group-action" href="…" aria-label="Manage lists">icon</a></li>` (or a `<button data-menu-toggle>` that opens a menu; `NavGroup.Action` in the model of this site), instead of a Manage or New item below the list; a link to the current page carries `aria-current="page"` and is marked like a current item (`NavSet.Contains` counts its address as a page of the menu) | `SHELL-02` |
| At the bottom: the user (opens a context menu, *Sign out* last) next to the 3-state theme button, the version below | `SHELL-03`, `SHELL-04`, `SHELL-05`, `SHELL-06` |
| The menu scrolls on its own; the page never scrolls | `SHELL-07` |
| A breadcrumb above every page | `SHELL-08` |
| Page head: icon, title (`h1`), one line | `SHELL-09` |
| Badges at the right end of an item: a count (`99+` above 99) or a dot, in the tone of the meaning, with a text for screen readers | `SHELL-14` |
| Submenus: a parent is a button that opens its children, one level deep; the branch with the current page is open | `SHELL-13` |
| More than one menu (for example Administration): one panel of items per menu and the switcher, under the logo, directly above the user at the foot (`mat-nav__switch--foot`), both, or at the end of the menu directly above the foot (`mat-nav__switch--end`, after the panels in the markup); the popup of the two lower places opens upwards (`data-menu-place="top"`) | `SHELL-15`, `SHELL-03` |
| A menu that is an area with a page of its own (mail, administration, account): make its entry in the popup a link, `<a class="mat-menu__item" href="/start" role="menuitemradio" data-nav-set="id" data-nav-title="Title">` (`NavSet.Href` in the model of this site): choosing it loads that page, which draws its own menu; the pages of the other menus need no hidden panel of it | `SHELL-15` |
| A context that changes what the whole app shows (the tenant, the organisation): a closed parent in the popup of the switcher, `<button class="mat-menu__item mat-menu__parent" data-nav-group aria-expanded="false" aria-controls="…">`, with a form button for each choice below it (`<form class="mat-menu__form" method="post">` around `<button class="mat-menu__item mat-menu__item--sub" role="menuitemradio" aria-checked="…">`); order of the popup: the menus, the choices, the administration last (`ShellModel.Choices`, `NavSet.Last`) | `SHELL-15` |
| Many menus: group them below a parent in the switcher's popup (a button with `data-nav-group`; the menus carry `data-nav-parent`), one level deep | `SHELL-15` |
| A main action first in the menu, filled with the accent: `<a class="mat-nav__item mat-nav__item--primary">` with an icon and a label, one per app, no badge | `SHELL-19` |
| A long page has an index beside it ("On this page"), an icon in the header bar that opens it in a dialog on small screens | `SHELL-16` |
| Icons at the right end of the header bar (`mat-topbar__actions`), at most four; the main action (scan, add) filled with the accent, last: `mat-btn--primary mat-btn--icon` instead of `mat-btn--ghost`, and a second one beside it as `mat-btn--secondary mat-btn--icon` | `SHELL-17` |
| Sign-in, setup and error pages without a menu: a centred card (`mat-auth`) | `SHELL-11` |
| A search of the whole app in the header bar, after the breadcrumb and before the icons: `<div class="mat-topbar__search">` around a `mat-search` in a `<form role="search">` (section 4: search with suggestions); below 640 px it is one icon button that opens a full-screen panel, and it is not one of the four icons | `SHELL-20`, `FORM-23` |
| Several things that stay open (connections, documents, terminals): tabs in the header bar in the place of the breadcrumb, `<header class="mat-topbar mat-topbar--tabs">` with `<div class="mat-worktabs" role="tablist" data-worktabs>`, a plus beside it and `mat-topbar__tools` at the end. Copy the example of the components page; ask before something unsaved is closed by cancelling `mat:worktab-close` | `SHELL-21` |
| The menu folded to its icons, if the content needs the width: `<button class="mat-btn mat-btn--ghost mat-btn--icon mat-topbar__fold" data-nav-fold aria-label="Menu" aria-controls="mat-nav" aria-expanded="true">` after the burger. `matui.boot.js` in the head sets it before the page is drawn; `data-nav="rail"` on `<html>` from the server is only the start until the user chooses | `SHELL-22` |
| Folders the user made, in the menu below the items: `mat-nav__find` with a field `data-tree-filter="id"` and `<ul class="mat-tree mat-tree--nav" id="id" data-tree>` inside `mat-nav__scroll` | `LIST-17` |

Saving the theme: `data-theme-save-url` on the theme button posts the choice (`theme=system|light|dark`) so it can be kept per user; without it the choice stays in the browser.

## 3a. The language of the toolkit's own texts

The few texts the script writes itself (the label of the theme button, the pickers, the dialogs, the messages of a form) are English or German, chosen by `lang` on `<html>`. An app in another language, or one
that words them differently, changes any of them with an attribute on `<html>`; the markup of a page needs nothing for this. These are all of them:

| Attribute | What it changes |
|---|---|
| `lang="de"` | The built-in language of the pickers and of the theme button: `en` (the default) or `de`. |
| `data-theme-label="Design: {0}. Klicken für {1}."` | The label and tooltip of the theme button; `{0}` is the current theme, `{1}` the next one. The script writes it again whenever the theme changes, so the label in the markup of the button is only what is shown before the script has run. |
| `data-theme-name-system`, `data-theme-name-light`, `data-theme-name-dark` | The three names in that label (built in: System, Light, Dark and System, Hell, Dunkel). |
| `data-pk-<name>` | One text of the pickers, in lower case after `data-pk-`: `data-pk-apply="Speichern"`. The names are the keys of `PK_TEXT` in `matui.js`, which also holds the texts of the theme button and the AM and PM of a 12-hour time; a test keeps English and German complete. |
| `data-dlg-ok`, `data-dlg-cancel`, `data-dlg-close`, `data-dlg-confirm`, `data-dlg-notice`, `data-dlg-input` | The buttons and titles of `MatUi.confirm`, `alert`, `prompt` and `data-confirm`, and the X of a dialog or a toast. English when absent: set them on a page that is not in English. |
| `data-msg-required`, `data-msg-type`, `data-msg-pattern`, `data-msg-range` | The messages of a form (`FORM-05`); each can also be set on one field. |
| `data-copied` | The tip after *Copy*. |
| `data-locale`, `data-week-start` | The language of the dates in the pickers (default `lang`) and the first day of the week (0 Sunday to 6, default 1). A date field inside an element with its own `lang` (a German document in an English page), or with `data-locale` on its wrapper, writes its value in that language; its panel stays in the language of the page. |
| `data-up-<name>` | One text of the file upload (`FORM-21`), in lower case after `data-up-`: `data-up-refusedtype="{0}: Format nicht erlaubt."`. The names are the keys of `UP_TEXT` in `matui.js`; `{0}`, `{1}` and `{2}` are the file name, the allowed types and the sizes. |
| `data-sr-<name>` | One text of the search with suggestions (`FORM-23`), in lower case after `data-sr-`: `data-sr-error="Die Suche ist gerade nicht erreichbar."`. The names are the keys of `SRCH_TEXT` in `matui.js`; `{0}` is the text that was typed or the key to press. |
| `data-wz-<name>` | One text of the wizard (`FORM-26`), in lower case after `data-wz-`: `data-wz-statusnamed="Schritt {0} von {1}: {2}"`. The names are the keys of `WZ_TEXT` in `matui.js` (the bar's hidden texts, the status line, the announcement); `{0}`, `{1}` and `{2}` are the step number, the number of steps and the name of the step. |
| `data-ch-<name>` | One text of the charts (`TABLE-06`), in lower case after `data-ch-`: `data-ch-partial="bis heute"`. The names are the keys of `CH_TEXT` in `matui.js`: `table` (the button), `chart` (its tip while the table is shown), `partial` (a period that is still running) and `pair` (`{0}: {1}`, a series and its value). |
| `data-sp-<name>` | One text of the preview beside a list (`LIST-20`), in lower case after `data-sp-`: `data-sp-failed="Der Beleg konnte nicht geladen werden."`. The names are the keys of `SP_TEXT` in `matui.js`: `preview` (the name of the preview when the markup has none), `close`, `open`, `loading`, `loaded` (`{0}` is the title of what is shown) and `failed`. |

A text that goes into the markup of a page (a label, a hint, the words of a `data-confirm`) is the app's own and stays in the language of the app (`CODE-05`).

## 3b. Events the script sends

The script tells a page what happened with `CustomEvent`s named `mat:<noun>-<verb>` (`CODE-13`). **These are all of them**, and what is written here is part of the contract (docs/VERSIONING.md): a new one is added to this table, to the header of `matui.js`
and to the changelog, and a unit test fails for a script that sends one that is not in the table or whose row says something else than the code does. A `detail` that names an element is the element itself.

- **On the element, bubbling:** all but the first five are sent on the element they are about and bubble, so `document.addEventListener('mat:rating-change', e => ...)` hears every rating of the page. A listener on the element is the same with less to filter.
- **On `<html>`, not bubbling:** `mat:theme`, `mat:accent`, `mat:scheme`, `mat:navset` and `mat:nav-fold` are sent on the root element and do not bubble: listen on `document.documentElement` (`window` hears them only in the capture phase). `mat:theme` is also sent once when the script starts.
- **Cancelable:** `mat:otp-complete`, `mat:schedule-select`, `mat:search-select`, `mat:split-select`, `mat:worktab-select`, `mat:worktab-close` and `mat:wizard-step` are; `preventDefault()` stops what the script would do next (the form that `data-submit` would send, a link that would be followed, the choice that would be made, the preview that would be loaded, the step that would be shown).
- **A white-labelled copy** (`CODE-09`) sends the same events under its prefix: `acme:theme`.

| Event | Sent on | When | `detail` | Bubbles | Cancelable |
|---|---|---|---|---|---|
| `mat:theme` | `<html>` | The theme was applied: a click on the theme button or a `data-theme-set` button, `MatUi.theme.set`, and once when the script starts | `theme`: `system`, `light` or `dark` | no | no |
| `mat:accent` | `<html>` | `MatUi.accent.set(name)`, `MatUi.accent.custom(hex)` and, once at the start, a `data-custom-accent` on `<html>` | `accent`: the name, `null` when it was removed or `custom` (then `color` is the `#rrggbb`) | no | no |
| `mat:scheme` | `<html>` | The colour scheme was chosen: a `data-scheme-set` button, `MatUi.scheme.set` | `scheme`: `standard`, `paper`, `contrast` or `oled` | no | no |
| `mat:navset` | `<html>` | The menu switcher shows another menu: an entry that is a button (not a link), `MatUi.nav.set` | `set`: the id of the menu | no | no |
| `mat:nav-fold` | `<html>` | The menu was folded to its icons or unfolded: the button `data-nav-fold`, a parent pressed in the folded menu, `MatUi.nav.fold` | `folded`: true or false | no | no |
| `mat:dialog-open` | the `dialog.mat-dialog` | A dialog was opened: `data-dialog-open`, `data-autoopen`, `MatUi.dialog.open`, `MatUi.confirm`, `alert` or `prompt` | none | yes | no |
| `mat:group-toggle` | the `tbody.mat-group` | A group of a grouped table opened or closed (not when it was already so) | `group`: its name, `open`: true or false | yes | no |
| `mat:item-action` | the `li.mat-item` | A sliding option of a row was pressed | `item`, `list`, `action`: its `data-item-action`, else its text in lower case | yes | no |
| `mat:reorder` | the `li.mat-item` that moved | A row was dropped in another place of a `data-reorder` list | `list`, `item`, `from` and `to`: the positions, `order`: the keys of the rows now | yes | no |
| `mat:item-filter` | the list | The filter field of a list changed which rows are shown | `list`, `text`: what was typed, `shown` and `total`: the number of rows | yes | no |
| `mat:slots-needed` | the `.mat-picker` | An appointment picker shows a month it has no times for: answer with `MatUi.picker.setSlots(detail.picker, data, detail.month)` | `month`: `2026-10`, `from` and `to`: its first and last day, `picker`: the wrapper | yes | no |
| `mat:otp-complete` | the `.mat-otp` | Every box of a code input has a character | `value`: the code | yes | yes |
| `mat:rating-change` | the `.mat-rating` | The user chose a value | `value`: the number, `rating`: the element | yes | no |
| `mat:schedule-select` | the `.mat-schedule` | An event of the schedule was chosen | the event as the app gave it in `data-events` | yes | yes |
| `mat:schedule-range` | the `.mat-schedule` | The range that is shown changed, and once when the schedule is drawn: load the events of it | `from` and `to`: days, `view`, `date`: the day shown | yes | no |
| `mat:schedule-day` | the `.mat-schedule` | The user chose a day | `date`, `view` | yes | no |
| `mat:tree-select` | the `li.mat-tree__item` | An item was selected or, with `data-multiple`, ticked or unticked | `tree`, `item`, `selected`: the items, `values`: their values | yes | no |
| `mat:tree-toggle` | the `li.mat-tree__item` | A parent opened or closed (not when what was remembered is restored) | `tree`, `item`, `open`: true or false | yes | no |
| `mat:tree-load` | the `li.mat-tree__item` | A lazy parent (`data-lazy`) opens for the first time: answer with `MatUi.tree.setChildren(item, html)` | `tree`, `item`, `id`, `value` | yes | no |
| `mat:tree-filter` | the `ul.mat-tree` | The filter field of a tree changed which items are shown | `tree`, `text`, `shown` and `total`: the number of items | yes | no |
| `mat:worktab-select` | the `.mat-worktab` | Another tab of the header bar is about to come to the front: a click, Enter, `MatUi.worktabs.select`, or its neighbour was closed. `preventDefault()` leaves the tab that is in front | `tab`, `panel`: the element of its `aria-controls` or null | yes | yes |
| `mat:worktab-close` | the `.mat-worktab` | A tab is about to be closed: its X, a middle click, Delete, `MatUi.worktabs.close`. `preventDefault()` keeps it (to ask first, or to take it away yourself) | `tab`, `panel`: the element of its `aria-controls` or null | yes | yes |
| `mat:upload-change` | the `.mat-upload` | The list of files changed | `files`: all of them now, `added`, `removed`, `source`: `picker`, `drop`, `paste`, `remove`, `reset` or `api` | yes | no |
| `mat:upload-refused` | the `.mat-upload` | Files were not taken (type, size, number, a folder, a duplicate) | `refused`: each with its reason, `source` as above | yes | no |
| `mat:search-results` | the `.mat-search` | Suggestions were drawn, or the question failed | `query`, `count`, `source`: `local`, `server` or `error` | yes | no |
| `mat:search-select` | the `.mat-search` | An option was chosen (a click, Enter): `preventDefault()` means the app takes over and nothing is followed | `item`: its title, text, link, icon, kind and id (`null` for All results and for a recent query), `group`, `query`, `source`: `result`, `recent` or `all` | yes | yes |
| `mat:wizard-step` | the `.mat-wizard` | Another step is about to be shown: Continue, Back, Skip, `MatUi.wizard.go`, or the send of the form from the last step that shows an earlier step with a wrong field. `preventDefault()` keeps the wizard on its step | `wizard`: the element, `from` and `to`: the steps (they count from 1), `direction`: `forward` or `back` | yes | yes |
| `mat:chart-select` | the `.mat-chart` | A category was chosen with the pointer, a tap or the arrow keys: its values stand in the line under the drawing. It is sent once for each new choice, not when the choice ends | `index`: the row (from 0), `label`: the category, `values`: the numbers of its row, `null` where there is none | yes | no |
| `mat:split-select` | the `.mat-split` | A row was chosen (a click, an arrow key, `MatUi.split.open`) and its preview is about to be loaded; the row is marked and the address is written. `preventDefault()` means the app fills the preview itself | `key`: the `data-split-key` of the row, `row`, `url`: the address of the preview | yes | yes |
| `mat:split-loaded` | the `.mat-split` | The preview of a row was loaded and is shown | `key`, `pane`: the `mat-split__pane` | yes | no |
| `mat:split-close` | the `.mat-split` | The preview was closed (`data-split-close`, Escape, `MatUi.split.close`): the list has the whole width | none | yes | no |
| `mat:app-command` | the `template[data-app-menu]`, else `<body>` | A person chose an item with a `command` in the menus a shell (MatOS) shows for the page in its bar (docs/PLATFORM.md "The menus of the window in front"); after it an element with `data-app-command` of that command is clicked | `command`: the command of the item | yes | no |

## 4. Lists and forms (`LIST-*`, `FORM-*`)

- **CRUD is a list and a separate page** for create and edit (`LIST-01`). No inline editing, no modal for create or edit.
- **A toolbar above every list and every gallery** (`LIST-02`), with **Filter and Sort as buttons that open dialogs, and the search as a button or, for a list that is searched all the time, as a field in the toolbar with the dialog buttons at its right end** (`LIST-03`). Use the pattern of the **Toolbar**
  component: one GET form, every dialog sends the whole state, tools in effect are shown as chips (`LIST-04`).
- **Saved views** (`LIST-19`, optional): `<nav class="mat-views" aria-label="Views" data-views>` is the first child of `mat-list`, above the toolbar. `mat-views__list` holds a link `mat-views__item` per view (an ordinary address of the list; the current one
  `is-active` with `aria-current="page"`; a count is a `mat-badge mat-badge--soft`), `mat-views__tools` at the end the buttons. **The app keeps the views and says what is changed**: then the current one gets `is-changed` and
  `<span class="mat-sr-only">changed</span>`, and a form `mat-views__save` offers Save view. What the app receives, each time with the state of the list as hidden fields: `view` (save), `name`, `shared`, `default` (new view); from the dialog Views
  `order` once per row in the new order, `rename[key]` for every name and `delete` with the key of the Delete button that was pressed. The names `view`, `name`, `shared`, `default` and `cols` are taken: no filter of the list uses them.
  **Columns**: a button in the toolbar opens a GET form with a row per column (`mat-itemlist` with `data-itemlist data-reorder`, a handle, a check `name="cols"`); it sends `cols` once per ticked check in the order of the rows. The markup of
  the dialogs is on the components page (**Saved views**, **Columns of a table**); .NET apps draw it with `_MatViews` and `_MatColumns` (docs/RAZOR.md). After markup was added later call `MatUi.views.init(root)`.
- **Preview beside a list** (`LIST-20`, optional): `<div class="mat-split" data-split>` around `<div class="mat-split__list mat-list">` (toolbar, table or rows, pagination as always) and `<aside class="mat-split__pane" aria-label="Preview">`. A row stays
  the link to its page and gets `data-split-key="4711"` and `data-split-url="/Invoices/4711/Preview"`, a piece of HTML of your own origin: `header.mat-split__head` (`h2.mat-split__title`, the link `mat-split__open`, a button with `data-split-close`), then
  `mat-split__actions`, `mat-split__body` and `mat-split__side`, the last three as you need them. **Two things the server does:** it answers that address with the same rights as the page of the item, and for `?sel=4711` it draws the piece into the preview and
  marks the row (`is-selected`, `aria-current="true"`); without a choice it draws a `mat-empty`. The preview has **no field to edit** (`LIST-01`). `data-split-param` names another parameter than `sel` (two lists on a page); the name is taken: no filter of the list uses it.
  Under 1200 px the preview is not drawn and the row opens its page. Give the page `mat-page--wide` when the list needs the room, and the columns that the preview shows, too, `mat-hide-sm`: they go when the list gets narrow. The markup is on the components page (**List with a preview**).
- Pagination directly under the table (`LIST-06`), the list actions below it, left-aligned (`LIST-07`); *Delete* lives on the edit page (`LIST-08`).
- **Buttons are always under the content** of a create or edit page, positive to negative: *Save*, *Back*, a space, *Delete* (`FORM-01`). Put them in `mat-btn-row`; the order is enforced.
- Labels above, hints below, errors at the field; `novalidate` on the form and the messages from `data-msg-*` (`FORM-03`, `FORM-05`). A submit button with `formnovalidate` (*Delete*, *Save as draft*, a button that only
  asks the server for something) sends the form without the check, as in the browser. A dependent field appears only when it is needed (`data-show-if`, `FORM-04`).
- The right control for the value (`FORM-12`): the type of the value (`email`, `tel`, `number`, `date`) with `autocomplete` and `inputmode`; radios up to five choices, a select above; a switch applies at once, a check is saved.
  A form with errors shows a **summary** at the top with a link to every field (`data-validation-summary`, `FORM-03`). Layouts: columns, label beside the field on a wide screen, one line, sections (`FORM-14`).
- Every table cell has `data-label`: on a phone the rows become cards (`TABLE-02`). Above 720 px a table that is wider than its frame leaves out its `mat-hide-sm` columns, the last one first, until it fits; give the secondary columns that class in the order of their importance (the last goes first). `data-table-scroll` on the frame keeps every column and scrolls (`TABLE-04`).
- A list whose rows open a record marks the cell with the name and its link `mat-table__primary`: on a phone the row is then a record card (`TABLE-02`): the name is the title with a chevron, a tap anywhere on the card opens it, the other cells follow in one line without labels, and the actions get a row of their own with their text (the `data-tip` of an icon button). A value that says nothing without its column (an open sum, a next date) gets `mat-table__keep-label` and keeps its label in the card.
- A value on a scale whose exact number does not matter is a **slider**, a from and to a **range slider** (`FORM-17`): native `input type="range"` (one, or two named `from` and `to`) in a wrapper
  `mat-slider[data-slider]` (`mat-slider--range` for two), so a form posts them and they work without the script. The script draws the track, the thumbs (a target of 44 px) and the bubble with the
  value; `data-format="{0} €"` is the template of every value shown, `data-min-gap` keeps two thumbs apart, `data-bubble="always"`, `data-ticks` and `data-output="id"` are optional:

  ```html
  <div class="mat-field">
    <label class="mat-label" for="price-from">Price</label>
    <div class="mat-slider mat-slider--range" data-slider data-min-gap="10" data-format="{0} €">
      <input class="mat-slider__input" type="range" id="price-from" name="from" min="0" max="200" step="5" value="20" />
      <input class="mat-slider__input" type="range" id="price-to" name="to" min="0" max="200" step="5" value="80" />
    </div>
  </div>
  ```
- A list that acts on several items at once is a `data-selectable` element: a check per item (`data-select-row`, with an `aria-label` that says which item), maybe one that selects all of them (`data-select-all`) and a
  `data-bulk-bar` with a `data-bulk-count` that shows while something is selected. **The item of a ticked check is marked `is-selected`**, a tint behind the whole item (`COLOR-08`): its table row, its `.mat-tile`, or the
  nearest element with `data-select-item`, so a list of cards, or of rows of your own, needs no script of its own to show what is selected. The check for all acts on the checks that are **shown and not disabled**:
  a filter of yours hides a row with `hidden` (on the row or on an element around it) and "select all" leaves it alone; an item that cannot be chosen gets a `disabled` check. The count is what the form sends.
- A value that a native control cannot show well is chosen in a **picker** (`FORM-15`): an option with a picture, a description and tags, a date or a period, a time or a time range, a colour.
  The markup is a wrapper around the real input, which posts one value in a fixed format (`2026-10-10`, `2026-10-10..2026-10-14`, `09:30`, `09:00..17:30`, `#b4235f`, the key of an option);
  the script draws the button and the panel, which is full screen with an X on a phone. The MatCMS `richselect` and date pickers map onto `data-picker="select"` (with `data-multiple` for
  `multiselect`) and `data-picker="daterange"`:

  ```html
  <div class="mat-field">
    <label class="mat-label" for="due">Due date</label>
    <div class="mat-picker" data-picker="date" data-clearable data-min="2026-10-05">
      <input class="mat-picker__input" id="due" name="due" value="2026-10-10" />
    </div>
  </div>
  ```
- Things that are looked at, opened or ticked off one by one (contacts, messages, settings, files, tasks) are a **list of rows** (`LIST-15`): `ul.mat-itemlist` of `li.mat-item`, a row is one target
  (`mat-item__main`: a link, a button or a label) with a lead, a body and an end; a switch or a button beside it goes in `mat-item__aside`, never inside the link. Add `data-itemlist` for sliding actions
  (`mat-item--sliding`, listen to `mat:item-action`), reordering (`data-reorder` and a `mat-item__handle`, listen to `mat:reorder`) and a filter field (`data-item-filter`). A table that is searched and sorted stays a table (`LIST-02`).

- A **code** that is read from somewhere else (an authenticator or SMS code, a PIN, a recovery code) is a **code input** (`FORM-19`): one box per character, drawn by the script around a real input that posts the code joined.
  `data-chars` is `digits` (the default), `letters`, `alphanumeric`, `hex` or a class such as `[A-Z2-7]`; `data-mask` shows dots; `data-group="4-4"` draws groups; a form is sent with the last character only if you write `data-submit`.
  An app that rejects a code calls `MatUi.otp.clear(el)` and `MatUi.otp.setInvalid(el, "Message")`:

  ```html
  <div class="mat-field">
    <label class="mat-label" for="code">Authentication code</label>
    <div class="mat-otp" data-otp data-length="6" data-chars="digits" data-submit>
      <input class="mat-otp__input" id="code" name="code" inputmode="numeric" autocomplete="one-time-code" required pattern="[0-9]{6}" />
    </div>
    <span class="mat-error" aria-live="polite"></span>
  </div>
  ```

- A dropdown that holds a **list of checkboxes** is the same select with plain options (a button with `data-value` and a label) and `data-multiple`; `data-select-all` adds a first row Select all
  whose box is empty, ticked or in between and acts on the options that are shown, so `data-search` narrows it.
- A number that people change by a step or two (a quantity, a timeout) is a **number stepper** (`FORM-20`): a native number field in `<div class="mat-stepper" data-stepper>` gets a button for less and one
  for more from the script (`data-unit="GB"` for a suffix, `mat-stepper--stacked` for two small arrows, `mat-input--sm` / `--lg` for the size); without the script it stays the native field:

  ```html
  <div class="mat-field">
    <label class="mat-label" for="qty">Quantity</label>
    <div class="mat-stepper" data-stepper>
      <input class="mat-input" type="number" id="qty" name="qty" min="1" max="10" step="1" value="3" />
    </div>
  </div>
  ```

- A value that people give on a short scale (a review, a priority) is a **rating** (`FORM-22`): a `fieldset` with `mat-rating` and `data-rating`, a legend and a native radio with its label per value, so a form posts it and,
  without the script, it is a row of radio buttons. The script draws stars over them (`mat-rating--heart` or `--dot` for hearts and dots, `mat-rating--sm` / `--lg`); the radios say what can be chosen, so half stars are the values
  0.5, 1, 1.5 ... and a radio with the value 0 is "no rating". `data-clearable` lets a click on the chosen value clear it, `data-show-value` writes the value beside the shapes, `mat:rating-change` tells the page.
  An average that is only shown is `<span class="mat-rating mat-rating--readonly" data-rating data-value="4.5" data-count="128" data-show-value>4.5 out of 5</span>` (the text is what is seen without the script; the script adds
  `role="img"` and a label in words). Texts: `data-rt-<name>` on `<html>`; API `MatUi.rating.get(el)` / `.set(el, value)`:

  ```html
  <fieldset class="mat-field mat-fieldset mat-rating" data-rating data-clearable data-show-value>
    <legend class="mat-legend">Overall</legend>
    <input class="mat-rating__input" type="radio" id="q-0" name="q" value="0" checked /><label class="mat-rating__label" for="q-0">No rating</label>
    <input class="mat-rating__input" type="radio" id="q-1" name="q" value="1" /><label class="mat-rating__label" for="q-1">1 star</label>
    <!-- ... one radio and label for each value up to 5 -->
  </fieldset>
  ```

- A month that is **always shown** (`FORM-18`) is a calendar: `mat-calendar` with `data-calendar` around the real input `mat-calendar__input`, for one day, a period (`data-mode="range"`) or several days
  (`data-mode="multiple"`). It posts `2026-10-10`, `2026-10-10..2026-10-14` or `2026-10-10,2026-10-12`. `data-min="today"` (also `tomorrow`, `+3d`, `-1w`) means nobody can pick the past, `data-disabled`
  and `data-disabled-weekdays="0,6"` close days, `data-events` (JSON) marks days with dots and `data-agenda` lists the events of the chosen day. The date picker takes the same `data-min` and `data-max`.

  ```html
  <div class="mat-calendar" data-calendar data-min="today" data-disabled-weekdays="0,6">
    <input class="mat-calendar__input" id="visit" name="visit" />
  </div>
  ```

- An **appointment** (a doctor's practice, a rental pick-up) is booked with the appointment picker (`data-picker="slot"`, `FORM-18`): a month in which the days with a free time carry a dot and the others cannot
  be chosen, then the times of the chosen day, taken ones disabled with the word "Taken". It posts `2026-10-14T09:30` (with `data-duration="15"`: `2026-10-14T09:30..09:45`). The availability is data:
  `data-slots='{"2026-10-14": ["09:00", "09:15"]}'`, or the page answers `mat:slots-needed` per month (the event carries the month) with `MatUi.picker.setSlots(detail.picker, data, detail.month)`, so that a
  server decides. `data-min="today"`, `data-min-notice="2h"`, `data-unavailable="hide"` and `data-group` shape it; Next free appointment jumps to the first free time. Without a value the panel opens on
  the month of the first free appointment (on the last day of a month the next one), so a page that answers `mat:slots-needed` may be asked for the next month as soon as the panel opens.

  ```html
  <div class="mat-picker" data-picker="slot" data-min="today" data-min-notice="2h" data-duration="15">
    <input class="mat-picker__input" id="appointment" name="appointment" />
  </div>
  <script>
    document.addEventListener('mat:slots-needed', async e => {
      const data = await (await fetch('/api/slots?month=' + e.detail.month)).json();   // { "2026-10-14": ["09:00", ...] }
      MatUi.picker.setSlots(e.detail.picker, data, e.detail.month);
    });
  </script>
  ```

- A select can **create what is missing** and **suggest** (`FORM-16`), both opt-in and both attributes of the wrapper; the markup of the options stays as it is.
  - `data-create-url="/QuickCreate?kind=tag"` gives the panel the search field and, for a text that is not the name of an option (any case), a first row *Create "text"*. Choosing it (also with the arrow keys and Enter, and Enter in
    the search where nothing matches) POSTs `application/x-www-form-urlencoded` `name=<text>`, with the anti-forgery token of the page (`__RequestVerificationToken`) when it has one, to that address. The answer is
    **2xx with JSON** `{ "value": "<key>", "name": "<label>", "description": "…" }` (`description` is optional): the option is added and chosen (a select with several choices adds it, keeps the panel open and starts the
    search again), the change event fires on the real input and a live region says what was created. **Anything else** (another status, no answer) keeps the panel open and shows `{ "error": "…" }` of the answer, or a default
    text, under the search field. Only where creating is cheap, reversible and needs nothing but a name.
  - `data-suggest-url="/Suggest?doc=5"` is fetched with GET when the panel opens first and nothing is chosen, and answers `[ { "value": "7" }, { "name": "New Corp" } ]` or `{ "items": [ … ] }`: a `value` is an option that is
    there, a `name` that is not an option is a suggestion that creates it (only with `data-create-url`; a name that equals an option is that option). They stand under *Suggestions* above *All* while nothing is chosen
    and nothing is searched, and the closed field says "3 suggestions" in the colour of a link. A page that gets the suggestions of many pickers in one request calls `MatUi.picker.suggest(wrapper, items)` itself.
  - From code: `MatUi.picker.set(wrapper, value)` chooses a value and fires change (for several choices the whole value: a string joined by `data-sep`, or an array), `MatUi.picker.addOption(wrapper, { value, name, description, tags })` adds
    an option (made with `textContent`, never markup). Texts: `data-create-label='Create tag "{0}"'` on the wrapper, and `data-pk-create`, `-creating`, `-created`, `-createfailed`, `-createhint`, `-suggestions`, `-all`,
    `-suggestioncount`, `-suggestionone` on the wrapper or on `<html>` (section 3a).

- A choice from a list that can grow without limit (accounts, customers, instances) is a select whose options come from the **server** (`FORM-25`): `data-source-url` on the wrapper; the endpoint answers
  `GET <url>?q=<text>&page=<n>` with `{ "items": [ { "value", "name", "description" } ], "more": true, "total": 2400 }`, only with what this user may choose. Put the chosen value into the wrapper as an option so the
  closed field can name it:

  ```html
  <div class="mat-picker" data-picker="select" data-source-url="/api/accounts/lookup" data-placeholder="Choose an account">
    <input class="mat-picker__input" id="account" name="account" value="7" required />
    <div class="mat-picker__options" hidden>
      <button type="button" class="mat-picker__option" data-value="7"><span class="mat-picker__text"><span class="mat-picker__name">Anna Albers</span></span></button>
    </div>
  </div>
  ```

- Files that the user sends (documents, photos, attachments) are chosen in a **file upload** (`FORM-21`): `<div class="mat-upload" data-upload>` around the real `<input type="file" class="mat-upload__input">`, which is
  what the form posts and validates (`accept`, `multiple`, `required` are its own; without the script it is the native file field). The script draws a drop zone, the list of the chosen files with a remove button
  each (a thumbnail for an image) and names every refused file with its reason. `data-max-size="10MB"` and `data-max-files="5"` are checked as the files arrive, `data-paste` adds pasted images, `mat-upload--compact`
  is one row. **The server checks type, size and number again.** An app that sends the files itself (XHR, `fetch`) listens to `mat:upload-change` and draws progress with `MatUi.upload.setProgress(el, file, 0..100)` and
  `MatUi.upload.setError(el, file, "Message")`; the texts are `data-up-<name>` on `<html>` (section 3a):

  ```html
  <div class="mat-field">
    <label class="mat-label" for="docs">Documents</label>
    <div class="mat-upload" data-upload data-max-files="5" data-max-size="10MB">
      <input class="mat-upload__input" type="file" id="docs" name="docs" multiple accept=".pdf,image/*" />
    </div>
    <span class="mat-error" aria-live="polite"></span>
  </div>
  ```

- A search that finds while the user types is a **search with suggestions** (`FORM-23`): `<div class="mat-search" data-autocomplete>` around a real `<input class="mat-search__input" type="search">` with its label, in a
  `<form role="search" action="/Search">`, so Enter sends it and without the script it is a plain search field. The script draws the magnifier, a clear button and the popup of a WAI-ARIA combobox (grouped suggestions that
  are links, the part of a title that matches marked, a live region that counts them) and handles the keys: the arrow keys (they wrap), Home and End, Enter (the active option, else the form), Escape (closes, then clears) and Tab.
  The suggestions are asked from `data-search-url="/api/search"` (`GET ?q=text&limit=8`, the answer `{ "groups": [ { "name": "Components", "items": [ { "title": "Buttons", "text": "…", "href": "/Components/buttons", "icon": "play", "kind": "component", "id": "buttons" } ] } ] }`:
  the texts are put into the page as text, never as markup, and only http and https addresses are followed) or they are the page's own, `data-items='[…]'` or `MatUi.search.setItems(el, groups)`. `data-min`, `data-delay`
  (120 ms), `data-limit` (8), `data-results-url="/Search"` (the last row, All results for …) and `data-recent="key"` (the last five choices, kept in the browser per app and key) are optional;
  `data-key="/"` focuses the field with `/`, quietly: plain keys only, no key is shown in the field and there is no Ctrl+K, it is a search and not a command palette (a key that another element has as `data-shortcut` stays that element's). On a phone the focused field is a full-screen panel with an X.
  Your server answers `/api/search` itself (the toolkit sends nothing else): the answer for the site is built by `SearchIndex` of this repository, which an app can read as an example. `mat:search-select` (cancelable) tells the page
  what was chosen; the texts are `data-sr-<name>` on `<html>` (section 3a); `--mat-search-radius`, `--mat-search-height` and `--mat-search-width` are the documented properties (section 4c):

  ```html
  <form role="search" action="/Search" method="get">
    <label class="mat-sr-only" for="q">Search</label>
    <div class="mat-search" data-autocomplete data-search-url="/api/search" data-results-url="/Search" data-recent="app">
      <input class="mat-search__input" type="search" id="q" name="q" placeholder="Search" />
    </div>
  </form>
  ```

  In the **header bar** (`SHELL-20`) the same markup stands in `<div class="mat-topbar__search">` after the breadcrumb: a field of 18rem before the icons, one icon button below 640 px that opens the panel.

- A set-up with several steps is a **wizard** (`FORM-26`): one wide card `mat-auth__card mat-auth__card--wide mat-wizard` with `mat-wizard__head` (logo, `h1`, a muted line "Step 3 of 5: Contact"), the bar `mat-steps` (`is-done`, `is-active` with `aria-current="step"`, a
  `mat-sr-only` text in each item), the step `mat-wizard__step` (`mat-wizard__title` with an icon, `mat-wizard__text`, the fields) and `mat-btn-row mat-wizard__actions` (Continue, Skip, Back, `mat-btn-row__spacer`, the way out as `mat-btn--ghost mat-btn--end`).
  **One page per step** is this markup drawn by the server with links for the buttons; it needs no script. **All steps in one page**: put `data-wizard` on the `form.mat-form`, write every step as a `mat-wizard__step` (`data-label`, `data-optional` to offer Skip),
  the line of the head as `[data-wizard-status]` and the buttons as `[data-wizard-next]`, `[data-wizard-back]`, `[data-wizard-skip]` (all `type="button" hidden`) and `[data-wizard-submit]`; the script shows one step, checks it before Continue, marks the bar, moves the focus
  to the title and announces the step. `mat:wizard-step` (cancelable) tells the page, `MatUi.wizard.go / next / back / current` drive it, the texts are `data-wz-<name>` (section 3a). The example on the components page is the one to copy.
- Numbers that go somewhere are a **chart** (`TABLE-06`): `<figure class="mat-chart" data-chart="bar">` (or `line`, `ring`) with `<figcaption class="mat-chart__title">` (add `mat-sr-only` when the card around it has the same title) and exactly one
  `<table class="mat-table mat-chart__data">`. The first column is the category (`<th scope="row">`), every other column a series, its name in the head; a cell is `<td class="mat-num" data-label="2026" data-value="48920">48,920.00 €</td>`: the text as the app
  formats it, the number with a point as the decimal sign (empty: no value). Attributes of the figure: `data-stacked`, `data-area`, `data-unit="€"` (behind the numbers of the axis), `data-chart-max="100"` (a fixed end of the axis); of a row: `data-partial` (the
  period is still running; leave it out of every other row, Razor writes a `data-*` attribute with `null` as an empty one). The middle of a ring is the text of the `<tfoot>`. `mat-chart--sm` is the low one for a tile. The script draws the SVG, the legend, the line of values and the button for the table; nothing else is in the markup. With more than four series
  (a ring: six segments) it draws nothing and the table stays. After the app has changed the table call `MatUi.chart.refresh(figure)`; `mat:chart-select` says which category is chosen; the texts are `data-ch-<name>` (section 3a).


- **Containers and the grid:** a page inside the shell is `mat-page`; one without it (sign-in, a shared link) is `mat-container`. For a layout you have decided use the twelve columns
  (`mat-cols` with `mat-col-12 mat-col-md-6 mat-col-lg-3`); for cards that fill the row `mat-grid`; for the small cases `mat-stack` and `mat-row`. The breakpoints are the same in every app:
  `sm` 600, `md` 900, `lg` 1200 px, mobile first. See the **Layout** page.
- **Utilities** set one property from the scales of the toolkit: spacing on the 4 px scale (`mat-mt-4`, `mat-px-3`, `mat-gap-2`), display and visibility (`mat-d-none mat-d-md-block`), flex,
  text, colour and tints, borders, radius, shadow, sizing. Use them on elements of your own pages, not to repair a component, and prefer `mat-stack` to a margin on every child. See the
  **Utilities** page.

## 4b. More icons: the optional library (`ICON-05`)

The sprite of the toolkit has the icons the apps share. If an app needs more (a smart-home app needs a lot), it takes the **icon library** from the Foundations → *Icon library* page: 1,900 icons in
categories, an icon can be in several, with *General* and *Home automation* first. It is made of files of its own and the toolkit does not depend on it, so skip this section if you do not need it.

- Take what you need: the sprite `matui-iconlib.svg` (inline once per page, ids `mat-il-NAME`, next to the toolkit sprite), or single icons (`/ui/iconlib/svg/NAME.svg`, or the markup from the dialog of an icon), and `LICENSE.txt` with them.
- Use it like the others: `<svg class="mat-icon" aria-hidden="true" focusable="false"><use href="#mat-il-lamp"></use></svg>`. An icon without a visible label needs an `aria-label` (`ICON-03`).
- An icon that gets a meaning in your interface (save, delete, filter …) belongs in the sprite of the toolkit (`ICON-02`: one meaning, one icon everywhere), not only in the library.

## 4c. Change the shape of a control: component properties (`SPACE-06`)

If the app wants its buttons square, its cards roomier or its tabs thicker, it does **not** override `.mat-btn`: it sets one of the documented properties `--mat-<component>-<aspect>`
(80 of them: `--mat-btn-radius`, `--mat-card-pad`, `--mat-table-pad-y` ...; every one with its type and its default on **Foundations → Tokens → Component properties**, on the page of the component and at
`/api/properties`). They have **no value in the toolkit**: each use is `var(--mat-btn-radius, var(--mat-radius))`, so an app that sets none looks exactly as before. Where you set it decides who gets it:

```css
:root             { --mat-btn-radius: 0; }           /* every button of every page of the app */
[data-app="mymat"] { --mat-card-pad: var(--mat-space-4); } /* the apps with that data-app (also inside a preview frame) */
.my-toolbar       { --mat-btn-height: 36px; }        /* the controls inside this one element and nothing else */
```

A custom property inherits, so an element sets it for itself and everything inside it. Use a value of the type the table gives: a length (`6px`, `0`, `var(--mat-space-3)`), a number
(a font weight), a duration; a colour or a font only as a token. Three things to know: a **height is a floor** (`--mat-btn-height`, `--mat-input-height`, `--mat-tabs-height`, `--mat-nav-item-height`,
`--mat-menu-item-height`, `--mat-search-height`: their default is the control height, 40 px with a mouse and 44 px on a touch screen), so keep it at 44 px or more under `@media (pointer: coarse)` (`MOBILE-04`: set a smaller one
only inside `@media (pointer: fine)`); a property of the **default size** leaves the `sm` and `lg` sizes alone (the radius is the exception: one value for every size of a control); and a property
changes a shape, never a colour or a shadow (`COLOR-01`, `SPACE-03`). The accent, the surfaces and the dark mode stay the tokens' business.

**Setting them in the Studio** (stage 12): a company edits the properties on *Studio → Brand → Components*, next to the real control with a live preview, and an app on its own edit page (*Overrides of this app*); the Studio writes them
at the end of `matui.css` (the apps part), so an app that copies the files needs to do nothing. The order in which values win is **the toolkit's defaults, the brand, the app (`[data-app="id"]`), and, last, a colour scheme the user chose**
(`data-scheme` is a more specific selector). Ranges that the editor holds a value to: a radius 0 to 24 px, padding and gaps 0 to 48 px, a border 0 to 4 px, the width of a dialog or a toast 200 to 960 px, a weight 100 to 900, small text 11 px and up (table and breadcrumb 12 px).
**Touch targets:** a height of 44 px or more is written for everyone; a height under 44 px (never under 32 px) is written inside `@media (pointer: fine)` and so applies with a mouse only, while a touch screen keeps the 44 px of `--mat-control-h`.
**The hit area is 44 px, not the mark:** on a touch screen what takes the tap is at least 44 px in width and in height (`MOBILE-04`), whatever the drawn mark is. The toolkit does it for its own controls inside
`@media (pointer: coarse)` only (with a mouse nothing moves): the label of a check or a switch is 44 px high and the mark keeps following `--mat-check-size` and `--mat-switch-*`; a small button inside something larger
(the X of a chip, the clear button of a field) has a centred `::before` of 44 px (the `::after` of an element with `data-tip` is its tooltip); a row of shapes that does not fit at that size (a rating of ten on a phone) goes on a second row. Do the same for a small control of your own:
a padding on its label or a `::before` (`content: ""; position: absolute; left: 50%; top: 50%; width: 44px; height: 44px; transform: translate(-50%, -50%)` on an element with `position: relative`) in a `(pointer: coarse)` block, and
check it in a touch-emulating browser (`tests/e2e/touch-audit.js` of this repository measures a whole site: `node touch-audit.js <url>`). Only the `--sm` and `--compact` variants stay at 36 px, and a link inside a sentence is exempt.
Do the same in an app's own CSS (the example above). `(pointer: fine)` is the device's primary pointer: a laptop with a touch screen counts as a mouse. A brand can also change, inside a colour scheme, the colours that scheme sets, and an app its radii, spacing, type and motion tokens on `[data-app]`.

## 4d. Printing (`SHELL-23`)

The toolkit prints the content of a page and not its frame; **an app has nothing to do for it, and deletes its own print styles for the menu and the header bar**.

- **Left out:** the menu (open, or folded to its icons), the header bar with its open tabs, the footer, the toolbar with its chips, the pagination, every button and row of buttons, the columns for ticks and actions, toasts and dialogs. `mat-no-print` leaves out something else, `mat-print-only` is seen on paper only
  (the address of the company above a report).
- **Always light:** black on white, without shadows, whatever the page shows (dark, a colour scheme, a look). The accent of the app stays. Browsers do not print backgrounds, so a pill and a badge have a line; a colour of your own that carries a message needs a word beside it (`COLOR-04`).
- **Tables** print as tables with every column, also those that the screen leaves out, with their head on every page; a row, a card without a table and a chart are not torn in two. A chart is printed as it is shown, as a drawing or as its table; one that is wider than the paper is drawn anew for its width, a narrow one (printed from a phone) keeps its size.
- **A button that prints:** `data-print` prints the page, `data-print="#receipt"` only that element; from a script `MatUi.print('#receipt')`. Of a list with a preview the list is printed, and the button in the preview prints the preview. An open dialog is printed only when it is the
  element or holds it.
- **A document with a layout of its own** (an invoice, a label) is a PDF that the server makes.

## 5. Dialogs (`DIALOG-*`)

- **Every confirmation, alert and input is a dialog** of the toolkit: `data-confirm="…"` on a button, link or form; `MatUi.confirm`, `MatUi.alert`, `MatUi.prompt` from a script. Remove
  every `window.confirm`, `alert` and `prompt` (`DIALOG-01`).
- **On a phone every dialog is full screen with the X at the top right** (`DIALOG-03`): the toolkit does this for `<dialog class="mat-dialog">`. If the app has its own modal, replace it.
- Destructive confirmations: *Cancel* first, a space, the red button last (`DIALOG-06`).
- **A toast is seen above an open dialog** (`SHELL-12`): `MatUi.toast(message, { tone })` keeps the toasts inside the topmost dialog the toolkit has opened and puts them back on the page when it closes. A modal dialog
  is in the top layer of the browser, so nothing outside of it is seen above it, whatever its `z-index`: an app does not need a toast layer of its own for its dialogs (and one outside the dialog would be hidden).
- **A toast waits while it is being read** (`SHELL-12`): it goes after 6 seconds (`MatUi.toast(message, { tone, timeout })`: `timeout` in milliseconds), but not while the pointer is over it or the focus is inside it (its X); the time that was left then runs
  again when both have gone, 1.5 seconds at least. A toast lets taps through to what lies under it, so the pointer is found by its position and a touch screen has no hover. Escape on a toast that has the focus closes that toast only, and the focus goes back to where it was.
  An app that needs a message to stay until the user has read it uses an alert (`mat-alert`), not a toast: a toast is for what just happened.

## 6. Delete your own design code

- **Colours:** replace literal colours and the app's own variables with the `--mat-*` tokens (`COLOR-01`). The registry lists each app's old token scheme (`TokenScheme`) to ease the search.
  Do not keep a second dark mode: the toolkit's dark set is the one (`COLOR-02`).
- **Inline styles and inline scripts:** none (`CODE-02`). A width that is data goes into a class or is set by the script (`data-value` on `mat-meter`).
- **Decoration:** gradients, glow around buttons, blur behind bars, cards that lift, tinted icon tiles next to titles and upper-case spaced labels go too (`COLOR-06`, `SPACE-02`,
  `SPACE-03`, `SHELL-09`). The toolkit is flat on purpose; an app that keeps its own decoration next to it looks like two designs.
- **Fonts:** the system stack, no web font from another site (`TYPE-01`); the only exception are the font files of the company's own brand (6b, `IDENT-08`). **Icons:** the sprite, no icon font, no emoji (`ICON-01`).
- **Classes:** the toolkit's `mat-*` for what it ships; the app's own classes keep the app's prefix (`CODE-02`, `CODE-04`).

## 6a. Keep up with the releases

When the Studio is on, MatDesign publishes **releases**: the toolkit files of one moment under a version, with their hashes. An app that wants to follow them asks `/releases/latest.json`, compares its `version`
with the one it carries, and when the release is newer copies `/releases/<version>/matui.css`, `matui.js`, `matui.boot.js` and `matui-icons.svg` into its static files (or the archive `matui-<version>.zip`),
checking each file against the SHA-256 of the manifest. Every release also carries `styleguide.html`, the rules and every component with its examples as one static page (`/releases/<version>/styleguide.html`), and `design.json` with the same as data. The app still carries its own copy (`CODE-03`): the release is where the copy comes from, not something it loads at run time. The Studio's **Versions** page is where it is written down which release each app has,
and which apps are behind.

A company that runs its own instance starts from the **demo** (the Mat apps as sample data) or a **blank** template (docs/STUDIO.md, "Company and templates"): the README of the archive, `design.json` and the styleguide of a release say the company's own name, and the apps of a blank site are the ones its Studio holds.

**The toolkit has a version of its own** (semantic versioning): it is in the first line of `matui.css` and in `MatUi.version`, and `/Changelog` (also `/ui/CHANGELOG.md` and `/api/changelog?since=0.1.0`) says what changed in each version, what breaks and what an app has to do. `node tools/matui-check.js <folder of the app>` finds the app's copy, says which version it is, whether the files are all one version and whether one was changed by hand, and what an update takes with it. How a version is made and how an app updates, step by step: [VERSIONING.md](VERSIONING.md).

## 6b. A white-labelled copy (`CODE-09`)

A company that runs its own MatDesign can have its releases carry its own class prefix and product name (Studio, Release, White label). Such an archive is the same toolkit under other names: the classes are `acme-btn`, the properties `--acme-radius`,
the attributes `data-acme-...`, the events `acme:theme`, the keys of the storage `acme-theme`, the global `window.AcmeUi`, and the files `acmeui.css`, `acmeui.js`, `acmeui.boot.js`, `acmeui-icons.svg` and `acmeui.manifest.json` (the sprite ids are `acme-i-...`). An app that copies
that archive uses the prefix of the archive everywhere this document says `mat-`, `--mat-`, `data-mat-` or `MatUi`, and its own classes carry the app's prefix as before (`CODE-02`): a company that white-labels the toolkit and an app that
copies the original must not share a page. Update by copying all the files of the archive again, never by renaming in the app: the next release has the same names. `node tools/matui-check.js <folder of the app>` reads the product and the file names from
`<name>.manifest.json`, so it checks such a copy like any other (it names the product); a copy without a manifest is looked for under the names of MatUi itself. The version is the same number as the toolkit's: the manifest names the product.
## 6c. The files of a brand: logo, favicon and fonts (`IDENT-08`)

If the company that runs MatDesign has uploaded a logo, a favicon or fonts in the Studio (**Logo and fonts**), a release carries them in a folder `brand/` (and so does the archive `matui-<version>.zip`, under `matui/brand/`), each with its SHA-256 in `manifest.json` / `matui.manifest.json`.
Without them the folder does not exist and nothing below applies. They are files of the company, copied with the app like the toolkit and never loaded from another site (`CODE-03`).

- **Copy `brand/` next to `matui.css`.** The `@font-face` rules at the end of `matui.css` (`font-display: swap`) point to `brand/fonts/<name>`, **relative to the stylesheet**: when the app serves `matui.css` as `/matui.css`, the fonts are `/brand/fonts/<name>`. An app that loads the parts one by one
  keeps `css/` and `brand/` side by side (`css/matui.apps.css` points to `../brand/fonts/<name>`). Copy the whole folder and the whole archive together; the names carry the first ten digits of the hash, so a new logo is a new name and a browser never keeps an old one.
- **A font is used by name in a token of the brand.** The families are in `design.json` (`assets.fonts`) and on the Studio page; the brand sets `--mat-font` or `--mat-mono` to a stack that names the family and ends in a generic one (`"Acme Sans", system-ui, sans-serif`), and `matui.css` already has it.
- **The logo and the favicon** are `design.json` → `assets.logo` (`file`, an optional `dark` variant, `alt`, `width`, `height`), `assets.wordmark`, `assets.favicon` and `assets.appIcon`. Show the logo with its alt text and, with a variant for dark surfaces, as two images the theme toggles
  (`<img class="mat-brandmark mat-brandmark--light" ...><img class="mat-brandmark mat-brandmark--dark" ...>`; `matui.css` has the rules for both the explicit theme and the system); put the favicon in `<link rel="icon" type="image/svg+xml|image/png|image/x-icon" href="/brand/favicon-...">` and the app icon in `<link rel="apple-touch-icon">`.
  Never write the alt text into the app by hand when it can come from `design.json`.
- **Check the copy:** the SHA-256 of each file is in the manifest; `node tools/matui-check.js <folder of the app>` lists a file that was changed.

## 7. Check it

1. Run the app, look at **every page in light and dark, and at 390 px** (`MOBILE-01`). Take screenshots and look at them. Touch every field in a touch-emulating browser: none may zoom the page (`MOBILE-06`: the toolkit gives its own fields 16 px type
   or more inside `@media (pointer: coarse)`; a field of the app's own does the same, with `font-size: max(1rem, 1em)`, and the page never sets `maximum-scale` or `user-scalable=no`). `node tests/e2e/touch-audit.js <url>` of this repository measures the hit area and the type of every field of a whole site.
2. Open the dialogs on the phone width: full screen, X at the top right.
3. Press `/` on a list: the search dialog opens. Tab through a page: the focus ring is visible, the order makes sense (`A11Y-01`, `A11Y-02`).
4. Run the audit again (`node tools/audit.js`) and commit the new `Data/audit.json`: the row of the app should be green where the code allows it.
5. Add the app to the registry if it is new, with its glyph (an icon of the sprite) and its port.

## What the toolkit will not do for you

- Pick the right words: buttons start with a verb, errors say what to do (`BUTTON-03`).
- Decide what belongs in a dialog and what in a page: a dialog that needs more than a screen of fields is a page.
- Keep the app's own behaviour. MatUi is the frame and the controls; the functions of the app stay the app's.
