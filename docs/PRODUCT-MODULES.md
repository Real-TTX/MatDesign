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

- `ICloudModule`, `Actor`, `AppUsage`, the outcome types and the host services a module may ask for: the account that acts, an account by id or by sign-in name, whether the app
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

## 1a. The architecture: four layers, and the rules that keep them apart

The owner: "Architektur ist mir sehr sehr wichtig! Kein Spaghetti!" So the layers and the directions between them are fixed here, and each rule has
a test that fails, not only a sentence.

| Layer | Package (repository) | Knows | Never knows |
| --- | --- | --- | --- |
| **1. Contract** | `MatCloud.Modules` (MatCloud) | .NET and ASP.NET Core only | MatCloud's database, entities, pages, business layer; any product |
| **2. Domain** | `MatDo.Domain` (MatDo) | the .NET base library (DOMAIN-PACKAGES.md) | storage, web, hosts |
| **3. Product** | `MatDo.Web` (MatDo): data, business layer, pages, app API | the domain, EF Core, ASP.NET Core, its own seam `IDoHost` | MatCloud in any form (not even the contract), MatDo's standalone shell |
| **4. Adapter** | `MatDo.CloudModule` (MatDo) | the contract and the product | `MatCloud.Core` and every other assembly of MatCloud |
| Host | MatCloud (`src/MatCloud`, `MatCloud.Core`) and MatDo (`src/MatDo`) | the contract (MatCloud), the adapter and the product as packages; the product as a project (MatDo) | the inside of a product |

**The contract is thin and versioned.** `MatCloud.Modules` holds `ICloudModule`, `Actor`, `AppUsage`, the outcome types and the interfaces of
the host services (section 1), nothing else: no implementation, no entity, no `DbContext`, no page. It has a SemVer version of its own; MatCloud's
own code implements it, and a change of a member is a new major. It is the only thing of MatCloud an outside repository may compile against.

**The product's business layer does not depend on its host.** Inside `MatDo.Web` every service takes three things and nothing else:

- **who acts**: MatDo's own `DoActor` (person id, name, administrator or not, browser or device, language, zone). MatCloud's `Actor` never
  reaches the business layer; the adapter turns it into a `DoActor` at the edge, as MatDo's shell turns its cookie into one;
- **its storage**: MatDo's own `MatDoDb`, on a connection the host gives (section 2). Never the host's `DbContext`, never the host's tables;
- **the host's few answers** through `IDoHost` (people by id, one person for a team, the base path, the public address, the clock).

Never `HttpContext` below the pages, never the host's `CurrentUser`, never a static of the host. So the same services, with the same tests, run in
MatDo alone and in MatCloud. The product's tests run against a fake `IDoHost`; the adapter's tests prove only the translation.

**Rules against ways back** (each one a test, in brackets where it runs):

1. **MatCloud references a product module only as a package**, through its version property (`MatDoModuleVersion`). There is no project of a product
   module under `MatCloud/src/Apps`, and no file of one is copied into MatCloud (MatCloud: a test reads `MatCloud.csproj` and the folder).
2. **No module code of a product in MatCloud's repository**: no page, partial, script or stylesheet that overrides one of the product (a Razor page of
   the host at the same path would silently win over the library's), no subclass, no "small fix here". A fault of the module is fixed in the
   product's repository and comes with its next version (MatCloud: a test lists the routes of the product's assembly and fails when the host serves
   one of them from its own assembly).
3. **The adapter references nothing of MatCloud but the contract**, and the product nothing of MatCloud at all (MatDo: a test reads
   `Assembly.GetReferencedAssemblies()` of `MatDo.CloudModule` and `MatDo.Web`; MatCloud: the start refuses an adapter that references
   `MatCloud.Core`).
4. **The contract never learns a product.** No `MatDo` type, id or special case in `MatCloud.Modules`; what one module needs and others might too
   becomes a general member (`DbContexts`, `SyncCollections`), or stays in the module.
5. **MatDo's shell takes `MatDo.Web` as a project, MatCloud as a package**, as with the domain package: the product is always tested against its own
   code of the same commit.
6. **The standalone MatDo has no line for MatCloud.** Whatever only MatCloud needs is in the adapter.

