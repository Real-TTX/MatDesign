<div align="center">

<img src="src/MatDesign.Web/wwwroot/favicon.svg" width="96" alt="MatDesign" />

# MatDesign

**One look for every Mat app – the rules, the toolkit and the studio that maintains them.**

A rulebook with stable IDs, every control with live examples and its code beside it, a layout system,
and **MatUi**: the CSS, one script and an icon sprite that each app copies.
One container, no cloud, nothing loaded from another site.

</div>

![The overview of the components: a tile for each, by group, with a search](docs/images/components-overview.png)

![The page of a component: every example with its code beside it](docs/images/components-code.png)

---

## What this is about

Every Mat app has its own colour and the same design. Without a reference the design drifts: one app puts its
menu on top, another asks with a browser dialog, a third forgets the phone. MatDesign is that reference – as a
website you can open, as a rulebook you can cite (`SHELL-03`, `LIST-03`, `COLOR-08` …), and as the toolkit the
apps are built from. Where the rules can be checked by a test, a test checks them.

On top sits a **Studio**: apps, rules and components are created and changed there, every change is kept as a
revision, and a change becomes a numbered, immutable **release** of the design system that the apps copy from.

## At a glance

**The rulebook**
- **177 rules in 18 areas** – shell, lists, forms, dialogs, colour, mobile, code …
- Each rule has a **stable ID**, a level (*Must*, *Should*, *May*), a source and, where a test enforces it, a check
- Searchable, a page per rule with its history, and as JSON at `/api/rules`; the **search of the site** in the header bar finds a rule by its id (`form 15`)
- A **changelog of the rulebook** – what was added, changed, removed or moved, and when, at `/Rules/Changes` and `/api/rules/changes`; a rule cannot change without a line that says so (a test fails)
- A written **review** of the whole book, with what was found and what the owner has to decide: [docs/RULES-REVIEW.md](docs/RULES-REVIEW.md)

**The toolkit – MatUi**
- **Four files you copy**: `matui.css` (ten parts), `matui.js`, `matui.boot.js` and the icon sprite –
  no framework, no build step, no CDN
- **One accent colour per app.** Hover, tints, links, the focus ring and the dark mode are derived from it
  and checked for **WCAG AA, for every app, in light and dark**
- **91 design tokens**, read from the CSS itself, so the documentation cannot go out of date
- Optional **colour schemes** – *paper*, *high contrast* and *black (OLED)* – as one attribute on `<html>` (`data-scheme`):
  surfaces, lines and text change, the accent never does, and every combination of scheme, mode and accent is checked for AA
- A select **picker** that can **create what is missing and suggest** (`data-create-url`, `data-suggest-url`), and **marks in a colour a user chose**
  (`data-colour` on a tag, a dot or an icon) that can never make a text unreadable, because the colour is only the dot
- A **flat look on purpose**: borders instead of shadows, no gradients, and what is selected is a tint behind
  the whole item, never a bar at one side
- An optional **icon library** in files of its own: **1,925 icons in 54 categories** – an icon can be in several –
  with *General* and **Home automation** (302 icons: lighting, climate, doors and windows, alarm, appliances,
  energy, sensors, rooms, garden, scenes) first. SVG, as one sprite, as single files or as an archive; MatUi works without it
- A **search with suggestions** (`mat-search`, `data-autocomplete`, `FORM-23`): a real field in a form that works without the script, and with it a WAI-ARIA combobox with grouped suggestions from the page or a server, the arrow keys, recent choices and a full-screen panel on a phone; in the header bar (`SHELL-20`) it finds rules, components, tokens, icons, pages and apps, also by German words and with a typo (`Schalter` finds the switch)
- **71 documented component properties** (`--mat-btn-radius`, `--mat-card-pad`, `--mat-table-pad-y` ...) that change the shape of a control
  from `:root`, `[data-app]` or one element, without overriding a class. They have no value in the toolkit (each use falls back to a global token),
  so an app that sets none sees no change; the list, with types and defaults, is read from the CSS

**The documentation**
- **70 components with 228 examples**, an **overview of tiles by group** and a **page for each** (one click from the tile, Previous and Next with the arrow keys), each example with its **code beside it** – coloured, with *Copy* –
  and for each component how to use it: the classes it uses, its properties and the rules it follows
- **Every group in a real page**: the page of a sample app next to the components, on a desktop or a phone,
  the component outlined
- **Layout** (twelve columns, breakpoints) and **utility classes**, the **page patterns**, the **foundations**
  (colour, type, space, motion, 122 icons)
