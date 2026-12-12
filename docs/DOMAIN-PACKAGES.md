# Domain packages: the logic of a product exists once

**Decided on 2026-12-12** (the owner: "Ja, gemeinsames Paket bauen! Das müssen wir bei allen MatCloud Addins machen"). This concept sits beside
[CLOUD.md](CLOUD.md) (what MatCloud offers every app) and [APPS.md](APPS.md) (which app does what). The pilot is MatDo; section 8 is the plan for the
other modules. The next step, where the product's web app ships MatCloud's whole module instead of only its logic, is
[PRODUCT-MODULES.md](PRODUCT-MODULES.md) (a concept, not yet decided).

## The rule in one paragraph

The **domain** of a product is its parser, its rules, its repetitions, its records and the item shapes it keeps in MatCloud's general sync. It exists
**once**, as a NuGet package `<Product>.Domain` in the repository that owns the product. The Mat server, the desktop app and the MatCloud module take
that package by version; nobody copies it. A port to another language (Swift for iOS, JavaScript in a page) cannot take a C# package, so it passes the
**shared fixtures** of the package instead. Those are JSON cases that the C# tests pass too.

## 1. What goes into a domain package, and what does not

| In the package | Not in the package |
| --- | --- |
| Parsers (MatDo's quick add), rules (check-off, reopen, merge per field), repetitions, calendars of dates | Files, folders, databases (EF, SQLite), HTTP endpoints |
| The records of a format and of the general sync, with their JSON contract | UI, view models, texts of pages (catalogs stay in the apps) |
| The few texts the domain itself writes (a repetition in words), German and English, with a language hook | Platform code (Windows, macOS), clocks (`now` comes in) |
| Clients of the outside services the product itself speaks (ThixCalendar's Graph, Google and ICS providers), with hooks for the user agent and the log | The app's own log, settings and token store (the app sets the hooks at its start) |

The package is **pure**: everything it needs comes in as arguments. It references only the .NET base library and the few libraries its logic needs
(ThixCalendar.Domain: Ical.Net), so the server, the desktop app and MatCloud can all take it. A hook the app sets once (a user agent, a log sink) is a
static property of the package, set at the app's start (MatCloud: in the module's `AddServices`, never a module initializer in a library: CA2255).

Contracts and toolkits are something else and keep their own ways: the MatCloud contract (`tools/contract-copy.js`), MatPlatform and MatDesktop
(copied from MatDesign). This concept is about the logic of products.

## 2. Distribution: NuGet on GitHub Packages

- **Feed:** `https://nuget.pkg.github.com/Real-TTX/index.json`. The repositories are public, but GitHub Packages still asks for a token.
- **Who publishes:** the workflow `domain.yml` in the owning repository. On every run it tests the package and checks the fixtures. A push to `dev` or
  `main` publishes a **version that is not yet published** (`dotnet nuget push` with the workflow's `GITHUB_TOKEN`, `packages: write`). It then tags the
  commit `<Product>.Domain/v<version>`.
- **Versions:** SemVer, set by hand as `<Version>` in the package's csproj. A published version never changes. If the package folder changed since the
  tag of its version, the workflow fails and asks for a new version. A patch is a fix, a minor adds something, a major breaks callers.
- **Consumers** pin one version, as a property in `Directory.Build.props` (`<MatDoDomainVersion>1.0.2</MatDoDomainVersion>`). They raise it in their own
  commit, with their own tests.
- **The owning repository** takes its own package as a **project reference**, never as a package. Its server and its tests always run against the code of
  the same commit.

## 3. Where the packages live

**In the repository of the product's main app**, not in a repository of their own:

- A Mat product: in the web app's repository (`MatDo/src/MatDo.Domain`). The server is web-first (NAMING.md), and the domain changes together with it.
- A Thix product without a web app: in the desktop app's repository (`ThixCalendar/src/ThixCalendar.Domain`).
- A family repository: in that repository (`ThixOffice/src/ThixContacts.Domain`).

A change of the domain and the server's use of it land in one commit, with one CI run. A repository per package would need a release before the owner
could even test a change.

## 3a. A source package when the domain works on the contract's records

Some rules work on a record of MatCloud's contract (`MatCloud.Contract.Contacts.ContactData`), and every app has its own copy of the contract
(`tools/contract-copy.js`). A package with an assembly would bring a second `ContactData`, which would be a different type. So such a domain is a
**source package**:

- It carries its `.cs` files as `contentFiles` (`BuildAction=Compile`, `IncludeBuildOutput=false`, `DevelopmentDependency`), and they compile
  into the project that takes it, against that project's copy of the contract. Consumers take it with `PrivateAssets="all"`.
- The owning repository compiles the same files as a link (`<Compile Include="..\ThixContacts.Domain\*.cs" Link="Domain\..." />`).
- The package's own project only checks and packs. It compiles the files with the owner's copy of the contract files they need, linked and never
  packed, under the trim and AOT analyzers. The analyzer warnings of the linked contract (its JSON helpers) are left out, so a test reads the rules for
  reflection instead.
- Versions, the workflow, the tag and the fixtures work as for any package.
- The first one is `ThixContacts.Domain`. Moving the contract's records into the domain packages would be a change of the contract and is not part of
  this concept.

## 4. Names

- **`<Product>.Domain`**, after the product's name in Matthix.Apps `docs/NAMING.md`: `MatDo.Domain`, `ThixCalendar.Domain`, `ThixNote.Domain`.
- The namespaces are `<Product>.Domain.*`, split by topic (`MatDo.Domain.Parsing`, `.Records`, `.Texts`).
- **Not `.Core`.** In every desktop app, `.Core` is already the project without UI (`MatDo.Core` in MatDoDesktop, `ThixCalendar.Core`). A package of the
  same name would clash with it.
- The Swift product of the fixtures is `<Product>Fixtures` (`MatDoFixtures`).

## 5. Builds: CI, computers, Docker, the Mac

- **`nuget.config`** in every consuming repository: nuget.org for `*`, the source `matthix` (GitHub Packages) only for the domain packages
  (`packageSourceMapping`). The credentials are `Real-TTX` plus `%NUGET_AUTH_TOKEN%`.
- **CI:** the workflow sets `NUGET_AUTH_TOKEN: ${{ secrets.GITHUB_TOKEN }}` and `permissions: packages: read`. A public package of the same owner can be
  read with any repository's token. A Docker build gets the token as a **build secret** (`nuget_auth_token`, `RUN --mount=type=secret`), so it never
  lands in a layer of the image.
- **A computer (the PC, the Mac mini) does this once:** create a token with `read:packages`, then set it as `NUGET_AUTH_TOKEN` in the user's
  environment:

  ```
  gh auth refresh -h github.com -s read:packages
  gh auth token
  ```

  After that, `dotnet restore` works as usual. A package already in the local NuGet cache (`~/.nuget/packages`) builds without the token, offline too.
- **The Mac builds** of the desktop apps (`dotnet publish -r osx-*`, the macOS CI job or `ssh mac-mini`) restore the same way. Nothing is copied to the
  Mac by hand.

## 6. Trimming: no reflection in a domain package

The Avalonia apps publish trimmed (`PublishTrimmed`, `TrimMode=partial`: every assembly that says it is trimmable gets trimmed). A domain package is
trimmable and has to stay correct when trimmed:

- `IsTrimmable`, `IsAotCompatible` and `TreatWarningsAsErrors` are set in its csproj, so the trim and AOT analyzers break the build at the first
  reflection.
- JSON only through a **source-generated** `JsonSerializerContext` (`RecordJsonContext`, `RecordFormat.Options`). An app that keeps its own options puts
  the context first: `JsonTypeInfoResolver.Combine(RecordJsonContext.Default, new DefaultJsonTypeInfoResolver())`.
- Records have **settable** properties (`{ get; set; }`), never `init`. The source generator sets a missing init-only property to `null` instead of
  keeping its default, and it cannot fill `[JsonExtensionData]` through `init`. MatDo.Domain 1.0.1 and 1.0.2 fixed exactly this.
- A test in the package compares the generated JSON with the reflection-based JSON the apps wrote before. It covers the output, the defaults, unknown
  fields and the resolver chain.
- Regular expressions are fine. `Enum.ToString` is fine. `Type.GetType`, `Activator`, `MakeGenericMethod` and anything else the analyzers flag are not.

## 7. Ports in other languages: shared fixtures

The Swift ports of the iOS apps, and a JavaScript port in a page, cannot take a C# package. They stay ports, held true by the **fixtures**:

- **Where they live:** `src/<Product>.Domain/Fixtures/*.json`, written by the package's own tests (`<PRODUCT>_WRITE_FIXTURES=1 dotnet test --filter
  Fixture`). In a normal run, every answer of the package must equal the file. A changed answer is a changed behaviour: review the diff, then raise the
  version.
- **What a case holds:** the input (the text, the context of a person, a rule and a day) and the whole expected answer (every field, the positions of the
  marks in UTF-16 units, dates `yyyy-MM-dd`, times `HH:mm`).
- **Swift:** the owning repository has a `Package.swift` with the product `<Product>Fixtures`. It holds only the fixtures as resources, plus
  `MatDoFixtures.data("quickadd")`. The iOS app's unit tests take it **by the commit of a version's tag** (XcodeGen `revision:`) and run every case
  against the port (`DomainFixtureTests.swift`). Raising the domain version in the app means raising that commit.
- **JavaScript** (a page that does what the package does, such as the encryption of a protected note): the package packs its fixtures under
  `fixtures/`; the consumer copies them from the restored package into its test output (`$(NuGetPackageRoot)<id>/<version>/fixtures/*.json`) and a test
  runs the page's pure core (a file without DOM, e.g. `note-crypt-core.js`) in Node against them. In CI Node is required.
- What a port cannot get from the fixtures (UI texts in the app's own catalog) it keeps, but every rule it has must appear in the fixtures.

## 8. Inventory (2026-12-12) and plan

MatCloud carries six modules (`MatCloud/src/Apps/*`). Here is what each one shares with which app, and how:

| Module | Counterparts | Shared logic today | How it is shared today | Package | State |
| --- | --- | --- | --- | --- | --- |
| **Do** | MatDo (web), MatDo Desktop (MatDoDesktop), MatDo iOS (MatDoMobile) | quick add parser, repetitions, dates and texts, records of the format, `TaskRules` | MatDo's original; a C# copy in the desktop app; a copy of that copy in MatCloud (`tools/thixdo-copy.js`, `thixdo.version`); a Swift port | **`MatDo.Domain`** (MatDo) | **done on dev (pilot)**: server, desktop and MatCloud take the package, the copies and the copy tool are gone; iOS passes the fixtures |
| **Calendar** | ThixCalendar | the event models and the providers (Google, Microsoft Graph, ICS, OAuth) | a copy in MatCloud (`ThixCalendar/tools/providers-copy.js`, `thixcalendar.version`) plus stand-ins | **`ThixCalendar.Domain`** (ThixCalendar) | **done on dev (12.12.)**: 1.0.0 published; ThixCalendar takes it as a project, MatCloud as the package; `providers-copy.js`, the copy and the stand-ins are gone. No port, so no fixtures (the provider tests moved into the package). Open: ThixCalendar's `CloudItems` keeps records of its own for the items the contract also describes (`AccountData` = `CalendarAccountItem` …) |
| **Contacts** | ThixContacts (ThixOffice) | normalize, validate, duplicates and merge, vCard 2.1/3.0/4.0, CSV | two C# implementations, identical but for the names (MatCloud `ContactRules`/…, ThixOffice.Pim `PersonRules`/…), and the fixtures twice | **`ThixContacts.Domain`** (ThixOffice), a **source package** (section 3a) | **done on dev (12.12.)**: 1.0.0 published; ThixOffice.Pim compiles the files as a link, MatCloud takes the package; MatCloud's implementation, its unit tests and its copy of the fixtures are gone; the names are `Contact*` |
| **Note** | ThixNote | the note item of the general sync (`path`, `content`/`bytes`, `unprotected`), the encryption of a protected note (`QNSEC1`) | `NoteData` defined twice (ThixNote `NoteSync`, MatCloud `NoteService`), the encryption in C# (ThixNote) and as a JavaScript port (MatCloud `note-crypt.js`) | **`ThixNote.Domain`** (ThixNote) | **done on dev (12.12.)**: 1.0.0 published (`NoteEncryption`, `EncryptionKey`, the exceptions, `NoteData`, `NoteItems` with source-generated JSON and the hash; fixtures `encryption.json`, packed under `fixtures/`). ThixNote takes it as a project, MatCloud as the package; MatCloud's browser code is split into `note-crypt-core.js` (no page), which `NoteCryptFixtureTests` runs in Node against the package's fixtures |
| **Clip** | ThixClip | only the API (`ClipContract`) | the MatCloud contract | none (contract) | nothing to do |
| **Drive** | ThixDrive, ThixWrite/Calc/Show, ThixSync, ThixPdf | only the API (`DriveContract`) | the MatCloud contract | none (contract) | nothing to do |

The same pattern applies outside MatCloud, for products with a Mat server and a desktop app that each have their own logic. These are not MatCloud
modules, but they take part in the same family rule:

| Product | Shared logic | How it is shared today | Package |
| --- | --- | --- | --- |
| MatDo | `ProjectCalendar` (a project's month or week, the later dates of a repeating task) | four copies: MatDo `Services/ProjectCalendar.cs`, MatDoDesktop `Business/ProjectCalendar.cs`, MatCloud `DoCalendar`, iOS `ProjectCalendar.swift` | **done on dev (12.12.)**: `MatDo.Domain` 1.1.0 (`MatDo.Domain.Calendar`: `ProjectCalendar.Days<T>` with a row's fields, `CalendarTask`, `CalendarDay<T>`/`CalendarItem<T>`); MatDo, MatDoDesktop and MatCloud take it (the copies are gone), iOS passes `calendar.json` |
| MatDo | `TaskRules` (check-off, reopen, the merge per field) | the package's rules, MatDo's server (`TaskService`, EF), iOS `ListData`/`Merge`: not checked against each other, and they had drifted (the package moved a deadline without a date and took back a check-off of a task moved since; iOS kept a newer list against an empty one as changed and let the newer side win an entry this device edited) | **done on dev (12.12.)**: `MatDo.Domain` 1.2.0 checks off and reopens as MatDo's server and merges entry by entry; `taskrules.json` (complete, reopen, merge), iOS passes it (its merge now follows the package); MatDoDesktop and MatCloud take 1.2.0 |
| MatBill | invoice arithmetic (`InvoiceMath`: the tax once per rate), `Amount`, `Recurrence`, `NumberPattern` | a byte-identical copy of MatBill.Core's `Billing/` in MatBillDesktop (`NumberPattern` with German sentences instead of text keys) | **done on dev (12.12.)**: **`MatBill.Domain`** 1.0.0 (MatBill), MatBillDesktop takes it, its copy is gone; `NumberPattern.Texts`/`Describe` = MatBill's catalog. Next candidates: `InvoicePdf` and `EInvoice` (ports, 72–79 % the same) once both work on one invoice record instead of EF entities / desktop models |
| MatPhoto | develop engine and settings, XMP (`thixphoto:`), inbox rules, metadata, faces, image model, album names, geo places | ports, about 2,800 lines twice (60–90 % the same): web on Magick.NET and EF enums, desktop on SkiaSharp | worth a package, but first a refactoring: own enums instead of EF ones, the pixel code behind a small interface (or plain buffers). **Found on the way:** MatPhotoDesktop dev writes the XMP namespace `https://matphoto.de/ns/1.0/`, the server and older sidecars `https://thixphoto.de/ns/1.0/` – the two no longer read each other's `thixphoto:` fields (NAMING.md: XMP stays `thixphoto:`); a separate fix |
| MatPaper | `.matpaper.json`, the filing path template, suggestions | three implementations of one file format (web POCO with EF, desktop JsonNode, iOS Swift), suggestions in different code | **no code package**: the sides share a format, not code. At most a small format package (sidecar record and serializer, path template) – iOS could not take it, so fixtures for the format would be the useful part. Field drift: the web writes `sellerVatId`, `sellerIban`, `buyerName`, `buyerReference` the desktop does not know (it keeps them) |

**Order:** Calendar, Contacts, Note, MatDo 1.1 (`ProjectCalendar`), MatBill and MatDo 1.2 (`TaskRules` fixtures) are done (12.12.). Open, each a
decision of its own: MatPhoto (refactoring first), MatBill 1.1 (`InvoicePdf`, `EInvoice`), a format package for MatPaper. Each one follows the same steps:

1. Create the package from the original (`git mv`, no rewrite).
2. Add the tests and fixtures.
3. Add `domain.yml`.
4. Publish 1.0.0.
5. Switch every consumer and delete its copy, copy tool and stand-ins.
6. Point any port at the fixtures.

`main` and the live rollout stay the owner's decision.

A domain package ends the copies of the logic; it does not end a second web client. MatCloud's module `do` still repeats MatDo's
pages and business layer (and has no teams). How MatDo itself delivers the module is [PRODUCT-MODULES.md](PRODUCT-MODULES.md).

## 9. The pilot: MatDo.Domain

- `MatDo/src/MatDo.Domain` holds:
  - `Parsing`: `QuickAddParser`, `Recurrence`, `KeywordKind`
  - `Texts`: `Dates`, `Text`, `Languages` with `Resolver`, so MatDo's server answers in the language of the request
  - `Records`: `TaskItem`, `TaskProject`, `TaskLabel`, `ListSettings`, `Palette`, `RecordFormat`, `TaskRules`
  - `Calendar` (1.1): `ProjectCalendar`
  - `Fixtures`: `quickadd.json` (124 cases), `recurrence.json` (next date, first date, valid rules, read back, described in German and English, the
    parts of a month), `calendar.json` (1.1) and `taskrules.json` (1.2: check-off, reopen, merge)
- The original files were moved, so their history stays in MatDo. The C# copy left MatDoDesktop, and the copy of that copy left MatCloud.
- Published: 1.0.0, then 1.0.1 and 1.0.2, the two trimming lessons of section 6; 1.1.0 (`ProjectCalendar`), 1.2.0 (`TaskRules` as the server,
  `taskrules.json`).
- Taken by:
  - MatDo: as a project. `Dates` comes through a global alias, `KeywordKind` moved out of `MatDo.Data`.
  - MatDoDesktop: `MatDoDomainVersion` in `Directory.Build.props`, global usings, `LibraryFiles.Options` with the generated contracts first.
  - MatCloud: the module `do`, through `MatDoDomainVersion`.
  - MatDo iOS: the fixtures through `MatDoFixtures`, by the commit of `MatDo.Domain/v1.2.0` (quick add, repetitions, calendar, `ListData`/`Merge`).
- Still open:
  - MatDo's API for apps keeps its own bodies (`AppRecords`, which write nulls on purpose).
  - MatDo's server keeps its EF-based check-off (`TaskService`, with the rotation of the Putzplan). `TaskRules` follows it since 1.2.0, and
    `taskrules.json` holds its answers; a change of the server's rules goes into `TaskRules` and the fixtures too (MatDo CLAUDE.md).
