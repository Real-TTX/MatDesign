# MatPlatform

The platform contract of the Mat apps ([docs/PLATFORM.md](../../docs/PLATFORM.md)) for .NET apps, as one package: the types of the **MatApiDefinition**, a
builder for it, the endpoints (`/api`, `/api/health`, `/api/state[/{key}]`, `GET`/`PUT /api/configure`, `POST /api/actions/{id}`), the check of `X-Api-Key` and of
MatIdentity's tokens, the checks of the settings, a validator of a definition for the app's tests and the sign-in through MatIdentity (OpenID Connect).
An app only **describes** itself and **supplies its values**.

Version **2.9.0** (`MatPlatformVersion` in `MatPlatform.csproj`, the same as `MatPlatformInfo.Version`; semantic versioning: a change an app has to react to is a major).
The first app on it is MatSplit (`src/MatSplit.Web/Platform/SplitPlatform.cs` there is the example to read).

## How an app gets it: a copy (CODE-03)

Like MatUi, an app **copies** the package; nothing is loaded from elsewhere and there is no NuGet package.

```
node tools/matplatform-copy.js <folder of the app's web project>      # or: ./tools/matplatform-copy.ps1 -Target <folder>
```

It writes every `.cs` file of `src/MatPlatform` to `<folder>/MatPlatform/` with the first line `// MatPlatform 2.9.0 – a copy from MatDesign, do not edit here`, and
`matplatform.version` (the version, then the SHA-256 of each file as copied, with LF line ends). Copying again updates the files and removes the ones the package no longer has.
**Never change the copy in the app**: change `src/MatPlatform` here (with a test in `tests/MatPlatform.Tests`), raise the version and copy it to the apps.

The app's project needs (the tool says so when they are missing; the files rely on `ImplicitUsings` like every Mat app):

```xml
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.13" />
<PackageReference Include="Microsoft.AspNetCore.Authentication.OpenIdConnect" Version="10.0.13" />
<!-- Microsoft.IdentityModel.Tokens brings Microsoft.Bcl.Cryptography 10.0.2 (GHSA-jhxf-6qff-p2jg): pin the patched release. -->
<PackageReference Include="Microsoft.Bcl.Cryptography" Version="10.0.16" />
```

## The public API (namespace `MatPlatform`)