- A **builder** that checks an accent colour, a **palette check** for the 31 apps and an **audit** of how close
  each app is to the rules

**The Studio**
- **Apps, rules and components** with live examples, held to the same checks as the built-in ones
- **History** for every item: each change is a revision, with a diff and a restore
- **Checks**: everything the design system holds itself to, on the data as it is now
- **Releases** through a pipeline – *Check → Version → Build → Publish → Notify* – with the toolkit files, the
  design data and a **styleguide** that opens straight from the release directory
- **Brand**: the company's names and the tokens of the toolkit it sets, light and dark, within limits that keep it usable (touch targets, body text, line height, radii), with a live preview and a contrast check (AA) before it is saved or released
- **Logo and fonts** (`IDENT-08`): the company's logo, word mark, favicon, app icon and font files, judged by what is inside them (an SVG against an allowlist, no script, no outside reference), kept in the volume under their SHA-256, served from the site, shown in the shell and written into every release under `brand/`, with `@font-face` for the fonts
- **Versions**: which release of MatUi each app carries, and which one is behind
- **People and roles** (`CODE-10`): administrators, editors and viewers, decided on the server for every page and every change (a viewer reads everything and changes nothing, an editor maintains the design, only administrators make releases or manage people); each person signs in with their own name, a password an administrator chose has to be changed first, and the activity list names who did what to whom, never a secret
- **Company and templates**: the instance belongs to one company, whose names the site, its releases and the archive carry; it starts from the **demo** (the Mat apps) or a **blank** brand with no apps, and a blank site shows no word of the Mat family (the toolkit's rules, components and changelog are read in the company's words through one map, `TenantWords`)
- **Component properties and overrides**: the 71 `--mat-<component>-*` properties are editable next to the real control with a live preview, per brand, per app (`[data-app]`) and, for the surfaces, inside each colour scheme; a height under 44 px is written for a mouse only, so a touch screen keeps its 44 px; the order is toolkit, brand, app, scheme

## The rules in one minute

- **The menu is always on the left, the logo above it.** At the bottom: the user next to the **3-state theme
  button** (System / Light / Dark), and the version below them. The menu scrolls on its own.
- **The menu can have badges, submenus and more than one menu**, with a **switcher** under the logo, above the user at
  the foot, or both; the menus in its popup can be **grouped** below a parent. The header bar
  can carry **icons at its right end**, and a page can end with a **footer**.
- **The content always has a breadcrumb above it.** A long page has an index ("On this page") – on a small window
  it is an icon in the header bar that opens a dialog.
- **Every list and gallery has a toolbar above it.** *Filter* and *Sort* are buttons that open a **dialog**; *Search*
  is one too, or a field right in the bar with the dialog buttons at its right end.
- **Buttons are always under the content**, from positive to negative: *Save*, *Back*, a space, *Delete*.
  The control enforces the order.
- **Confirmations, alerts and inputs are always dialogs**, never `window.confirm`. **On a phone every dialog is
  full screen with the X at the top right.**
- CRUD is a list plus a separate page; pagination directly under the table; dependent fields only when needed;
  every page is checked on a phone (390 px).

## Screenshots

### The rulebook

![The rulebook with the search field in the toolbar](docs/images/rules.png)

Every rule with its level, source and how it is checked. The toolbar holds the search as a field and puts *Filter*
and *Sort* at its right end.

### Every example shows its code

![The dialogs in dark mode with their code beside them](docs/images/components-dark.png)

The code is never behind a click. From 1600 px of window width it sits beside the example, below that under it
(a switch above the examples keeps it below, remembered in the browser); tables, bars and grids always get the
full width. The classes and `data-` attributes under the title are read from the markup of the examples.

### A group in a real page

![The list page of the sample app with the table outlined](docs/images/components-in-page.png)

Each group has a panel with a real page of the sample app. It loads when opened, switches between desktop and phone,
and outlines the component you pick.

### The icon library

![The icon library: Home automation, 302 icons, the categories beside the gallery](docs/images/icon-library.png)

| One icon: its categories, markup and file | On a phone | The categories on a phone |
|---|---|---|
| ![The dialog of an icon](docs/images/icon-library-dialog.png) | ![The gallery on a phone](docs/images/phone-icon-library.png) | ![The categories as a dialog](docs/images/phone-icon-categories.png) |

