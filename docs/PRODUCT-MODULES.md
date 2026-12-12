# Product modules: the core product delivers its MatCloud module

**A concept of 2026-12-12, not yet decided.** The owner, after finding that teams cannot be made in MatCloud's `/Do`: the core product is the one code
base and provides its functions to MatCloud as a module, "Das sollte immer so sein!" MatDo is the pilot. This concept is the second step after
[DOMAIN-PACKAGES.md](DOMAIN-PACKAGES.md) (the logic of a product exists once). It sits beside [CLOUD.md](CLOUD.md) (what MatCloud offers every app)
and [APPS.md](APPS.md) (which app does what). How MatCloud loads modules today is MatCloud's `docs/MODULES.md`.

## The rule in one paragraph

When a product has a web app (a Mat app, NAMING.md: web-first), **MatCloud's module of that product is the web app's own code**, hosted a second
time. The product's repository builds it: its pages, its business layer and its data model as a **Razor class library**, plus a thin **adapter** that
implements MatCloud's module contract. MatCloud takes both as a NuGet package by version, as it takes a domain package, and compiles them in. The
product's own server hosts the same library. A feature lands once, in the product's repository, and appears in both places with the next version
MatCloud takes. MatCloud never writes a second implementation of a product. A domain package (DOMAIN-PACKAGES.md) stays what the desktop and iOS apps
share; the module package is the web side on top of it.

## 0. Where we stand (read on 2026-12-12 from `origin/dev`)