```csharp
// Program.cs
MatPlatformSettings builder.AddMatPlatform<TApp>(Action<MatPlatformBuilder> describe, Action<MatPlatformOptions>? configure = null) // TApp: the value interfaces it implements
MatPlatformSettings builder.AddMatPlatform(Action<MatPlatformBuilder> describe, Action<MatPlatformOptions>? configure = null)
IServiceCollection  services.AddMatPlatformValues<TApp>()
AuthenticationBuilder authentication.AddMatIdentitySignIn<TUsers>(MatPlatformSettings settings, Action<MatIdentitySignInOptions>? configure = null) // TUsers : IMatIdentityUsers
RouteGroupBuilder   app.MapMatPlatform()      // returns the protected group /api, for the app's own /api/provides/...; with MatIdentity on also POST /signout-backchannel
IEndpointConventionBuilder? app.MapMatIdentityBackchannelLogout() // what MapMatPlatform calls (once; null when MatIdentity is off or it is mapped already)
IServiceCollection  services.AddMatFrameAncestors() // 1.5.0: what AddMatPlatform registers (MAT_FRAME_ANCESTORS); for an app without AddMatPlatform

// 2.0.0, contract 2: capabilities, bindings, the Connections area, contributions (docs/PLATFORM.md)
o.Provides(capability, version = 1, label = null)                     // what the app gives other apps
o.Consumes(capability, version = 1, optional = false, label = null, parameters = null) // what it uses ("Opens office files with")
o.Launcher(id, label, icon, url, audience = null, badge = null, accent = null)        // an icon on the home screen of a shell
o.Widget(new MatWidget(id, label, kind, size) { Items, Icon, Url, Refresh, Audience }) // stat | meter | tiles | list
o.QuickAction(launcher, label, icon, url = null, action = null)                    // the menu of a launcher
options.DataDirectory = "/data";                                       // where the bindings are kept (matplatform/bindings.json)
options.ConnectionsAccess = http => Task.FromResult(http.User.IsInRole("Admin")); // who may use the Connections area
MatBindings          await bindings.GetAsync("office.edit") -> MatBinding { IsBound, Source, Url, InternalUrl, ServerUrl, Key, [key] }; IsFixed(capability); SaveByHandAsync; ClearByHandAsync
IMatBindingHandler   Capability, ListAsync, BindAsync(MatBindRequest) -> MatBindResult, UnbindAsync  // only when a binding is more than a key
MatBindingRefusedException(key, message, conflict) // 2.2.0: thrown by BindAsync: 400 (409 with conflict) for a broker, the message in the Connections area
options.UiLanguage = _ => "de";                       // 2.2.0: the language of the Connections area for an app in one language (null: culture, then Accept-Language)
MatKeyBindingHandler the generic one (a key per consumer, its hash in the data folder); MatBindingAccess.Require(capability) guards /api/provides/{capability}/...
IMatPlatformWidgets  GetWidgetAsync(id, call) -> the rows of a list widget (GET /api/widgets/{id})
<mat-connections />  the Connections area (a tag helper; the forms post to /api/connections/form)
MatCapabilities      Of(capability) -> MatCapabilitySpec (values, variables, labels, ByHand); PrefixOf("office.edit") == "MAT_OFFICE_EDIT"
MatPlatformSettings  AppPublicUrl (MAT_PUBLIC_URL), AppInternalUrl (MAT_INTERNAL_URL)

// 2.4.0: the people: permissions and quotas per person, given out by MatIdentity (docs/PLATFORM.md "People, permissions and quotas")
o.Permission(key, label, hint = null, params roles)                    // a right on top of a role; roles: the roles that have it without anyone giving it
o.Quota(key, label, unit, period = null, min = 0, max = null, hint = null) // a number per person: unit bytes|count|tokens|minutes|requests, period day|month
o.Launcher(..., roles = null); new MatWidget(...) { Roles }             // shown only to people with one of these roles of the app (on top of audience)
MatIdentityPerson.Permissions, .Quotas                                  // the claims entitlements and mat_quotas (null / empty without a role: the app decides)

// 2.5.0: the menus of a page in a shell's bar (docs/PLATFORM.md "The menus of the window in front")
<template data-app-menu>{...}</template>                               // MatAppMenuTagHelper adds data-app-shell = the origins of MAT_FRAME_ANCESTORS
MatAccess            await access.HasAsync(subject, "share-public", fallback) // MatIdentity's answer when it decides the roles, else the app's own rule
                     await access.LimitAsync(subject, "storage", ownLimit)   // MatIdentity's value (null: no limit) when it set one, else ownLimit
                     IsFixedAsync(subject, key), IsDecidedAsync(subject), GetAsync(subject) -> MatPersonAccess, ForgetAsync(subject), MatAccess.Describe(language)
IMatPlatformQuotas   GetUsageAsync(subject, call) -> per quota MatQuotaUsage(Used, Limit = the app's own); null: the person is unknown (GET /api/quotas/{subject}, key or machine only)
MatPeople            (consumes people.scim) FindAsync(subject), FindByUserNameAsync, FindByEmailAsync, ListAsync, GroupsAsync -> MatPerson { Role, Permissions, Quotas, Groups }
MatAccessClaims      PermissionsOf(principal), QuotasOf(principal), IsKey(key); MatApiAccess.IsMachine(http)

// What the app implements (each optional; one class may implement all four)
interface IMatPlatformState         { Task<IReadOnlyDictionary<string, MatStateValue>> GetStateAsync(MatPlatformCall call, CancellationToken ct); }
interface IMatPlatformConfiguration { Task<IReadOnlyDictionary<string, object?>> GetConfigurationAsync(MatPlatformCall call, CancellationToken ct);
                                      Task<IReadOnlyDictionary<string, string>> ConfigureAsync(IReadOnlyDictionary<string, JsonElement> values, MatPlatformCall call, CancellationToken ct); }
interface IMatPlatformActions       { Task<MatActionResult?> RunActionAsync(string id, MatPlatformCall call, CancellationToken ct); }
interface IMatPlatformHealth        { Task<IReadOnlyList<MatHealthCheck>> CheckHealthAsync(MatPlatformCall call, CancellationToken ct); }
interface IMatIdentityUsers         { Task<MatIdentitySignInResult> SignInAsync(MatIdentityPerson person, HttpContext http, CancellationToken ct); }
interface IMatIdentitySessions      { Task EndSessionsAsync(string? subject, string? sessionId, CancellationToken ct); } // 1.4.0, optional: the back-channel logout
interface IMatIdentityAccountLinks  { Task<MatIdentitySignInResult> LinkVerifiedAsync(string account, MatIdentityPerson person, HttpContext http, CancellationToken ct); } // 2.6.0, optional: link by a confirmed address

record MatPlatformCall(HttpContext Http, string Language, string Caller) { string T(string de, string en); }
record MatIdentityPerson(string Subject, string? Email, string? Name, string? PreferredUserName, string? Role, string? IdToken, ClaimsPrincipal Principal)
    { string? SessionId { init; }; bool EmailVerified { init; } }  // 1.4.0: the claim sid of the ID token; 2.6.0: the claim email_verified
record MatIdentitySignInResult(bool Succeeded, string? Error) { string? LinkAccount; static Success(); static Refused(string error); static LinkRequired(string account); }
record MatIdentityPendingLink(string Subject, string? Email, string? Name, string? PreferredUserName, string? Role, string? IdToken, string Account)
    { string? SessionId { init; }; static Store(HttpContext, MatIdentityPerson, string account); static Peek(HttpContext); static Take(HttpContext); static TakeFor(HttpContext, string account); static Clear(HttpContext);
      CookieName, Purpose, Lifetime (10 minutes) }
record MatIdentityLogoutToken(string? Subject, string? SessionId)
    { EventType, TokenType ("logout+jwt"), ClockSkew (1 minute);
      static Task<MatIdentityLogoutTokenCheck> ValidateAsync(string? token, OpenIdConnectOptions oidc, string clientId, TimeSpan maxAge, MatIdentityLogoutReplayCache replay, DateTimeOffset now, CancellationToken ct) }
record MatIdentityLogoutTokenCheck(MatIdentityLogoutToken? Token, string? Error) { bool IsValid; }
class MatIdentityLogoutReplayCache { bool TryRemember(string id, DateTimeOffset until, DateTimeOffset now); int Count; } // a singleton AddMatIdentitySignIn registers

// The description (called at startup and for each GET /api with the caller's language)
MatPlatformBuilder: Language, T(de, en), App(id, name, description, version, icon?, accent?, home = "/"),
    Page(id, label, icon, params MatSection[]), Tile(MatStateItem) / Tile(key, label, widget = "number", icon?, unit?),
    Field(MatField) / Field(key, label, type = "text", required = false, hint?), Action(MatAction), LinkAction(id, label, icon, url),
    PostAction(id, label, icon, confirm?, danger = false), Role(key, label), Provides(capability, version = 1), Consumes(capability, version = 1, optional = false),
    static Build(describe, language = "de", auth?) -> MatApiDefinition
MatSection.Tiles(keys...), MatSection.Form(label?, keys...), MatSection.Actions(ids...), MatSection.Link(label, url); MatField.When((key, value)...) for showIf
MatPlatformOptions: DefaultLanguage = "de", CheckValues = true, AnonymousPermitPerMinute = 120, LanguageOf(http)
MatIdentitySignInOptions: CookieScheme, LoginPath = "/Account/Login", SignedOutRedirect (?signedOut=1), FailedRedirect (?local=1&ssoError=1), LinkRedirect (?local=1&link=1), UnverifiedRedirect (?local=1&ssoError=1&unverified=1, 2.6.0), AccessDeniedPath = "/AccessDenied", RoleClaim = "role", Scopes, TrustForwardedProto = true,
    BackchannelLogoutPath = "/signout-backchannel", LogoutTokenMaxAge = 5 minutes
MatIdentitySignIn.BackchannelLogoutPath ("/signout-backchannel")
MatForwardedProto.Apply(HttpContext), MatForwardedProto.IsHttps(header): the scheme from X-Forwarded-Proto (registered by AddMatIdentitySignIn, see below)
MatFrameAncestors (1.5.0): Variable ("MAT_FRAME_ANCESTORS"), From(configuration), Parse(value) -> the origins, Apply(policy, origins) -> the policy with frame-ancestors, ApplyTo(headers, origins)
MatIdentitySignIn.Scheme ("MatIdentity"), MatIdentitySignIn.SignOutAtIdentity(HttpContext http, string idToken) -> SignOutResult
MatIdentitySignIn.CompleteSignInAsync(HttpContext http, MatIdentityPerson person, string? returnUrl) -> where the browser goes (what /signin-oidc does; for the apps' tests)
MatIdentitySignIn.PersonFrom(ClaimsPrincipal principal, string? idToken, string roleClaim = "role") -> MatIdentityPerson (2.6.0: what the callback reads from the claims)
MatApiAccess (X-Api-Key in constant time, or a bearer token of MatIdentity for the audience = client id), MatApiAccess.BearerScheme, MatApiAccess.CallerOf(http)
MatPlatformSettings.From(configuration, appId): MAT_API_KEY, MATIDENTITY_AUTHORITY, MATIDENTITY_CLIENT_ID (default: the app id), MATIDENTITY_CLIENT_SECRET, MATIDENTITY_INTERNAL_URL
MatSmtpSettings.From(configuration): MATSMTP_HOST, MATSMTP_PORT (default 2025), MATSMTP_USERNAME, MATSMTP_PASSWORD, MATSMTP_FROM, MATSMTP_TLS (none|starttls|tls)
    IsConfigured (the host is set), HasCredentials, Host, Port, Username, Password, FromAddress, Tls (MatSmtpTls.None|StartTls|Tls), UseStartTls, UseTls, TlsName,
    Describe(language) -> the sentence for the fixed state (null when off), Fix(MatField, language) -> the field with fixed: true and that sentence as its hint (unchanged when off)
MatField.Fixed: set from outside the app; a consumer shows it without editing, PUT /api/configure refuses a change (MatValueChecker)
MatPlatformValidator.Validate(MatApiDefinition | string json, IEnumerable<string>? icons) -> problems; MatPlatformValidator.ReadSprite(path)
MatValueChecker.Check(definition, changes, current, language) -> errors per key
MatApiDefinition.Json: the serializer options of the contract (camelCase, nulls left out but a state value, letters such as ü not escaped)
```

