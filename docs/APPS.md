# Which app supports what

A guide, not a spec. Read on **2026-12-06** from `origin/dev` of every repository (Matddns: `main`; the Thix apps: their checkout, the branch is named
where it is not main/dev). Update a row when its app moves. The contract is [PLATFORM.md](PLATFORM.md); how every app uses MatCloud, and how mail
and backups through it work, is [CLOUD.md](CLOUD.md); how a product with a web app ships its MatCloud module (MatDo as the pilot) is
[PRODUCT-MODULES.md](PRODUCT-MODULES.md).

**Current:** MatUi **0.14.0** · MatPlatform **2.9.0** (contract 2; `MatCloudConnection`, `MatDeviceSignIn`, `MatCloudBridge`) · MatCloud contract **1.30.0** (the app ids `matbill` and `matpaper` of the web apps on a server); before that **1.25.0** (ThixDesk's saved connections and groups, no MatRemote, on `feature/desk-step11` until merged; the app id `desk` **1.24.0** and mail for every app **1.23.0** are on `main`)

| Sign | Means |
| --- | --- |
| ✅ | supported |
| ⏳ | planned, or an old version |
| ❌ | not supported |
| – | does not apply |

## The features at a glance

| Feature | What it means | Where it is written down |
| --- | --- | --- |
| **Identity** | sign-in through MatIdentity (`identity.oidc`) | PLATFORM.md "Sign-in with MatIdentity" |
| **Mail** | how an app sends mail: **MatSMTP** (`mail.smtp`), **own** SMTP settings, **MatCloud** (CLOUD.md 2), **server** (through the Mat app of its library), or none | PLATFORM.md "Mail through MatSMTP", CLOUD.md 2–3 |
| **API** | the platform API under `/api`: **v2** = capabilities, bindings, Connections area; **v1** = definition, health, state, configure, actions | PLATFORM.md |
| **Store** | an entry in the catalog of MatOS/Mattiverse (`src/MatOS.Core/Catalog/apps`) | – |
| **Backup** | a backup the app makes itself (where to) | CLOUD.md 5 for backups to MatCloud |
| **Desktop API** | an API for a Thix app, and how it pairs (a code in the browser, no key to type) | the app's docs |
| **MatCloud** | what the app keeps or does in MatCloud: **sync** (the general sync), a **module**, the **Drive**, **mail**, **backup** | MatCloud docs/CONTRACT.md |

## Mat apps (web)

### Engines

| App | Identity | Mail | API | MatUi | Store | Backup | MatCloud |
| --- | --- | --- | --- | --- | --- | --- | --- |
| MatDock | ✅ | MatSMTP (backup results) | ✅ v2 2.6.0 | 0.13.1 | ✅ | ✅ FTP, SFTP, SMB, WebDAV, S3, local, download | ❌ |
| Matcad | ✅ | – | ✅ v2 2.6.0 | 0.13.1 | ✅ | ✅ download and restore | ❌ |
| Matddns (`main`) | ✅ | MatSMTP (notifications) | ✅ v2 2.6.0 | 0.13.1 | ✅ | settings export and import | ❌ |
| MatIdentity | provides it | MatSMTP (invite, verify, password reset) | ✅ v2 2.6.0 | 0.13.1 | ✅ | settings as JSON (no secrets) | ❌ |
| MatSMTP | ✅ | provides it | ✅ v2 2.6.0 | 0.13.1 | ✅ | ✅ encrypted, SMB, download | ❌ |
| MatOS (Mattiverse) | ✅ | MatSMTP or own | – (the broker) | 0.14.0 | – | ✅ backs up every app: plans, MatDock, FTP, SFTP, SMB, WebDAV, S3 | ❌ (MatCloud is in its catalog) |
| **MatCloud** | ✅ | ✅ **provides mail to every app** (through MatSMTP or own) | ✅ v2 2.4.0 | 0.13.0 | ✅ beta (consumes `mail.smtp` in the catalog) | ✅ **provides backups to every app** (contract 1.29.0, CLOUD.md 5) | – (it is the cloud) |

### Apps on the platform

| App | Identity | Mail | API | MatUi | Store | Backup | Desktop API | MatCloud |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| MatDesk | ✅ optional, plus accounts of its own (supporters register themselves on a public server) | MatSMTP (a link for a new password) | ✅ v2 2.6.0 | 0.15.0 | ✅ beta (catalog entry in MatOS, port 7093, image `ghcr.io/real-ttx/matdesk`) | ❌ | ✅ **Desk-API v1** (`/app/api/desk/*`, browser sign-in with PKCE, `kind: "matdesk"`), the same as Matgate's, for ThixDesk and QuickDesk; the viewer in the browser is Matgate's screen page. **Devices (feature `unattended`):** ThixDesk's "unattended access" makes a device of the signed-in account through the same API (token for the agent, the fixed PC id, list, remove; at most 25 per account, a setting; administrators see and remove every device, but connect only to the ones they made by hand); **permanent access from QuickDesk (feature `quickdesk-unattended`, a setting, on by default):** in a running session that the person at the PC allowed, the supporter offers it, the person decides in a dialog of their own, and only then a one-time permit installs the agent as a device of that supporter (program entry "Fernwartung durch …") | ❌ |
| MatBu | ✅ | MatSMTP (job mails) | ✅ v2 2.6.0 | 0.13.1 | ✅ | it is a backup app (SMB, volumes) | – | ❌ |
| MatDrive | ✅ | MatSMTP (shares) | ✅ v2 2.6.0 | 0.13.1 | ✅ | versions of files only | – | ❌ |
| MatHub | ✅ | MatSMTP (test mail) | ✅ v2 2.6.0 | 0.13.1 | ❌ | ❌ | – | ❌ |
| MatOffice | ✅ | MatSMTP (invites) | ✅ v2 2.6.0 | 0.13.1 | ✅ | ❌ | – | ❌ |
| MatShape | ✅ | MatSMTP (invites) | ✅ v2 2.6.0 | 0.13.1 | ✅ | ❌ | – | ❌ |
| MatBoard | ✅ | MatSMTP (invites) | ✅ v2 2.6.0 | 0.13.1 | ✅ | ❌ | – | ❌ |
| MatDo | ✅ | – (Web Push) | ✅ v2 2.6.0 | 0.13.1 | ✅ | ❌ | – | ❌ (its clients – MatDo desktop and MatDo for iPhone – keep their cloud list in MatCloud `do`; MatCloud shows that list in the browser, see below) |
| MatPaper | ✅ | **MatCloud** (documents by mail, to the tax advisor by default), MatSMTP when it is bound | ✅ v2 2.7.0 | 0.13.1 | ✅ | export and import tasks (SMB), backup tasks **to MatCloud** | ✅ `/api/v1`, code in the browser (`mp_…`), for ThixPaper | ✅ `matpaper` · 1.30.0: mail, backups (System › App connections) |
| MatPhoto | ✅ | MatSMTP (test mail) | ✅ v2 2.6.0 | 0.13.1 | ✅ | import only | ✅ `/api/apps/v1`, code in the browser (`mpa_…`), for ThixPhoto | ❌ |
| MatPixel | ✅ optional (the editor needs no account) | MatSMTP or own (links, a link for a new password) | ✅ v2 2.8.0, provides `image.edit` (MatPhoto) | 0.18.1 | ❌ | versions of every picture | ✅ `/api/apps/v1`, code in the browser (`mdk_…`), for MatPixel Desktop | ❌ (MatPixel Desktop: `pixel` · 1.45.0, Drive and settings) |
| MatRoom | ✅ | MatSMTP (shared projects) | ✅ v2 2.6.0 | 0.14.0 | ✅ beta | ❌ | – | ❌ |
| MatVote | ✅ | MatSMTP (invitations) | ✅ v2 2.6.0 | 0.13.1 | ✅ | CSV of votes | – | ❌ |
| MatGit | ✅ | MatSMTP (notifications) | ✅ v2 2.6.0 | 0.13.2 | ✅ | ❌ | – | ❌ |
| MatContactHub | ✅ | MatSMTP (test mail) | ✅ v2 2.6.0 | 0.13.1 | ✅ | vCard, CSV | – | ❌ |
| MatDown | ✅ | MatSMTP (download finished) | ✅ v2 2.6.0 | 0.13.1 | ✅ | ❌ | – | ❌ |
| MatGame | ✅ | – | ✅ v2 2.6.0 | 0.13.1 | ✅ | ❌ | ✅ `/api/matgame`, code in the browser, for the games | ❌ |
| MatAi | ✅ | MatSMTP (automation reports) | ✅ v2 2.6.0 | 0.13.1 | ✅ beta | ❌ | provides `ai.openai` | ❌ |
| MatSplit | ✅ | – (on purpose) | ✅ v2 2.6.0 | 0.13.1 | ✅ | ❌ | – | ❌ |
| MatMail | ✅ | – (a mail client itself) | ✅ v2 2.6.0 | 0.13.1 | ✅ | ✅ encrypted, SMB, download, restore | – | ❌ |
| MatFile | ✅ | – | ✅ v2 2.6.0 | ❌ own CSS | ✅ | ❌ | – | ❌ |
| MatPlay | ✅ | – | ✅ v2 2.6.0 | 0.13.1 | ✅ | ❌ | – | ❌ |
| MatTrakr | ✅ | – | ✅ v2 2.6.0 | 0.13.1 | ✅ | ✅ download, replace the database | – | ❌ |
| MatBiz (the rebuild, `next`, no release yet) | ✅ | MatSMTP, own SMTP or **MatCloud** (quotes, orders, invoices, reminders, invitations) | ✅ v2 2.7.0 (its `/api` also names `ai.openai`: ⏳, nothing uses it yet) | 0.20.0 (package) | ✅ preview | ✅ encrypted, SMB, download, **MatCloud** | ✅ `/api/apps/v1`, code in the browser (`mbz_…`), for MatBiz Desktop (⏳ no release yet) | ✅ `matbiz` · 1.42.0: mail, backups (Settings › Connections) |
| MatCMS (site + Cloud) | ✅ back office | MatCMS Cloud relay, then MatSMTP, then own | ✅ v2 2.4.0 | 0.11.0 | ✅ | ✅ to MatCMS Cloud, download, schedules | – | ❌ |
| MatDesign | ✅ | – | ✅ v2 2.5.0 | source | ✅ alpha | ❌ | – | ❌ |

### Not on the platform yet

| App | Identity | Mail | API | MatUi | Store | Backup | Desktop API | MatCloud |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| MatBill | ❌ | **own** SMTP (invoices with PDF, series, retries) or **MatCloud** ("Senden über": automatic, own, MatCloud) | ❌ (MatPlatform 2.7.0 copied for `MatCloudConnection` only) | 0.13.1 | ✅ alpha | ✅ encrypted, SMB, download, **MatCloud** | ✅ `/api/app/v1`, code in the browser (`mbk_…`), for ThixBill; `POST /documents/{id}/mail` sends through MatBill | ✅ `matbill` · 1.30.0, the first Mat app: mail, backups (Einstellungen › MatCloud) |
| MatTicket | ❌ | own SMTP (ticket mails) | ❌ | 0.13.1 | ✅ alpha | ❌ | – | ❌ |
| MatPhone | ❌ | own SMTP (voicemail) | ❌ | 0.13.1 | ✅ alpha | ✅ encrypted, SMB, download | – | ❌ |
| MatCan | ❌ | own SMTP (invitations) | ❌ | 0.13.1 | ✅ alpha | design export and import | – | ❌ |
| MatNote | ❌ | – | ❌ | 0.13.1 | ✅ alpha | ✅ archive, SMB, download | – | ❌ |
| Matmon | ❌ | own settings (reports, alerts) | ❌ | 0.11.0 | ✅ alpha | ✅ Matmon.Cloud, SMB, WebDAV, download | – | ❌ |

## Thix apps (desktop)

Every Thix app with a MatCloud id signs in **in the browser, with the hand-over of MatLauncher and with a password** (MatCloud CONTRACT.md "Sign-in"),
is built for **Windows and macOS** and is in **MatLauncher's catalog** (with its updates); the exceptions are in the row.

| App | MatCloud (id · contract) | What it keeps there | Backup | Server | Mail |
| --- | --- | --- | --- | --- | --- |
| ThixDesk | `desk` · 1.25.0 | sync: servers (no sign-in, no token), favourites (Desk-ID and name, no password), saved connections ("My computers": note, own name, default mode, group) and their groups; never a password or token | ❌ | ✅ Matgate and MatDesk (Desk-API v1) | ❌ |
| ThixBill (MatBill desktop) | `bill` · 1.29.0 | sync: libraries; a cloud library keeps its files (PDFs, receipts) | ✅ **to MatCloud** (CLOUD.md 5): the library as a ZIP, by hand or daily; restore into a new folder library | ✅ MatBill (code in the browser) | ✅ **MatCloud** (the pilot, CLOUD.md 2–3), else the mail program (`.eml`); not yet through MatBill (no mail route in its app API) or own SMTP |
| MatDo desktop (`ThixDo`) | `do` · 1.26.0 | sync: projects, labels, tasks, settings, libraries (no passwords, no tokens); **module** on MatCloud, live since 12.12.2026 (0.1.91): MatCloud shows the cloud list in the browser (`/Do`: Eingang, Heute, Demnächst, projects with sections, labels, Erledigt, MatDo's quick add) and writes the same items, merged per field; a project as a list, a board or a calendar like MatDo's views (MatCloud `dev` f20ee99, 12.12., not live yet); parser, records and rules are the package `MatDo.Domain` of MatDo in all three (DOMAIN-PACKAGES.md, dev 12.12.) | ❌ | ✅ MatDo (`/api/apps/v1`, sign-in in the browser) | ❌ |
| ThixPaper | `paper` · 1.21.0 | sync: libraries | sets up MatPaper's server backup | ✅ MatPaper (code in the browser) | ❌ |
| ThixPhoto | `photo` · 1.13.0 | sync: libraries, develop and export presets | ❌ | ✅ MatPhoto (code in the browser) | ❌ |
| ThixGate | `gate` · 1.8.0 | sync: folders, connections (no passwords) | ❌ | ✅ Matgate | ❌ |
| KommasKorrektus | `komma` · 1.12.0 | sync: projects, documents, versions, remarks, files | ❌ (in the web app) | ✅ its website (code in the browser) | ❌ (the web app sends) |
| ThixSync | `sync` · 1.7.0 | sync: jobs, connections; **the Drive as source or target** | ✅ **the one backup to MatCloud today** (Drive), also local, NAS, S3 | – | ❌ |
| ThixOffice: Write, Calc, Show | `write`, `calc`, `show` · 1.5.0 | **Drive**: open and save documents | a copy on save (local) | – | ❌ |
| ThixOffice: Contacts | `contacts` · 1.5.0 | **module** contacts | ❌ | – | `mailto:` |
| ThixOffice: Mail | `mail` · 1.5.0 | reads contacts and calendar (grants) | ❌ | – | ✅ own SMTP accounts (MailKit; it is a mail client) |
| ThixPdf (`feature/editable-elements`) | `pdf` · 1.9.0 | **Drive**: PDFs; sync: signatures, stamps | a copy on save (local) | – | ❌ |
| ThixClip (`feature/matcloud`) | `clip` · ⏳ 1.2.0 | **module** clip | ❌ | – | ❌ |
| ThixNote (`feature/matcloud`) | `note` · ⏳ 1.2.0 | sync (MatCloud shows the notes as a module) | ❌ | – | ❌ |
| ThixCalendar (`feature/matcloud`) | `calendar` · ⏳ 1.3.0 | **module** calendar, sync: accounts, settings | ❌ | – | ❌ |
| MatLauncher | `launcher` · 1.22.0 | sync: apps and settings; hands its sign-in to the apps; the store ticket | ❌ | the store on thixapps.de | ❌ |
| ThixFred | `fred` · ⏳ 1.1.0 | sync: settings, themes, searches, scripts | ❌ | – | ❌ (no hand-over yet) |
| ThixScribe | `scribe` · 1.10.0 | sync: projects, manuscript, world, timeline | ✅ timed project backups (local folder) | – | ❌ |
| ThixDock | `dock` · 1.11.0 | sync: connections, registries, templates, stacks | ❌ | – | ❌ |
| ThixFlash | `flash` · 1.14.0 | sync: profiles | ✅ images of sticks and cards (local folder) | – | ❌ |
| ThixCleaner | `clean` · 1.17.0 | sync: profiles, exclusions, cookies, summaries | ✅ before cleaning (local) | – | ❌ |
| ThixSense | `sense` · 1.18.0 | sync: alerts, logs, status of every computer | ❌ | – | ❌ |
| ThixBar | `bar` · 1.19.0 | sync: widgets, scripts, sources (no tokens) | ❌ | – | ❌ |
| ThixGlide | `glide` · 1.20.0 | sync: computers, arrangement, pairings | ❌ | – | ❌ |
| ThixSpace | `space` · 1.6.0 | sync: sources, analyses | ❌ | – | ❌ |
| ThixShot | ⏳ `shot` (not registered) · 1.4.1 | **Drive**: uploads to the folder "ThixShot" | ❌ | – | ❌ (browser sign-in only) |
| ThixTunnel | ⏳ `tunnel` registered, no code | – | export file (local) | – | ❌ |
| ThixData | ❌ no id | – | – | – | ❌ (in MatLauncher's catalog) |
| ThixInstall | ❌ | its own ThixInstall.Cloud | – | own cloud | ❌ (not in the catalog) |

## Open across the family

- **Mail through MatCloud** (CLOUD.md 2–3): built in MatCloud (contract 1.23.0). ThixBill (MatBill desktop) is the first app that uses it (12.12.2026); the other Thix apps that send documents follow.
- **Backups to MatCloud** (CLOUD.md 5): the general service for every app is built (contract **1.29.0**, `/api/v1/backups`, 12.12.2026); ThixBill is the first app that uses it, ThixSync still backs up through the Drive.
- **ThixDesk** (`desk`, contract 1.25.0; 1.24.0 registered the app id, 1.25.0 changes its description and names its collections `servers`, `favorites`, `computers`, `groups`, the cloud itself did not change): the registration is on MatCloud `main`; MatLauncher's catalog has it (`feature/thixdesk`); its repository is public and has releases (0.2.39 on 2026-12-08, with `release-channel/thixdesk-update.json` from its `desktop` workflow on main, which answers 200), and MatLauncher's `main` has its catalog entry, so the launcher can load it. Not checked here: the page of the store (thixapps.de) itself.
- **Mat apps in MatCloud** (CLOUD.md 4): MatBill and MatPaper (13.12.2026, MatPlatform 2.7.0 `MatCloudConnection`, contract 1.30.0). Next: MatDo, MatOffice, MatShape, MatBoard, MatRoom, MatHub, MatGit (backups); MatPhoto (backups of the library settings); ThixBill sending through MatBill's new mail route; encrypted backups in MatPaper.
- **Mat apps at home, reachable through MatCloud** ([BRIDGE.md](BRIDGE.md)): MatPlatform 2.9.0 `MatCloudBridge` is built; MatCloud's side and the first two apps, MatDrive and MatFile, are being built.
- **One style for the desktop APIs:** MatBill `/api/app/v1`, MatPhoto `/api/apps/v1` and MatPaper `/api/v1` differ in name, but all pair with a code in the browser
  that ends in a bearer key. A new one takes `MatDeviceSignIn` of MatPlatform (2.8.0, [PLATFORM.md](PLATFORM.md) "Devices": `/api/apps/v1/device/start`, `/device/poll`).
- **Old 2.2.x copies of MatPlatform:** Matcad, MatSMTP, MatShape, MatBoard, MatPaper.
- **Old MatCloud contract copies:** ThixFred 1.1, ThixClip and ThixNote 1.2, ThixCalendar 1.3, ThixShot 1.4.1. ThixShot's id `shot` is not registered.