| | MatDo (`Development/MatDo`) | MatCloud module `do` (`MatCloud/src/Apps/MatCloud.Apps.Do`) |
| --- | --- | --- |
| What it is | the product: Razor Pages, EF Core on PostgreSQL (9 migrations), accounts of its own or MatIdentity | a second web client, written for MatCloud (live since 12.12., 0.1.95) |
| Data | tables: `Users`, `Teams`/`TeamMembers`, `Projects`, `Sections`, `TaskItems`, `Labels`, `TaskLabels`, `TaskCompletions`, `TaskRotations`, `TaskComments`, `UserKeywords`, `WebhookTokens`, `PushDevices`, `AppDevices` … | no tables: the account's items of the general sync, app `do` (`projects`, `labels`, `tasks`, `settings`, `libraries`), changed under the stream's lock (`SyncService.ChangeAsync`) |
| Business layer | `TaskService`, `ProjectService`, `TeamService`, `QuickAddService`, `LiveService`, `PushService`, `NotificationService` … (scoped services on `AppDbContext`) | `DoBook` (1,067 lines), `DoList`, `DoViews`, `DoText`: a re-implementation on the items |
| Shared | `MatDo.Domain` (parser, recurrence, records, `TaskRules`, `ProjectCalendar`) as a project | `MatDo.Domain` as a package (`MatDoDomainVersion`) |
| Teams, assignees, the Putzplan (rotation) | yes | **no** (a stream belongs to one account: a project shared by several accounts has no place in it) |
| Push, reminders, the daily digest, webhooks | yes (Web Push with VAPID, a hosted `NotificationService`, `POST /api/v1/webhook/{token}`) | no |
| Live updates | Server-Sent Events (`LiveService`, one instance, in memory) | long poll on the stream's revision (`/live/do/revision`) |
| Devices | the app API `/api/apps/v1` ([MatDo docs/APP-API.md](https://github.com/Real-TTX/MatDo/blob/dev/docs/APP-API.md)), sign-in in the browser, token `mdo_…` | the general sync with MatCloud's device token |
| Clients | MatDo Desktop (MatDoDesktop, folder `ThixDo`) and MatDo for iPhone (MatDoMobile) open a "MatDo list" through the app API, with teams | the same clients open a "ThixCloud list" through the general sync ([MatDoDesktop docs/FORMAT.md](https://github.com/Real-TTX/MatDoDesktop/blob/dev/docs/FORMAT.md) › ThixCloud) |

MatCloud's module contract (`MatCloud.Core/Modules/ICloudModule.cs`): a module is a Razor class library under `src/Apps`, referenced by the host
project and listed in `InstalledModules`. It brings its id, its home, its menu, its tables through `ConfigureModel` on MatCloud's one `AppDbContext`
(one migration history), its routes (`DeviceEndpoints.ForApp`), its hourly housekeeping, its erasure and its usage. Its pages use MatCloud.Core's
layout, `AppPageModel`, `CurrentUser` and `Actor`. A module can only be written inside MatCloud's repository today, and that is why MatDo was written
a second time.

## 1. How MatDo ships the module

### Recommended: one Razor class library, two hosts, compiled in

MatDo's repository gets three projects beside `MatDo.Domain`:

| Project | What | Who hosts it |
| --- | --- | --- |
| `src/MatDo.Web` (new, Razor class library, packed) | the product: `Data/` (the EF model without the accounts, its migrations), `Services/` (the business layer), `Pages/` (Heute, Eingang, Demnächst, projects with list, board and calendar, sections, labels, tasks, teams with members and the Putzplan, completed, the settings of the product: keywords, notifications, hotkeys, webhooks), `Api/` (the app API, push, webhook, live), its texts, `wwwroot/js` (under `_content/MatDo.Web/`) | MatDo and MatCloud |
| `src/MatDo` (the deployable, as today) | the shell of the standalone server: `Program`, accounts, sessions, sign-in, register, password, administration, system, MatPlatform, the layout with MatDo's brand, the PWA at `/` | MatDo only |
| `src/MatDo.CloudModule` (new, packed) | the adapter: `DoModule : ICloudModule`, which maps MatCloud's account to a MatDo person, registers `MatDo.Web`'s services, routes and pages under `/Do`, and answers usage and erasure | MatCloud only |

The three layers of the ground rule (models, business layer, frontend) stay folders of `MatDo.Web`; pages never touch the `DbContext`. Splitting them
into three projects is possible later and changes nothing here.

**The seam.** `MatDo.Web` does not know who hosts it. It asks a small interface that each host implements once (`IDoHost`):

- **who acts**: the person (id, display name, whether an administrator), a browser or a device, the language and time zone;
- **people**: the names of person ids (assignees, comments, members), and finding one person to add to a team (section 3);
- **the shell**: the layout to use, the base path (`/` in MatDo, `/Do` in MatCloud), the public address (links of device sign-ins, the push subject);
- **the database**: the connection, so `MatDo.Web`'s `DbContext` runs on the host's PostgreSQL.

**Paths.** The pages keep their routes (`@page "/Today"`). MatCloud prefixes every page of `MatDo.Web`'s assembly with `/Do` through a page route
convention; MatDo adds none. Links go only through `asp-page` and `Url.Page`, never as written addresses, and the scripts read the base path and the
API address from attributes of the shell (`data-matdo-base`). The old addresses of MatCloud's `/Do` (`/Do/Inbox`, `/Do/Project/…`) get redirects in
the adapter. MatCloud's PWA of the module keeps `/Do/manifest.webmanifest`; the service worker of the push gets the scope `/Do/`.

**The look.** Both hosts wear MatUi, and the module's pages wear MatDo's brand in MatCloud already (`AppBrands`). `MatDo.Web` uses only MatUi's
classes plus its own stylesheet; it states the lowest MatUi it needs, and a host below it fails its test.

### MatCloud's side: a module SDK

An outside repository cannot reference `MatCloud.Core` (the whole platform with its `AppDbContext`). So MatCloud cuts out what a module needs into a
small package of its own, **`MatCloud.Modules`**, published from MatCloud's repository like a domain package (same feed, same workflow, a tag
`MatCloud.Modules/v<x>`):

- `ICloudModule`, `AppUsage` and the host services a module may ask for: the account that acts, an account by id or by sign-in name, whether the app
  is on, the guard of device routes (`ForApp`), the signal of a change (`RevisionSignals`), the layout of the app pages.
- The members that take `AppDbContext` today (`MaintainAsync`, `DeleteDataAsync`, `UsageAsync`) take the request's services instead; MatCloud's own
  modules get their `AppDbContext` from them. `ConfigureModel` stays for MatCloud's own modules only.
- New: `DbContexts` (a module may bring its own `DbContext`, section 2) and `SyncCollections` (the collections of the general sync a module with an
  API of its own still keeps, section 4).
- `MatDo.CloudModule` compiles against `MatCloud.Modules` with `PrivateAssets="all"`: MatCloud supplies the assembly. The adapter names the SDK major it
  was built for; MatCloud refuses to start with a module of another major, so a mismatch fails in CI and never in production.

The order of the packages is a circle only on paper: MatCloud publishes `MatCloud.Modules` → MatDo builds `MatDo.Web` and `MatDo.CloudModule`
against it → MatCloud takes them by version (`MatDoModuleVersion` in `Directory.Build.props`, as `MatDoDomainVersion` today). A change that breaks the
SDK needs a new major and one release of each; that should be rare.

### Not recommended

- **A plugin loaded at run time** (an assembly dropped into MatCloud's container, built at MatDo's build time). MatCloud's rule is one image, built
  together and tested together. A plugin would bring its own copies of ASP.NET Core, EF Core and Npgsql into a load context of its own (version
  conflicts at run time instead of at the build), its migrations would run unseen by MatCloud's CI, and no test would see MatCloud and MatDo
  together before a server does. What a plugin would give, MatDo changing without a MatCloud release, is not wanted: MatCloud takes a new version on
  purpose, as with a domain package.
- **MatCloud as a proxy in front of a MatDo container** (`/Do` forwarded to a MatDo of its own). One code base, but two servers to run per cloud, two
  account stores to keep alike, and the devices would need MatDo's sign-in besides MatCloud's. MatCloud is meant to run as one image.
- **Keep MatCloud's re-implementation and port every feature** (teams next). That is the copy the owner ruled out.

## 2. Storage inside MatCloud

### Recommended: MatDo's own model, in its own schema, on MatCloud's database

- `MatDo.Web` has its own `DbContext` (`MatDoDb`, today's `AppDbContext` of MatDo without the accounts and sessions) with **its own migrations,
  made in MatDo's repository**. Both hosts run exactly these migrations.
- Its tables live in the schema **`matdo`**, with its own history table (`matdo.__EFMigrationsHistory`). MatDo moves its tables there once (a
  migration with `EnsureSchema` and `RenameTable(…, newSchema: "matdo")`), so the migrations are the same text in both hosts. MatDo's accounts and
  sessions stay in its host's own context in `public`.
- MatCloud runs its own migrations first, then each module's `DbContext` (the SDK's `DbContexts`), at the start, as it does now. One database means
  one backup: MatCloud's dump holds the module's tables too.
- **People.** Every table of MatDo that points to a person points to `matdo.People`: one row per person, `Id` = the host's account id (not generated),
  with what MatDo keeps about a person beside the sign-in: display name and e-mail (copied from the host at sign-in), time zone, language, the
  automatic projects and labels, reminder minutes, digest time. In MatDo these columns move out of `Users` into `People` with the same ids; `Users`
  keeps e-mail, password hash, role, lockout, theme and the MatIdentity subject. In MatCloud the adapter makes the row at the first visit of an
  account and updates the name at every sign-in.
- **Settings of the installation** (the VAPID key pair of the push, today in `SystemSetting`) move into a table of `matdo`, so each host has its own.
- MatCloud's rule "one model, one migration history" (MODULES.md) becomes: **one history for MatCloud's own model and its own modules; a product
  module brings its own history in its own schema.**

### Not recommended: MatDo's business layer over a storage abstraction on the general sync

The business layer queries tables: who sees which project through which team, the Putzplan of a week, the check-offs of a task, the change feed of a
device. Rewriting it against a store of items is the re-implementation again, only inside MatDo. And the general sync keeps the data of one app of
**one account** in one stream: a team project belongs to several accounts and has no stream. Teams, the reason for this concept, would not fit.

## 3. Accounts, people, teams and sign-in

- **In the browser** MatCloud signs in as today (local accounts or MatIdentity, `CurrentUser`). The adapter turns MatCloud's actor into MatDo's: the
  account id is the person id. MatDo's sign-in, register and password pages are not mapped in MatCloud.
- **A MatCloud account is a MatDo person** (1:1). Only the module's own data is MatDo's; the account, its devices and its sessions stay MatCloud's.
- **Teams are made of accounts of the same MatCloud.** MatDo adds a member by the exact e-mail (`TeamService.AddMemberAsync`); MatCloud has no e-mail
  column, only the sign-in name (`User.UserName`, mostly the e-mail; LOGIN.md: sign-in always works with the e-mail). In MatCloud the adapter finds a
  member by the exact sign-in name, or by the e-mail once MatCloud keeps one (from MatIdentity's `email` claim): an open decision. Either way there
  is no list of all accounts to pick from: one exact name, as in MatDo today.
- **Privacy** stays MatCloud's rule: an administrator sees the usage of an account (rows and size), switches the app off, deletes an account's data,
  but never reads its tasks. A team is sharing chosen by its owner, as in MatDo.
- **Devices** keep MatCloud's device token of app `do` (`/api/v1/devices/link`, Konto › Geräte). The adapter maps `MatDo.Web`'s app API under
  `/api/v1/do/` behind `DeviceEndpoints.ForApp(routes, "do")`; the actor comes from the device token. MatDo's own device sign-in (`device/start`,
  `device/poll`, Einstellungen › Verbundene Apps, `mdo_…` tokens) stays in the standalone host. So how a device signs in is a part of the seam too.
- **Erasure** (`DeleteDataAsync`: account deleted, "Daten in der Cloud löschen") runs MatDo's own erasure (`AccountDataService`): personal projects,
  labels, keywords, webhooks, push devices, memberships and own comments go; what belongs to a team stays with the team, as in MatDo.
- **Push, reminders and the digest** come along: the adapter registers MatDo's `NotificationService` in `AddServices`; a browser subscribes on `/Do`.
  **Webhooks** too: the address carries the webhook's token (`/api/v1/do/webhook/{token}`), not a device token, with MatDo's rate limit.
- **Live updates**: MatDo's Server-Sent Events, mapped under `/live/do/`. MatDo and MatCloud both run as one instance, which `LiveService` assumes.

## 4. The desktop and iOS contract

### Recommended: a ThixCloud list becomes a MatDo list on MatCloud

- The devices speak **MatDo's app API** to MatCloud, at `<cloud>/api/v1/do/…`, with the device token they already have. The calls, the bodies and
  the change feed are those of MatDoDesktop's `docs/MATDO-API.md` and MatDo's `docs/APP-API.md`; only the sign-in is MatCloud's.
- Both clients have a MatDo list already (MatDoDesktop `LibraryKind.MatDo`; MatDoMobile `MatDoAPI` and `MatDoAPI+Teams`). A ThixCloud list becomes
  that kind with MatCloud's address and token. The mirror of the general sync (MatDoDesktop `CloudRecordMirror`, `CloudSyncItems`; the cloud part of
  MatDoMobile's `ListStore`) retires after the switch. A ThixCloud list gets teams, assignees, the Putzplan and comments by others for free.
- **The records do not change.** FORMAT.md already says that one JSON shape serves folder lists, cloud lists and the app API. The ids become MatDo's
  numbers as strings, the inbox is MatDo's inbox, as in a MatDo list today. FORMAT.md's section "ThixCloud" is rewritten; folder and NAS lists stay
  exactly as they are.
- **What a MatDo list must do that a cloud list does today**: work offline with a queue of changes, and merge per field when it comes back. Where the
  MatDo list kind of a client does less, it is brought up to the cloud list before the switch (step 5).
- **`libraries`** (the person's other lists, without passwords or tokens, so a second computer can offer them) is not MatDo data. It stays in the
  general sync of app `do`, as the only collection (`SyncCollections`). `settings` becomes MatDo's keywords (`UserKeyword`, `GET me` → `keywords`).
- **Finding out**: a client asks `GET /api/v1/do/me`. A MatCloud without the new module answers 404, and the client keeps the general sync. The
  contract of MatCloud gets the next free version for it; the app id stays `do`.
- **Old clients after the switch**: the collections `projects`, `labels`, `tasks` and `settings` of app `do` take no more pushes (the push is not
  applied and says, in German, that MatDo needs an update). That is why the clients are released first (section 6).

### Not recommended: keep the general sync and mirror it into MatDo's tables

Two stores of the same list, a mirror in both directions with its own conflicts, and still no place for team projects, which belong to no single
account's stream.

## 5. Moving the data of today's `/Do`

- **When**: at the first start of a MatCloud with the new module, for each account that has items in app `do`, once. One transaction per account,
  under the lock of its stream, so no device pushes in between. A row in `matdo.Imports` (account, when, counts) makes it run once; a failed account
  is logged and tried again at the next start, the others go on.
- **What becomes what**: the project `inbox` → the person's MatDo inbox; other projects with their `sections` → `Projects` and `Sections`, `view`
  kept; labels → `Labels`; tasks → `TaskItems` with parent, section, labels, priority, dates, rule, deadline and order; `comments` → `TaskComments`
  (author = the account); `completions` → `TaskCompletions` (by the account); `settings.keywords` → `UserKeywords`. Tombstones are not moved.
- **Unknown fields** (what a newer client wrote that MatDo has no column for) cannot be kept by tables. The import counts them per account in its log;
  the items stay where they are (below).
- **Old ids**: every moved record keeps its key of the general sync in `matdo.LegacyIds` (kind, old key, new id, account). The app API answers it
  once to each device (`GET legacy-ids`), so a client renames its local copy and replays changes it had not sent yet, without duplicates. The table is
  dropped after 90 days.
- **The old items stay** read only for 90 days, then MatCloud's housekeeping deletes them. Going back to the old module within that time is possible,
  but loses what was changed since the switch: a rollback is for an emergency, not a plan.
- **Before the rollout** the import runs against a copy of server1's database on a throwaway PostgreSQL on ve-docker-2 (never Docker Desktop on
  pc-terminal), and its counts are compared with the items. A backup of server1 comes first, as always.

## 6. Steps

Each step lands on `dev` with green CI. `main` and every live rollout stay the owner's decision.

1. **MatCloud: `MatCloud.Modules` 1.0.** The SDK cut out of `MatCloud.Core` (section 1), `DbContexts` and `SyncCollections` added; MatCloud's six
   modules move onto it without a change in behaviour; `domain.yml`-like publishing. Done: the package is published and MatCloud's tests are green.
2. **MatDo: the split.** `MatDo.Web` out of `MatDo` (`git mv`, no rewrite), the seam `IDoHost`, `People` out of `Users`, the tables into schema
   `matdo`, links and scripts free of fixed addresses. Done: the standalone MatDo behaves as before (its tests, its e2e in the headless shell, its
   app API unchanged), and a migration test moves a copy of matdo.rltx.de's data.
3. **MatDo: `MatDo.CloudModule`.** The adapter, tested in MatDo against a fake host and a throwaway PostgreSQL; the workflow publishes `MatDo.Web` and
   `MatDo.CloudModule` with one version and the tag `MatDo.Module/v<x>`. Done: both packages published.
4. **MatCloud: take the module.** `MatDoModuleVersion`, the new `DoModule` in `InstalledModules`, the import (section 5), redirects of the old
   addresses; `MatCloud.Apps.Do` stays in the repository, switched off, until step 6. Before that, a list of what MatCloud's `/Do` does that MatDo does
   not, each item ported into MatDo (not kept in MatCloud). Done: tests green, the import checked against the copy of server1.
5. **Clients.** MatDoDesktop and MatDoMobile open a ThixCloud list as a MatDo list on MatCloud when `GET /api/v1/do/me` answers, use the old ids
   once, and keep the general sync otherwise; FORMAT.md and MATDO-API.md say so. Released before the server switches.
6. **Rollout** (the owner's yes): backup of server1, MatCloud with the module, the import runs, the clients update; then `MatCloud.Apps.Do`, its
   tests and its scripts are deleted, and the old items go after 90 days.
7. **Docs**: MatCloud `docs/MODULES.md` (a module from a product), `ARCHITECTURE.md`; MatDo `README`/`CLAUDE.md`; this file, CLOUD.md and APPS.md.

## 7. The other modules

The rule asks one question per module: **is there a core product with a web app whose code MatCloud's module repeats?**

| Module | Core product | Web code outside MatCloud | What follows |
| --- | --- | --- | --- |
| **Do** | MatDo | yes, MatDo | **the pilot** (this concept) |
| **Drive** | ThixDrive, the Thix office apps; and **MatDrive**, a Mat web app for files (my drive, shared drives, shares and links, versions, WebDAV) | MatDrive, if it is the core product of files | the strongest second case: MatCloud's Drive and MatDrive are two servers of files, and Matthix.Apps does not put them in one family. **A decision of the owner**: is MatDrive the core product of the Drive? If yes, the same pattern, after MatDo |
| **Contacts** | ThixContacts (ThixOffice), desktop-first | none: MatContactHub is a directory for telephone systems (contacts from REST, SQL Server and CSV, served by LDAP), a different product | as Calendar: the module is ThixContacts' only web code, and its logic is `ThixContacts.Domain` already. Only if the owner wants MatContactHub to become the contacts product would this change |
| **Calendar** | ThixCalendar, desktop-first, no web app | none | nothing is repeated: the module is ThixCalendar's only web code, and the shared logic is `ThixCalendar.Domain`. Later, once the SDK is stable, the module may move into ThixCalendar's repository (`ThixCalendar.CloudModule`), so a change of the product and its web side land in one commit. Not urgent |
| **Note** | ThixNote, desktop-first (every note a plain file, sync through MatCloud); and **MatNote**, a Mat web app for notes (folders, tags, links, shares, several people) | MatNote, if it is the core product of the Note module | Matthix.Apps does not put ThixNote and MatNote in one family: today they are two products, and the module is ThixNote's web side (`ThixNote.Domain` done). **A decision of the owner**: should MatNote become the core product of notes, with ThixNote as its desktop client? Only then does the pattern apply |
| **Clip** | ThixClip, desktop-first, no web app | none | as Calendar; its logic is the contract |

For a desktop-first product without a web app the rule reads: MatCloud's module is its web side, it takes the product's domain package, and it never
repeats it. Whether that web side lives in MatCloud or in the product's repository is a question of convenience, not of copies.

A Mat product that gets a MatCloud module later (MatBill, MatPaper, MatPhoto have none today) starts with this pattern: its web app ships the module.

## 8. Open decisions

1. **Packaging**: a Razor class library plus an adapter, compiled into MatCloud by version (recommended), or a plugin loaded at run time, or a proxy
   to a MatDo container.
2. **Storage**: MatDo's own model in schema `matdo` on MatCloud's database, with its own migration history; MatDo moves its tables into `matdo` too
   (recommended). This changes MatCloud's rule "one model, one migration history" for product modules.
3. **Team members in MatCloud**: found by the exact sign-in name, or MatCloud keeps an e-mail per account (from MatIdentity) and finds them by it.
4. **Devices**: a ThixCloud list becomes a MatDo list on MatCloud through the app API, the general sync of `do` keeps only `libraries`
   (recommended); clients first, server second.
5. **Moving the data**: automatically at the first start, old items read only for 90 days (recommended), or by an administrator's button.
6. **Push, reminders and webhooks in MatCloud**: on, as in MatDo (recommended), or left out at first.
7. **Drive and Note**: is MatDrive the core product of MatCloud's Drive, and MatNote that of its Note module (with ThixNote as its desktop
   client)? Contacts has no such counterpart (MatContactHub is a directory for telephone systems).