What the endpoints do for the app: `/api` and `/api/health` are anonymous and rate limited (per address); `auth` and `endpoints` of the definition are filled in; `/api` has an `ETag`
and answers `304`; the health status is the worst check (`503` for `down`, a check that throws is `down`); the rest answers `401` without the key or a token; a field of the type
`secret` is always sent as `{"isSet": bool}`, whatever the app returns; `PUT /api/configure` checks the values against the definition (`CheckValues`), saves nothing when one is
wrong, and answers the values; an action that is not a `post` action of the definition is `404` without asking the app; texts follow `Accept-Language` (`de`, `en`).

**Behind a TLS proxy** (Matcad, whose address in Docker is not fixed): when MatIdentity is on, `AddMatIdentitySignIn` registers an `IStartupFilter` that puts a tiny middleware
at the very start of the pipeline: when the first value of `X-Forwarded-Proto` is `https` (any case), `Request.Scheme` becomes `https` (and `IsHttps` follows); any other value
changes nothing. Without it the app sees `http`, the `redirect_uri` is `http://.../signin-oidc` and the correlation and nonce cookies (`SameSite=None`) are not `Secure`, so the
browser drops them and the sign-in fails. **Only the scheme**: `RemoteIpAddress` (`X-Forwarded-For`, which guards the rate limits) and `Host` stay the app's own
ForwardedHeaders policy, and that policy, before or after it, comes to the same scheme. `X-Forwarded-Prefix` is not read: Matcad serves every app at the root of its own
address. `MatIdentitySignInOptions.TrustForwardedProto = false` turns it off.

## The menus of a page in a shell: `data-app-shell` (2.5.0)