Search by name or by what an icon is for (`heating` finds the radiator), narrow by category, click an icon for its
markup and its `.svg`. The files – sprite, catalogue, each icon, an archive – are under `/ui/iconlib/`; the icons are
Lucide's (ISC licence) plus 51 drawn for MatDesign where a smart home needs one that Lucide has not.

### Pickers, the builder and the grid

| A period with flexible dates | A colour with its contrast | The grid of twelve columns |
|---|---|---|
| ![The period picker](docs/images/picker-period.png) | ![The colour picker](docs/images/picker-colour.png) | ![The layout page with the grid](docs/images/layout-grid.png) |

| The builder checks an accent | Which apps look alike? | The toolbar opens a dialog |
|---|---|---|
| ![The builder](docs/images/builder.png) | ![The palette](docs/images/palette.png) | ![The filter dialog](docs/images/toolbar-dialog.png) |

### The same toolkit in an app

![The sample app in dark mode: a list with its toolbar](docs/images/sample-list-dark.png)

The sample app is built from nothing but MatUi, in the accent of one of the apps.

### On a phone

| The menu | The page index | A full-screen dialog |
|---|---|---|
| ![The drawer with the logo, the switcher, the user and the version](docs/images/phone-menu.png) | ![The index of a long page as a dialog](docs/images/phone-index.png) | ![The filter dialog on a phone](docs/images/phone-dialog.png) |

| A list | A picker is a full-screen sheet | The Studio |
|---|---|---|
| ![A list on a phone](docs/images/phone-list.png) | ![The period picker on a phone](docs/images/phone-picker.png) | ![The versions in the Studio on a phone](docs/images/studio-phone.png) |

### The Studio

![The overview of the Studio](docs/images/studio-overview.png)

| An app and its colour | A component with its examples | What changed between two revisions |
|---|---|---|
| ![Editing an app](docs/images/studio-app.png) | ![Editing a component with the live preview](docs/images/studio-component.png) | ![The history of an app with a diff](docs/images/studio-history.png) |

| Every check, run on the data | The releases and the last runs | One run of the pipeline |
|---|---|---|
| ![The checks](docs/images/studio-checks.png) | ![The releases](docs/images/studio-releases.png) | ![A run with its five stages](docs/images/studio-run.png) |

| Which app is behind | The styleguide every release carries |
|---|---|
| ![The versions of the apps](docs/images/studio-versions.png) | ![The styleguide of a release, opened from the release directory](docs/images/studio-styleguide.png) |

## What is on the site

![The overview of MatDesign](docs/images/overview.png)

| Section | What you find |
|---|---|
| **Identity** | The apps of the family and their accent, a contrast report per app, the palette check and the audit. |
| **Rules** | The rulebook, searchable, with a page per rule and its history, and **what changed in the rulebook**. |
| **Foundations** | Colour (light and dark side by side), type, spacing, motion, the icon sprite, the optional **icon library**, and every design token. |
| **Shell** | The frame around every page: switcher, items with badges and submenus, foot, header bar, footer – with a live sample and the HTML skeleton. |
| **Components** | An overview of tiles by group (with a search), and a page for each: buttons, forms, pickers, toolbar, table, pagination, cards, tabs, dialogs, alerts and more – live, with code beside, how to use it, the rules it follows and a real page per group; Previous and Next walk through them (the arrow keys too). Everything on one page: `/Components/All`. |
| **Layout** | Breakpoints and containers, the grid of twelve columns, stack, row and auto grid. |
| **Utilities** | One class, one property: spacing, display by width, flex, text, colour, borders, sizing, position. |
| **Patterns** | The page types (list, gallery, edit, settings, dashboard, sign-in) in real frames, on a desktop and a phone. |
| **Builder** | Try an accent: what the toolkit derives from it, contrast in both modes, the real screens in that colour. |
| **Download** | MatUi as an archive or file by file, and the design system as JSON (`/api/rules`, `/api/rules/changes`, `/api/tokens` …). |
| **Studio** | Behind a sign-in; the first visit creates the first user, an administrator, in a setup assistant; administrators add editors and viewers – see [docs/STUDIO.md](docs/STUDIO.md). |

## Quick start

Ready-made images are published to the GitHub Container Registry by the GitHub action:

| Tag | Built from | Use it for |
|---|---|---|
| `ghcr.io/real-ttx/matdesign:latest` | `main` | releases |
| `ghcr.io/real-ttx/matdesign:nightly` | `dev` | the newest features |

### 1. Just run it

Copy this into `docker-compose.yml` and start it – nothing else needed:

```yaml
services:
  matdesign:
    image: ghcr.io/real-ttx/matdesign:latest
    container_name: matdesign
    restart: unless-stopped
    ports:
      - "8060:8060"
    volumes:
      - matdesign-data:/data

volumes:
  matdesign-data:
```

```bash
docker compose up -d
```

Open **http://localhost:8060** (health check: `/health`). No variables, no `.env` file. The image runs as an unprivileged user,
needs no Docker socket and holds no secrets.

Without Compose:

```bash
docker run -d --name matdesign --restart unless-stopped -p 8060:8060 \
  -v matdesign-data:/data ghcr.io/real-ttx/matdesign:latest
```

### 2. The first visit: the setup assistant

The **Studio** is where apps, rules and components are maintained and a change becomes a release. Open
**http://localhost:8060/Studio** right after the start: the **setup assistant** asks in three steps for your **company**, for
the **template** the site starts from, and for the first administrator – a name and a password (at least 10 characters, typed
twice) – signs you in and leads into the Studio. From then on the Studio asks for a name and a password (repeated failures
lock that name out from that address for a while). Administrators then add the other people under **People**: an **editor** maintains the design, a **viewer** reads everything and changes nothing, an **administrator** can also make releases, change the company and the white label setting and manage the people.

![The setup assistant, step 2: the template the site starts from](docs/images/studio-setup.png)

**Start your own.** MatDesign is software for any company that builds its own branding, toolkit and release pipeline; Mat is the
first company and the sample. Choose **Demo** to look around with the Mat apps as sample data and change them, or **Blank**
to start with your own brand and no apps: the site, its releases and the archive then carry your names (company, short name,
site name, tagline), the Mat apps, the audit of their repositories and the Mat brand are not offered, and you add your own
apps in the Studio. The **Company** page changes the names and switches the template later; nothing is deleted when you do,
and switching back brings the other layer back.

Whoever opens the page first becomes the administrator, so do it right after the start. The password is kept as a salted hash
in the `matdesign-data` volume, which also keeps everything the Studio saves; an update is just
`docker compose pull && docker compose up -d`. A volume from before the people and roles keeps working: its `admin.json` becomes the first administrator, with the same password. If you lose the only administrator's password, delete `users.json` in the volume and restart
(`docker exec matdesign rm /data/users.json && docker restart matdesign`): the assistant shows again, and the other people are created again.
[docs/STUDIO.md](docs/STUDIO.md) describes what the Studio does and what it deliberately does not.

### 3. Use the toolkit in an app

```html
<html lang="en" data-app="yourapp">
<head>
  <script src="/matui.boot.js"></script>               <!-- applies the saved theme before the first paint -->
  <link rel="stylesheet" href="/matui.css" />
</head>
<body>
  <!-- the contents of matui-icons.svg, inline, once -->
  ...
  <script src="/matui.js"></script>
</body>
</html>
```

```css
/* the colour of the app, nothing else */
[data-app="yourapp"] { --mat-app-accent: #2f6feb; }
```

**Copy the files, do not link them.** An app carries MatUi itself and never loads it from another site (rule `CODE-03`):
it has to work offline and as a PWA. The **Download** page has the archive, a release of the Studio has the same files
under `/releases/<version>/`, and [docs/ADOPTING.md](docs/ADOPTING.md) is the checklist for moving an existing app over.

### 4. From source

```bash
./scripts/redeploy.ps1                                    # rebuild the image and redeploy the dev stack
docker compose -f docker-compose.dev.yml up -d --build    # the same without the script
```

The development stack runs on **http://localhost:8060**; a fresh volume starts with the setup assistant like the release does
(the browser checks create the administrator `admin` with the password `studio-dev` when they find none).
Without Docker (the Studio needs a data directory):

```bash
MATDESIGN_DATA=./data ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/MatDesign.Web --urls http://localhost:8060
```

### Settings that matter

None of them is needed to run it – the image has the right defaults.

| Variable | Default | Meaning |
|---|---|---|
| `MATDESIGN_DATA` | `/data` (in the image) | Data directory of the Studio; it must be writable. Without it the Studio is off and the site is read-only |
| `MATDESIGN_ADMIN_PASSWORD` | – | Optional, for automation (CI, a throwaway stack): the password of a built-in administrator `admin`, which skips the setup assistant and is not written to the volume. It wins over a person of the same name in the volume |
| `MATDESIGN_TEMPLATE` / `MATDESIGN_COMPANY` | – | Optional, for automation (a throwaway stack, the browser checks): the template (`demo` or `blank`) and the company where the setup assistant starts, and what the site is when no assistant ever ran. Without them: the demo |
| `MATDESIGN_TRUSTED_PROXIES` | loopback and the private networks | Optional: the proxies whose `X-Forwarded-For/-Proto/-Host` are believed (the lock-out of the sign-in counts by that address): addresses and networks, `172.18.0.2, 10.0.0.0/8`, or `none`; a value that cannot be read stops the start |
| `ASPNETCORE_URLS` | `http://+:8060` | Address inside the container |