**A feature stop for the re-implementations.** From the owner's yes to this concept, `MatCloud.Apps.Do` gets only fixes of faults and security,
no new features; a feature for `/Do` goes into MatDo. On 12.12. the board and the calendar were still added to MatCloud's `/Do` as a re-implementation
(MatCloud f20ee99, live in 0.1.95); that work is thrown away at the switch, and the rule is there so that it does not happen again. The same stop
holds for the Drive and the Note module once the owner decides that MatDrive or MatNote is their core product (section 7). The modules that are the
only web side of their product (Calendar, Clip, Contacts) carry on as before until they move (section 7).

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

0. **The feature stop** for `MatCloud.Apps.Do` (section 1a) from the owner's yes; a line in MatCloud's `CLAUDE.md` and `docs/MODULES.md` says so.
1. **MatCloud: `MatCloud.Modules` 1.0.** The contract cut out of `MatCloud.Core` (sections 1 and 1a), `DbContexts` and `SyncCollections` added; MatCloud's six
   modules move onto it without a change in behaviour; `domain.yml`-like publishing; the tests of rules 1 to 4 of section 1a. Done: the package is published and MatCloud's tests are green.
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
8. **The other modules** (section 7): Clip, Calendar, Contacts and Note move into their products' repositories, one at a time; the Drive and the
   Note module follow MatDo's pattern instead if the owner names MatDrive or MatNote their core product. Done: `MatCloud/src/Apps` is empty.

## 7. All six modules

The rule asks one question per module: **is there a core product with a web app whose code MatCloud's module repeats?** Read from `origin/dev`
on 2026-12-12; "shared" means code taken as a package or a project.