A page that MatOS shows in a window may put its menus into MatOS's status bar (docs/PLATFORM.md "The menus of the window in front"): `<template data-app-menu>` with the
JSON of the menus, and matui.js answers the shell's hello. A page answers only its own origin and the shells named in `data-app-shell`. **`MatAppMenuTagHelper` writes that
attribute** on every `<template data-app-menu>` of the app: the origins of `MAT_FRAME_ANCESTORS` (`MatFrameAncestors.From`, the same list that may frame the app), so the menus
reach MatOS without the app knowing its address. Nothing changes without origins, and a `data-app-shell` the page wrote itself stays. Like `<mat-connections />` it needs
`@addTagHelper *, <the app's assembly>` in `_ViewImports.cshtml`.

## People, permissions and quotas (2.4.0)

MatIdentity decides who may use an app, with which role, which **permissions** (rights on top of the role) and which **quotas** (numbers per person). The app says what can be given
(`o.Permission`, `o.Quota` next to `o.Role`); MatIdentity sends the person's values for this app at every sign-in in the claims `role`, `entitlements` and `mat_quotas`.

- `MatIdentityPerson.Permissions` and `.Quotas` carry them to the app's `IMatIdentityUsers`. Without a `role` MatIdentity decides nothing here (it is off, or the app manages its
  roles): `Permissions` is null and `Quotas` empty, and the app follows its own rules as before.
- **`MatAccess`** keeps the last values of every person (`<DataDirectory>/matplatform/people.json`, in memory without a data folder), written before the app's `SignInAsync` runs. The
  app asks it, also about a person who is not the one making the request: `HasAsync(subject, permission, fallback)`, `LimitAsync(subject, quota, ownLimit)`. The fallback and the
  own limit are the app's own rule, so the same code works with and without MatIdentity. On its own page of a person the app shows a value MatIdentity set as fixed (`IsFixedAsync`,
  `MatAccess.Describe(language)`).
- **A change** of a person's access, role, permissions or quotas makes MatIdentity send a back-channel logout for that person to the app (`IMatIdentitySessions`): the next request
  signs them in again, without a password, with the new values. An app without `IMatIdentitySessions` gets them at the next sign-in.
- **`GET /api/quotas/{subject}`** answers what a person uses (`IMatPlatformQuotas`: the app's count and its own limit; MatPlatform puts MatIdentity's value over the limit and marks
  it `fixed`). Only the key or a machine's token may call it (`MatApiAccess.IsMachine`: the subject of the token is its client id), never a person's token: `403`.
- **`MatPeople`** reads the people before they sign in (to share with a colleague, to assign a task) through MatIdentity's SCIM endpoint and the binding `people.scim`
  (`o.Consumes("people.scim", optional: true, label: ...)`; a key capability, so no other code). Without the binding every answer is empty.

## Capabilities, bindings and the Connections area (2.0.0)

An app says what it provides and consumes (`o.Provides`, `o.Consumes`). A broker (Mattiverse) binds every consumer to a provider of the same capability through
`PUT /api/bindings/{capability}/{consumer}` and hands the answer to the consumer as environment variables; an administrator can do the same by hand in the Connections area of
both apps. MatPlatform does all of it:

- **Consumer:** `MatBindings.GetAsync(capability)`: the variables when any is set (the values are then fixed), else what was entered in the Connections area (kept in
  `<DataDirectory>/matplatform/bindings.json`, a secret protected with Data Protection), else not bound. For a key capability (`office.edit`): `Url` for a browser,
  `ServerUrl` (the internal address when there is one) for calls from the server, `Key` as the bearer token.
- **Provider of a key capability:** no code. `MatKeyBindingHandler` makes a key per consumer and keeps only its hash; guard the endpoints of the capability with
  `app.MapGroup("/api/provides/<capability>").AddEndpointFilter(MatBindingAccess.Require("<capability>"))`, and `MatBindingAccess.ConsumerOf(http)` names the caller.