### The `/data` volume

```
/data
├─ users.json     the people of the Studio: a name, a role and a salted hash of the password each (the first one written by the setup assistant; an old admin.json is kept as admin.json.migrated)
├─ tenant.json    the company and the template, as the setup assistant wrote them (changes are items in studio/)
├─ studio/        what the Studio saves: one append-only log of revisions per item
│                 (apps, rules, components, brand, company, assets, releases, runs, versions in use)
├─ assets/        the files of the brand, named by their SHA-256 and never overwritten or deleted (logo, favicon, fonts)
├─ releases/      one directory per release: the toolkit, design.json, the styleguide, brand/ (when there are assets), manifest.json
└─ keys/          DataProtection keys (the Studio session survives a restart)
```

A release never changes and the site offers no way to delete one – apps may depend on it, so the volume is the only
place that could.

## Status

| Milestone | Content | Status |
|---|---|---|
| Toolkit | MatUi (ten CSS parts, one script, the icon sprite), colour maths, rulebook, app registry | ✅ |
| Site | Rulebook, foundations, shell, identity, builder, download – tests, container, CI | ✅ |
| Components | Menu badges, submenus and switcher, forms (with a **number stepper**, a **slider and range slider**, a **code input**, a **rating** and a **file upload** with a drop zone), **pickers** (select, a **dropdown with checkboxes** and Select all, date and period, time, colour, **tags**, **appointment**), a **calendar** that is always shown, **groups in a table** (rows under a heading that folds, the add row last), content components (with a **carousel** and a **schedule**: agenda, day, week, month and year with calendar weeks), **lists of rows** (like ion-list: contacts, inbox, settings, files, tasks, sliding actions, reordering), **layout system**, utilities | ✅ |
| Flat look | No gradients, glow or blur; selected is a tint (`COLOR-08`); toolbar with search field | ✅ |
| Studio 1–2 | Data store, sign-in, **apps** | ✅ |
| Studio 3–4 | **Rules** and **components** with live examples | ✅ |
| Studio 5–6 | **History** (diff, restore) and **checks** | ✅ |
| Studio 7–8 | **Releases** through a pipeline, served for the apps; **versions** per app | ✅ |
| Setup | The **setup assistant** creates the first administrator; the release compose has no variables and no `.env` file | ✅ |
| Company | The setup assistant asks for the **company** and the **template** (demo or blank); the site, its releases and the archive carry the company's names; a **Company** page; rule `IDENT-09` | ✅ |
| White label | A release can carry the toolkit under a company's own **class prefix and product name** (`acme-btn`, `window.AcmeUi`, `acmeui.css`): renamed on token boundaries in the Build stage, held to nine checks, a trial build in the Studio; rule `CODE-09` | ✅ |
| People and roles | **Users with roles** (administrator, editor, viewer) per instance: `users.json` (an old `admin.json` becomes the first administrator), a capability declared by every page and handler and checked on the server, a People page, an account page, a lock-out per name and address, the activity list that names them; rule `CODE-10` | ✅ |
| Icon library | 1,925 icons in 54 categories, **Home automation** with its areas, search, single files, archive, in a release | ✅ |
| Documentation | **Code beside every example**, a real page per group, a styleguide in every release | ✅ |
| Releases | The real sample pages in a release (today: code and live examples only) | open |
| Components | CSS variables per component, accessibility notes | open |
| Search | A **search with suggestions** as a toolkit control (`FORM-23`) and in the header bar of every page (`SHELL-20`); the site searches rules, components, tokens, icons, pages, apps and patterns, in English and German, at `/api/search` and `/Search` | ✅ |

## Development

Building and testing happens through the container:

```bash
./scripts/redeploy.ps1
```

The tests need no container and no browser; they also start the whole site in memory and crawl it:

```bash
dotnet build MatDesign.slnx          # expected: 0 warnings
dotnet test MatDesign.slnx
```