| Module | Desktop / iOS product | Mat web app with the same subject | Shared with it today | What follows |
| --- | --- | --- | --- | --- |
| **Do** | MatDo Desktop, MatDo for iPhone | **MatDo** (the same family) | only `MatDo.Domain` | **the pilot**: this concept |
| **Drive** | ThixDrive, the Thix office apps (`DriveContract`) | **MatDrive** (my drive, shared drives, shares and links, versions, WebDAV, NAS) | **nothing**: MatCloud's Drive is a complete second file server | **Decided on 12.12.: MatDrive is the core product**, the pattern after MatDo. MatDrive's module answers MatCloud's `DriveContract` under `/api/v1/drive` (the apps stay as they are; ids and ETags are kept by the move, no byte copied). The gap analysis, the contract of the devices, the move of the data and the split: [MatDrive docs/CLOUD-MODULE.md](https://github.com/Real-TTX/MatDrive/blob/dev/docs/CLOUD-MODULE.md); step 2 (`MatDrive.Web`, the API for apps, every gap item ported) is on MatDrive `dev`, the adapter follows the owner's go |
| **Note** | ThixNote (every note a plain file, `QNSEC1` protection) | **MatNote** (folders, tags, links, shares, several people) | **nothing** yet: MatNote takes `ThixNote.Domain` in its phase 1 | **Decided 2026-12-12: MatNote is the core product, ThixNote its desktop client.** How the two models meet (protected notes the server never reads, ThixNote through MatNote's app API, the import of the `note` items, what sharing means for ThixNote) and the decisions still open: [MatNote `docs/CLOUD-MODULE.md`](https://github.com/Real-TTX/MatNote/blob/dev/docs/CLOUD-MODULE.md) |
| **Contacts** | ThixContacts (ThixOffice) | MatContactHub | **nothing**: MatContactHub does not take `ThixContacts.Domain` | **A decision of the owner**: is MatContactHub the core product of contacts? Matthix.Apps describes it as a directory for telephone systems (contacts from REST, SQL Server and CSV, served by LDAP), not as an address book; the recommendation is **no**, so the module is ThixContacts' web side |
| **Calendar** | ThixCalendar | none | – | the module is ThixCalendar's only web side (logic: `ThixCalendar.Domain`) |
| **Clip** | ThixClip | none | – | the module is ThixClip's only web side (logic: the contract) |

### Where the web side of a product without a Mat web app lives

Calendar and Clip, and Contacts and Note as long as the owner names no Mat core product for them, have no web app outside MatCloud: the module is
the product's only web side. There are three places for its code:

| Place | For | Against |
| --- | --- | --- |
| **The product's repository** (`ThixCalendar/src/ThixCalendar.CloudModule`, `ThixClip/src/ThixClip.CloudModule`, `ThixOffice/src/ThixContacts.CloudModule`, `ThixNote/src/ThixNote.CloudModule`) | where its domain package already lives (DOMAIN-PACKAGES.md section 3); a change of the product, its domain and its web side is one commit with one CI run; MatCloud then holds no module code at all, so rule 1 of section 1a has **no exception** | a desktop repository builds an ASP.NET Core library too (its CI gets a job for it); a module change needs a package version before MatCloud has it |
| A repository of its own per module (`ThixCalendarCloud`) | separate from the desktop build | a third place for one product, two releases for one feature; nothing gained over the product's repository |
| Stays in MatCloud, as the one exception | no move | MatCloud keeps product code, rule 1 needs an exception and a list, and the next module will ask for one too: the start of the spaghetti |

**Recommended: the product's repository**, built exactly like `MatDo.CloudModule` (adapter on the contract, a library for the pages and the
business layer, the product's domain package as a project), after the MatDo pilot has proved the contract. The order is by size and risk: Clip
(smallest, contract only), Calendar, Contacts, then Note. Each move is mechanical: the files move (their history stays in MatCloud's log), the
namespace changes, MatCloud takes the package, the project leaves `src/Apps`. At the end `MatCloud/src/Apps` is empty: MatCloud is the platform and
the host, and every module comes from its product.

A Mat product that gets a MatCloud module later (MatBill, MatPaper, MatPhoto have none today) starts with this pattern: its web app ships the module.

## 8. Decisions (decided 2026-12-12, see the end)

1. **Packaging**: a Razor class library plus an adapter, compiled into MatCloud by version (recommended), or a plugin loaded at run time, or a proxy
   to a MatDo container.
2. **Storage**: MatDo's own model in schema `matdo` on MatCloud's database, with its own migration history; MatDo moves its tables into `matdo` too
   (recommended). This changes MatCloud's rule "one model, one migration history" for product modules.
3. **Team members in MatCloud**: found by the exact sign-in name, or MatCloud keeps an e-mail per account (from MatIdentity) and finds them by it.
4. **Devices**: a ThixCloud list becomes a MatDo list on MatCloud through the app API, the general sync of `do` keeps only `libraries`
   (recommended); clients first, server second.
5. **Moving the data**: automatically at the first start, old items read only for 90 days (recommended), or by an administrator's button.
6. **Push, reminders and webhooks in MatCloud**: on, as in MatDo (recommended), or left out at first.
7. **Drive, Note and Contacts**: is MatDrive the core product of MatCloud's Drive, MatNote that of its Note module (with ThixNote as its
   desktop client), MatContactHub that of its Contacts (recommended: no, it is a directory for telephone systems)?
8. **Where a module without a Mat web app lives**: in its product's repository (recommended), in a repository of its own, or in MatCloud as
   the one exception.
9. **The feature stop** for `MatCloud.Apps.Do` from the yes to this concept (recommended), and for the Drive and the Note module once their core
   product is decided.

### Decided on 2026-12-12

The owner adopted every recommendation above: (1) a Razor class library plus an adapter, compiled in by version; (2) the product's own model in
its own schema with its own migration history; (4) devices through the product's app API, clients first; (5) the import automatic at the first
start, old items read only for 90 days; (6) push, reminders and webhooks on; (7) MatContactHub is not the core product of contacts; (8) a module
without a Mat web app lives in its product's repository; (9) the feature stop for `MatCloud.Apps.Do` holds from now.

Still open: (3) how a team member is found in MatCloud – the product asks its host (`IDoHost`), MatCloud answers by the exact sign-in name until
the owner decides on an e-mail from MatIdentity; (7) decided the same day: **MatDrive is the core product of the Drive module, MatNote that of the Note module** (with ThixNote as
MatNote's desktop client); the feature stop holds for `MatCloud.Apps.Drive` and `MatCloud.Apps.Note` too, and both follow MatDo's pattern.

The work runs in parallel: `MatCloud.Modules` 1.0 (step 1) in MatCloud, the MatDo pilot (steps 2–5) in MatDo, and the moves of Clip, Calendar
and Contacts into ThixClip, ThixCalendar and ThixOffice, which finish their MatCloud side once the contract package is published.