- **Provider whose binding is more** (a client, a relay user, a host with sessions): register an `IMatBindingHandler` for the capability; it wins over the generic one.
- **The Connections area:** `<mat-connections />` on an admin page (needs `@addTagHelper *, <the app's assembly>` and `options.ConnectionsAccess`): uses, offers and what the
  app adds to the home screen, drawn on the server with MatUi's classes; its forms post to `/api/connections/form` with the anti-forgery token and come back with the outcome
  (and a new key, shown once) in a short-lived protected cookie. `GET /api/connections` answers the same as JSON. Since 2.2.1 the text of *Uses* asks for values only when a capability can be entered by hand (the engines' are set by their variables only).
- **Contributions:** `o.Launcher`, `o.Widget`, `o.QuickAction`; `MatPlatformValidator` checks them (ids, addresses of the app, kinds, sizes, keys of `state`, the launcher of a
  quick action). A `list` widget needs `IMatPlatformWidgets`.

## Shown inside another app: `MAT_FRAME_ANCESTORS` (1.5.0)

Mattiverse opens apps in the window of its home screen, a frame (docs/PLATFORM.md "Shown inside another app"). `AddMatPlatform` registers an `IStartupFilter` (`AddMatFrameAncestors`;
an app without `AddMatPlatform` calls `builder.Services.AddMatFrameAncestors()` itself) that reads `MAT_FRAME_ANCESTORS` once at startup:

- **Origins in it** (separated by spaces or commas; each `http` or `https`, a host, maybe a port: `MatFrameAncestors.Parse` drops a path, a wildcard, `*`, a keyword, so a mistake
  never opens the app to every site; an IPv6 address keeps its brackets): a tiny middleware at the very start of the pipeline registers `Response.OnStarting` on every request. It
  removes `X-Frame-Options` (it knows no list of origins; also the `SAMEORIGIN` of the anti-forgery tokens) and puts `frame-ancestors 'self' <origins>` into the content security
  policy (an existing `frame-ancestors` is replaced, the rest stays). The callbacks of `OnStarting` run last registered first, so this one, registered first, has the last word over
  the app's own security headers. The log says once which origins may frame the app.
- **Unset, empty or without an origin:** nothing is registered, the app's headers stay as they are (a value without an origin is a warning in the log).

The app needs nothing else: its own security headers (`X-Frame-Options: DENY`, `frame-ancestors 'none'`) may stay as they are.

## Devices (2.8.0)

`MatDeviceSignIn.cs` and `MatDevicesTagHelper.cs` (docs/PLATFORM.md "Devices"): a phone or a desktop program signs in in the browser and gets a key of its own. Self-contained
(it needs nothing else of the package).

```csharp
builder.Services.AddAuthentication(CookieScheme).AddCookie(CookieScheme, ...)
    .AddMatDeviceSignIn<FileDevices>(o =>
    {
        o.AppName = "MatFile";                              // "The device gets your rights in MatFile."
        o.PagePath = "/Account/Devices";                    // the page with <mat-devices />, behind the normal sign-in
        o.Clients["matdrive-ios"] = "MatDrive (iOS)";       // the programs the app knows by name
        o.UserId = user => user.FindFirstValue("app:uid");  // default: ClaimTypes.NameIdentifier
        o.PublicUrl = _ => settings.AppPublicUrl;           // default: the address of the request
    });
...
app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization();
app.MapMatDeviceSignIn();
app.MapGroup("/api/apps/v1/files").RequireAuthorization(p => p.AddAuthenticationSchemes(MatDeviceSignIn.Scheme).RequireAuthenticatedUser());
```

- `IMatDeviceStore` (scoped) is the app's side: a table with the hash of the key (unique), the person, the client, the name, created, last used and its address.
  `AccountAsync` answers the person **as they are now** with the principal a request acts as, `null` when they may not sign in any more. `AddAsync` and `RemoveAsync` are the
  places for the activity log.
- The page: `<mat-devices />` with `@addTagHelper *, <the app's assembly>`. It draws the question while a device waits (`?code=`), else the list; its form posts to the package.
  The app's sign-in page has to come back to the whole address, the code included.
- `HttpContext.MatDevice()` is the device of a request (`null` in the browser): its name belongs into the activity log.
- An app that ends the sessions of a person ends their devices as well, in this order: the sessions, `MatDeviceRequests.Forget(userId)`, then the rows of the devices. In any other
  order a device allowed a moment before, or by a session that is just ending, still gets its key.
- The address of a request is a limit and is shown in the question, so the app must believe `X-Forwarded-For` only from its own proxy (`KnownProxies`, `KnownIPNetworks`).
- A 401 and a 403 are `{message}` in the language of the request (`o.Language`, default the UI culture), never a redirect.

## Connected to MatCloud (2.7.0)

`MatCloudConnection.cs` (docs/PLATFORM.md "Connected to MatCloud", docs/CLOUD.md section 4): the connection of a Mat app with one account of MatCloud. Self-contained (only ASP.NET
Core's Data Protection and `IHttpClientFactory`), so an app that is not on the platform yet (MatBill) copies the package and uses this file alone.

```csharp
builder.Services.AddMatCloudConnection(o =>
{
    o.App = "matbill";              // the app id in MatCloud's CloudApps
    o.AppName = "MatBill";          // user agent and device name
    o.AppVersion = AppVersion.Current;
    o.DataDirectory = "/data";      // keeps matplatform/matcloud.json (the token protected)
    o.PublicUrl = publicUrl;        // the device is called "MatBill (bill.example.com)"
});
```

- `GetStatusAsync()` → `MatCloudStatus` (`NotConnected`, `Pending` with `Code`/`VerificationUrl`, `Connected` with server and account, `Lost` with the reason) for the page.
- `ConnectAsync(server)` starts the sign-in in the browser and polls in the background; `PollAsync()` asks once (tests, a page that polls); `CancelConnect()`, `DisconnectAsync()`, `CheckAsync()`.
- `GetMailStatusAsync()`, `SendMailAsync(MatCloudMail)`; `ListBackupsAsync()`, `UploadBackupAsync(name, stream, keep, encrypted)`, `DownloadBackupAsync(id, destination)`, `DeleteBackupAsync(id)`.
- A refusal is a `MatCloudException` (German message of MatCloud, `Status`, `Field`); `401` turns the connection into `Lost`.

## Reachable through MatCloud (2.9.0)

`MatCloudBridge.cs` and `MatCloudBridgeTunnel.cs` ([docs/BRIDGE.md](../../docs/BRIDGE.md)): an app behind a router gets the address `https://<name>.<bridge domain>` of a MatCloud, over
connections only the app opens. It needs `AddMatCloudConnection` beside it; an app without `AddMatCloudBridge` behaves as before.

```csharp
builder.Services.AddMatCloudBridge(o =>
{
    // o.LocalUrl = "http://127.0.0.1:4810";   // null: the first http address the server listens on ([::], 0.0.0.0, + and * become loopback)
    o.Problem = async (services, ct) =>        // a sentence why the app must not be reachable YET; asked before every connect and every 30 s
        await services.GetRequiredService<UserService>().AnyAsync(ct) ? null : "Bitte zuerst ein Konto anlegen.";
});
```

- `GetStateAsync()` → `MatCloudBridgeState` (`Wanted`, `Name`, `Address`, `Connected`, `ConnectedSince`, `Problem`, `LastError`, `NextAttemptAt`, `Available`, `Reason`, `Domain`, `Streams`) for the
  page; it asks MatCloud. `Current` is the same without asking, for a page that looks again every few seconds.
- `OpenAsync(name)` takes the name (or renames) and opens the tunnel, `CloseAsync()` ends it with every connection through it. A refusal is a `MatCloudException`; `MatCloudBridge.CodeOf(ex)` gives its code.
  Once MatCloud is asked, both are finished even when the token is cancelled (like `MatCloudConnection.DisconnectAsync`): the administrator's own request may come through the tunnel that ends.
- The sentences are German. `ProblemCode`, `LastErrorCode` and `ReasonCode` are the constants of `MatCloudBridgeCodes`, for an app with more languages. With the code `app` the sentence is the app's own.
- `Address` is the public address while the bridge is wanted (else null), cheap enough for every link the app writes.
- `matplatform/bridge.json` keeps that it is wanted, the name and the address: the tunnel comes back after a restart. Disconnecting from MatCloud, removing the bridge there or signing in with another
  account switches it off; after a lost connection the same account gets the name back with the next sign-in.
- **The visitors arrive from loopback.** The app must take `X-Forwarded-For`, `-Proto` and `-Host` from there (forwarded headers), and must not trust an address because it is loopback.

## Linking by `sub` and a confirmed address (2.6.0)

People are linked by the claim `sub`, never by anything else. An existing local account that is not linked yet may be found by its address only when **MatIdentity confirmed
the address** (`email_verified: true`: the person followed a link in a mail to it, or an administrator vouched for it); the app remembers the `sub` then, and from the next
sign-in on finds the account by it. The package holds this rule for every app, so an app does not have to:

- `MatIdentityPerson.EmailVerified` is the claim `email_verified` (true only for `true`; missing is false). `MatIdentitySignIn.PersonFrom(principal, idToken)` builds the person
  from the claims like the callback does (for the apps' tests).
- The app answers `LinkRequired(<account>)` as before. **Without a confirmed address** the package links nothing, keeps no pending link (an older one is deleted) and sends the
  browser to `UnverifiedRedirect` (default `LoginPath?local=1&ssoError=1&unverified=1`: a page that knows only `ssoError` shows its message for a failed sign-in; a page may
  say "confirm your address at MatIdentity first" for `unverified=1`). Not even the password of the account links it then.
- **With a confirmed address** and an app whose `IMatIdentityUsers` class also implements the optional `IMatIdentityAccountLinks` (registered by `AddMatIdentitySignIn`, like
  `IMatIdentitySessions`), the package calls `LinkVerifiedAsync(account, person, http, ct)`: the app checks the account again (unlinked, active, the same address), sets its
  external subject to `person.Subject`, writes "linked with MatIdentity" to the activity log and signs the user in. It may still answer `LinkRequired` (the package keeps the
  pending link: the password decides) or `Refused`.
- **With a confirmed address and no hook** nothing changes: the pending link and the password, as in 1.x.

An app gets the first rule by copying 2.6.0 (no code of its own); the link without a password needs `IMatIdentityAccountLinks` in the app.

## Back-channel logout (1.4.0)

When a person signs out at MatIdentity, or an administrator ends their sessions there, MatIdentity posts a signed **logout token** to the app (OpenID Connect Back-Channel
Logout 1.0, docs/PLATFORM.md "Sign-in with MatIdentity"). With MatIdentity on, `MapMatPlatform` maps **`POST /signout-backchannel`** (`BackchannelLogoutPath`; anonymous, no
anti-forgery, nothing without `MATIDENTITY_AUTHORITY`: `404`) and checks the token with `MatIdentityLogoutToken.ValidateAsync`: the signature with the keys of the discovery
document of the OpenID Connect handler (through `MATIDENTITY_INTERNAL_URL` too; the keys are read again once for an unknown key), `typ` `logout+jwt`, `iss` = the issuer, `aud`
contains the client id, `iat` within `LogoutTokenMaxAge` (five minutes) and one minute of clock skew, `exp` when present, `events` with the back-channel event, `sub` or `sid`,
no `nonce`, a `jti` not seen before (`MatIdentityLogoutReplayCache`, in memory). Then it calls the app:

```csharp
// The class of IMatIdentityUsers implements it too (AddMatIdentitySignIn registers it), or register your own IMatIdentitySessions.
public async Task EndSessionsAsync(string? subject, string? sessionId, CancellationToken ct)
{
    // sessionId set: end the session(s) that started with that sid (an app that keeps no sid: every session of the subject).
    // subject alone: the person was signed out everywhere, end every session of the local user with that external subject.
    // Unknown subject or sid: nothing to do (no error). Write it to the activity log.
}
```

Answers: `200`; `400` (`{"error": "invalid_request", "error_description": ...}`) for an invalid token or when `EndSessionsAsync` throws (MatIdentity tries once more); **`501`
when the app has no `IMatIdentitySessions`** (the token is not even read; the app's session then lasts until it expires, as before 1.4.0); always `Cache-Control: no-store`.

**How to end a cookie session**: a cookie cannot be deleted from a server-to-server call, so the app remembers what ended and rejects it at the next request. At sign-in keep
`person.SessionId` (the claim `sid`) and the subject as claims of the app's cookie (and the `sid` of a pending link, `MatIdentityPendingLink.SessionId`, when it is linked). In
`EndSessionsAsync` either store the ended `sid` (with a time, kept as long as a cookie can live) or set a "signed out at" time on the local user for `sub` alone; the cookie's
`OnValidatePrincipal` then calls `RejectPrincipal()` and signs out when the cookie's `sid` is ended or it was issued before the user's "signed out at". An app with
server-side sessions (a session table) deletes the rows instead. Either way it must survive the number of app instances it runs (one, in the family) and, ideally, a restart.

## Mail through MatSMTP (1.3.0)

An app that sends mail reads the `MATSMTP_*` variables (docs/PLATFORM.md "Mail through MatSMTP") once at startup and, when they are set, sends **all** its mail through MatSMTP
and shows its own SMTP settings as fixed:

```csharp
var smtp = MatSmtpSettings.From(builder.Configuration);           // a singleton for the app's mail service
builder.Services.AddSingleton(smtp);

// the mail service (MailKit)
if (smtp.IsConfigured)
{
    await client.ConnectAsync(smtp.Host, smtp.Port, smtp.UseTls ? SecureSocketOptions.SslOnConnect : smtp.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, ct);
    if (smtp.HasCredentials) { await client.AuthenticateAsync(smtp.Username, smtp.Password, ct); }
    message.From.Clear(); message.From.Add(MailboxAddress.Parse(smtp.FromAddress ?? ownSender));
}
else { /* the app's own SMTP settings, as before */ }

// the description of /api: the SMTP fields become fixed (hint = where the mail goes); PUT /api/configure refuses them
builder.AddMatPlatform<AppPlatform>(o => AppPlatform.Describe(o, smtp));
o.Field(smtp.Fix(new MatField("smtpHost", o.T("SMTP-Server", "SMTP server"), "text"), o.Language));

// the settings page: smtp.Describe(language) as the sentence, the fields disabled when smtp.IsConfigured
```

What the app stored for its own server stays stored and is used again when the variables are gone. `GET /api/configure` answers the values in force (MatSMTP's, the password as
`{"isSet": true}`).

## Adopting it in an app, step by step

1. **Copy** it: `node tools/matplatform-copy.js ../<App>/src/<App>.Web` and add the two package references.
2. **Describe** the app: a class in the app's `Platform/` folder (MatSplit: `SplitPlatform`) with `public static void Describe(MatPlatformBuilder o)`: `o.App(id, name, description,
   version, "/icon.svg", accent)` with the id and accent of `AppRegistry.cs`, the pages (`overview` with tiles and actions, `settings` with the few fields), the tiles, at most ten
   fields (only what a fresh install needs), the actions, the roles (the most powerful first) and `Provides` / `Consumes`. Texts with `o.T("Deutsch", "English")`.
3. **Supply the values**: the same class implements `IMatPlatformState`, `IMatPlatformConfiguration` (a secret as `MatSecret.Of(value)`; write each change to the app's
   activity log with `call.Caller`), `IMatPlatformActions` and `IMatPlatformHealth` by calling the app's **services** (no `DbContext` or SQL in this class: it is the web layer).
4. **Register** in `Program.cs`:
   ```csharp
   var platform = builder.AddMatPlatform<AppPlatform>(AppPlatform.Describe);      // options => options.CheckValues = false when the app checks its settings itself
   builder.Services.AddAuthentication(CookieScheme).AddCookie(CookieScheme, ...)
       .AddMatIdentitySignIn<AppIdentityUsers>(platform, o => { o.CookieScheme = CookieScheme; o.LoginPath = "/Account/Login"; });
   ...
   app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization();
   app.MapMatPlatform();
   ```
5. **Sign-in**: implement `IMatIdentityUsers` (find the local user by `Subject`; else, when exactly one active account that is not linked yet has the same `Email` (or user name),
   answer `MatIdentitySignInResult.LinkRequired(<its id>)` and **do not link it**; else create the user; follow `Role` when it is set; sign in with the app's own cookie and
   keep `IdToken` with the session; refuse a disabled or deleted user, several matches or a match linked to another subject). **Linking needs proof of both identities**: the
   address in the app proves nothing (anyone may have typed it into their own profile, or registered with it as a user name), so a person who could link by it would be put into
   an account whose password someone else knows. 2.6.0: only a person whose address MatIdentity confirmed (`email_verified`) is linked by it at all (see "Linking by `sub` and a
   confirmed address"); with `IMatIdentityAccountLinks` the app links such a person without the password. On `LinkRequired` the package keeps a `MatIdentityPendingLink` (the claims and the ID token, Data Protection, HttpOnly,
   Secure on https, SameSite=Lax, 10 minutes, the path of the app) and sends the browser to `LoginPath?local=1&link=1`. The sign-in page says so when `MatIdentityPendingLink.Peek`
   finds one (German and English: an account with this address exists here; sign in once with its password to connect it with MatIdentity) and offers to cancel
   (`MatIdentityPendingLink.Clear`). When the local sign-in has succeeded (after the app's second factor, if it has one), `MatIdentityPendingLink.TakeFor(http, <the id of the
   user>)` gives the link only for the account that matched (and deletes it either way): set the external subject, apply the role claim like a MatIdentity sign-in, keep its
   `IdToken` with the session, write "linked with MatIdentity" to the activity log. Another account signs in normally and links nothing. The sign-in page challenges `MatIdentitySignIn.Scheme` when `platform.IdentityEnabled`
   and none of `?local=1`, `?signedOut=1`, `?ssoError=1` is set (and shows the local form when the challenge throws because MatIdentity cannot be reached); the sign-out page
   returns `MatIdentitySignIn.SignOutAtIdentity(HttpContext, idToken)` after the local sign-out when the session has an ID token. A column for the subject (`ExternalSubject`)
   needs a migration or a step of the app's schema upgrade.
6. **Tests** (`dotnet test`, the app in memory with `WebApplicationFactory`): `Assert.Empty(MatPlatformValidator.Validate(MatPlatformBuilder.Build(AppPlatform.Describe, "de"),
   MatPlatformValidator.ReadSprite(<the app's matui-icons.svg>)))` for `de` and `en`; the endpoints (shapes, `401` without key, a secret never sent back, `404` for an unknown
   key or action); the sign-in with and without `MATIDENTITY_AUTHORITY` (a fixed `OpenIdConnectConfiguration` through `PostConfigure<OpenIdConnectOptions>(MatIdentitySignIn.Scheme, ...)`
   and `PostConfigure<JwtBearerOptions>(MatApiAccess.BearerScheme, ...)`, so no MatIdentity has to run); the pending link: `MatIdentitySignIn.CompleteSignInAsync` with a person whose
   address an account pre-claimed lands on `?local=1&link=1` without entering it, the local sign-in of that account links it, another account does not, cancel, an expired or
   forged cookie is ignored (`MatIdentityPendingLink.Purpose` makes an expired one). MatSplit's `tests/MatSplit.Tests` has all of these.
7. **Docker**: `HEALTHCHECK ... CMD curl -fsS http://127.0.0.1:<port>/api/health || exit 1` (200 for `ok` and `degraded`, 503 for `down`; a degraded app is not restarted).
8. **README**: the settings table gets `MAT_API_KEY`, `MATIDENTITY_AUTHORITY`, `MATIDENTITY_CLIENT_ID` (default: the app id), `MATIDENTITY_CLIENT_SECRET`, `MATIDENTITY_INTERNAL_URL`;
   a section on the platform API (the endpoints and what the tiles, fields and actions are) and on the sign-in through MatIdentity (`?local=1`, redirect address `/signin-oidc`,
   signed-out address `/signout-callback-oidc`, back-channel logout `/signout-backchannel`).
9. **Release `docker-compose.yml`**: the same variables as comments, none of them required:
   ```yaml
   # MAT_API_KEY: ""                    # the key of /api/* (Mattiverse sets it)
   # MATIDENTITY_AUTHORITY: ""          # https://id.example.com: sign-in through MatIdentity
   # MATIDENTITY_CLIENT_ID: "<app id>"
   # MATIDENTITY_CLIENT_SECRET: ""
   # MATIDENTITY_INTERNAL_URL: ""       # http://matidentity:2300 inside Docker
   ```
10. The Mattiverse catalog entry (`platform: true`, `identity: {}`, and `mail: {}` for an app that sends mail), see docs/PLATFORM.md "What an app has to do".
11. **Mail** (an app that sends any): `MatSmtpSettings` as in "Mail through MatSMTP" above, the six `MATSMTP_*` variables in the README's settings table and as comments in the
    release `docker-compose.yml`, and tests that the SMTP fields are fixed with the variables and editable without them.
12. **Back-channel logout** (1.4.0, see "Back-channel logout" above): keep `MatIdentityPerson.SessionId` (and `MatIdentityPendingLink.SessionId` when linking) with the session,
    implement `IMatIdentitySessions.EndSessionsAsync` (on the users class, or registered on its own) so that the next request of an ended session is signed out, and test it:
    a logout token signed with a test key that is in the fixed `OpenIdConnectConfiguration.SigningKeys` (see `tests/MatPlatform.Tests/BackchannelLogoutTests.cs`) answers `200` and
    the session's next request lands on the sign-in page; `sub` alone ends every session of the person; without `MATIDENTITY_AUTHORITY` the path is `404`. Nothing to configure:
    Mattiverse registers `http://<container>:<port>/signout-backchannel` as the client's `backchannelLogoutUri` in MatIdentity for every app with `identity: {}`.

13. **Shown in Mattiverse's window** (1.5.0, see "Shown inside another app" above): nothing in the code (`AddMatPlatform` does it); the README's settings table names
    `MAT_FRAME_ANCESTORS`, the release `docker-compose.yml` has it as a comment, and the Mattiverse catalog entry passes it (`MAT_FRAME_ANCESTORS: ${MAT_FRAME_ANCESTORS:-}`), so
    Mattiverse fills it.
14. **Contract 2** (2.0.0, see "Capabilities, bindings and the Connections area" above): `o.Provides` / `o.Consumes` for what the app gives and uses (the engines' capabilities
    `identity.oidc` and `mail.smtp` as optional consumes, so the Connections area lists them), `options.DataDirectory` and `options.ConnectionsAccess`, an admin page with
    `<mat-connections />` (instead of a page of its own for connected apps), its launchers and widgets, and a test that the app runs without any platform variable. The catalog
    entry needs nothing for it: the broker passes the variables of the bindings and `MAT_PUBLIC_URL` / `MAT_INTERNAL_URL` itself.

## Changing the package

Every change has a test in `tests/MatPlatform.Tests` (the demo app in `DemoApp.cs` runs in memory); `dotnet test` in MatDesign runs them. Raise `MatPlatformVersion` and
`MatPlatformInfo.Version` together (a test holds them equal), then copy to the apps and run their tests. The JSON is the contract: Mattiverse (`PlatformClient`) and MatIdentity
(`AppRolesReader`) read it, so a change of a name or a shape raises the contract version of docs/PLATFORM.md.