The behaviour of the script is checked in a real browser (Playwright against the running site, 140+ checks):

```bash
cd tests/e2e && npm install && node run.js http://localhost:8060
```

`node white-label.js` (also in `tests/e2e`) checks the white label build: the Studio page, the renamed toolkit run in the browser behind the renamer of the site, and 243 screenshots of the original and the renamed toolkit compared pixel by pixel.
Each run of the browser checks makes one release (a release never changes), so the dev volume grows;
`docker compose -f docker-compose.dev.yml down -v` followed by `up -d --build` starts it clean.

Other tools: `node tools/icons.js` rebuilds the icon sprite from `tools/icons.base.json` and `node tools/iconlib.js` the icon library from `tools/iconlib/`
(CI fails when either is stale),
`node tools/audit.js` rescans the other repositories for the audit snapshot.

**Versions:** MatUi has a version of its own (`MatUiVersion`, semantic versioning), a [changelog](CHANGELOG.md) (also on the site at `/Changelog`) and a guide for updating an app ([docs/VERSIONING.md](docs/VERSIONING.md)).
`node tools/bump.js <patch|minor|major>` makes the next version, `node tools/matui-check.js <folder of an app>` shows how an app's copy stands against it.

**What the tests hold the site to**, among other things:

- the colour maths against what CSS `color-mix(in oklab, …)` gives, and WCAG AA for every app, in light and dark
- the dark set is written twice and the two copies are identical; no literal colour outside the tokens; no web
  font; every class and property is `mat-`-prefixed; no border on one side of a rounded item
- every page answers, has exactly one `h1`, the menu, the breadcrumb, the theme button, the user and the version, and no
  inline style; every list page has its toolbar above the table; no link leads nowhere
- every example in the catalogue uses classes the toolkit ships, icons the sprite has, labelled table cells, typed
  buttons and unique ids – the Studio holds an example it saves to the same code
- the Studio: the store of revisions, the sign-in and its lock-out (per name and address), the roles (the whole matrix, every handler declares its capability, a crawl as each role), every validator, the checks, the pipeline and the
  hashes of a release, and every page of the Studio against the shell rules

## How it is built

```
src/MatUi              Razor class library: the toolkit (CSS in ten parts, matui.js, the icon sprite). No build step.
src/MatDesign.Core     Colour maths (OKLab, contrast), the app registry, the rulebook, the Studio store and validators. No web types.
src/MatDesign.Web      ASP.NET Core 10 Razor Pages: the site, drawn with MatUi itself. Studio/ and Pages/Studio/ are the Studio.
tests/MatDesign.Tests  xUnit: colours, the rulebook, the CSS and the script against the rules, the catalogues, the whole site in memory.
tests/e2e              The behaviour in a real browser against a running site (Playwright).
tools/                 icons.js (builds the sprite), iconlib.js (builds the icon library from tools/iconlib/), audit.js (scans the other repositories).
docs/                  ARCHITECTURE.md, ADOPTING.md, STUDIO.md, PLATFORM.md
```

- **ASP.NET Core 10** (Razor Pages), plain CSS and plain JavaScript – no framework, no build step, no database
- The CSS is the source of truth for the tokens: the site reads `matui.tokens.css` and shows it
- Every example in the component catalogue is a raw string that is rendered live **and** shown as source, and a test
  parses every one of them
- The Studio keeps revisions as append-only JSON files on a volume; the site works without it

[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) records the decisions, [docs/ADOPTING.md](docs/ADOPTING.md) is the
checklist for an app, [docs/STUDIO.md](docs/STUDIO.md) describes the Studio, [docs/PLATFORM.md](docs/PLATFORM.md) is the platform
contract of the family (what every app offers besides its pages, the sign-in through MatIdentity and the mail through MatSMTP).

The site is in **English**; the apps keep the language of their own interface. The audit is a static scan of the other
repositories (a snapshot in `src/MatDesign.Web/Data/audit.json`): it finds what is written in the files and cannot tell
how a page looks.

## Branches & versioning

| Branch | Purpose | Version |
|---|---|---|
| `main` | Release | `<major>.<minor>.<build>-<yyyyMMdd>` |
| `dev` | Development | `nightly-<build>-<yyyyMMdd>` |
| local | – | `local-<yyyyMMdd>` |

`Major`/`Minor` live in [`Directory.Build.props`](Directory.Build.props), the build number comes from the GitHub
action (`github.run_number`). Images are published to the GitHub Container Registry. The version of the toolkit is
the first line of `matui.css`.
