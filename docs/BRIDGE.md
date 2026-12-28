# The bridge: an app at home, reachable through MatCloud

A MatDrive or MatFile that runs at home or in an office (behind a router, a firewall or CGNAT) becomes reachable at an address of its own below a domain of MatCloud:
`https://<name>.<bridge domain>`. The app keeps outgoing connections to MatCloud; nothing is opened in the router. Everything of the app works through it: its pages, WebDAV,
its API for apps, share links, uploads and downloads of any size.

```
 visitor ──https──> reverse proxy (wildcard certificate) ──> MatCloud: BridgeEdge ──(HTTP/1.1 over a stream WebSocket)──> the app's MatCloudBridge ──> its own Kestrel (loopback)
                                                              ^ control WebSocket + one stream WebSocket per connection, all opened by the app
```

It is a service of MatCloud like mail and backups (CLOUD.md): MatCloud's core, the contract, and one client in MatPlatform. No code per app beyond a line in the contract and a page.

## Decisions

- **A host name per bridge, never a path of MatCloud.** A bridged app is somebody else's code: under MatCloud's own origin its scripts would act with the visitor's MatCloud session.
- **The bridge domain should not lie below MatCloud's own registrable domain.** A page of `x.matcloud.info` could set cookies for `matcloud.info`. MatCloud runs with such a
  domain (a home installation has no other), but the administration shows a warning.
- **The app's own sign-in guards it.** MatCloud asks visitors for nothing: WebDAV, the mobile apps and share links would not work behind a second sign-in.
- **TLS ends at MatCloud's reverse proxy**, so the operator of the MatCloud could read the traffic. Said once in the app's page. (MatOS's tunnel passes TLS through; it can, because Caddy
  with certificates runs in every MatOS. A single container has none.)
- **Not for everybody by default.** An address of the bridge serves whatever its owner likes (phishing). Administrators may have bridges; any other account needs the switch in
  *Administration › Benutzer*. At most 5 per account.
- **Off without a domain:** `MATCLOUD_BRIDGE_DOMAIN` empty (the default) switches the whole service off. It is also off while MatCloud does not know its own address
  (`MAT_PUBLIC_URL` or *Administration › System*): only then can it tell its own host from a bridge, and a wrong domain cannot lock it out.

## The contract (MatCloud.Contract, `Bridge/BridgeContract.cs`)

Device token and protocol header as on every route. Only the apps of `BridgeContract.Apps` (`matdrive`, `matfile`: new ids in `CloudApps`, web apps on a server like `matbill`); others `403`.

| Call | Answer |
|---|---|
| `GET /api/v1/bridge` | `BridgeStatus { available, domain?, name?, address?, connected, reason? }`. `available: false` with a German `reason` when there is no domain or the account may not. `name`/`address` are those of this device's bridge |
| `PUT /api/v1/bridge` `{ name }` | `BridgeStatus`: takes the name for this device, or renames its bridge. `400 field name` (rules), `409 field name` (taken), `403` (not available, limit) |
| `DELETE /api/v1/bridge` | `204`: this device's bridge ends, the tunnel closes |
| `GET /api/v1/bridge/tunnel` (WebSocket) | the control connection. `401`, `403`, `409` when the device has no bridge |
| `GET /api/v1/bridge/tunnel/{id}` (WebSocket) | one stream. `404` when nobody waits for the id or it belongs to another device |

**Names:** 3–40 characters `a-z0-9-`, lower-cased, no dash at either end, no `xn--` or `--` at 3–4; a list of reserved ones (`www`, `api`, `mail`, `admin`, `login`, `id`, `cloud`, `matcloud`, …).
**A name given back stays with its account:** another account gets it only 365 days later (old links, cookies and the passwords that sync clients keep sending would reach a stranger).
A name whose device was removed can be taken by another device of the same account; while that device exists it is `409`.

### The tunnel

Text messages of the control connection, JSON: the server sends `{"type":"ping"}` every 30 s and `{"type":"open","id":"<128 random bits, hex>"}`; the app answers `{"type":"pong"}`.
90 s without a pong (server) or 100 s of silence (app) end the connection. For every `open` the app connects to its own web server on loopback and opens the stream WebSocket; the bytes
of one HTTP/1.1 connection run both ways in binary frames. The close frame is the half-close (as in MatOS's `TunnelPipe`). An app that cannot reach its own server closes the
stream with `1011` at once. A stream not picked up within 10 s fails. A second control connection of the same bridge replaces the first. The app tries again after 1, 2, 5, 10, 30, then 60 s
(plus up to 20 % jitter: a restart of MatCloud must not bring everybody at the same second). `403` is shown to the administrator and
retried only every 5 minutes; `401` ends the connection to MatCloud until somebody signs in again; `409` (removed in MatCloud) switches the bridge off in the app.

## MatCloud

- Table `Bridge` (soft delete): `UserId`, `App`, `DeviceId?`, `Name` (unique among the live ones), `ReleasedDate?`, `LastConnectedDate?`. `User.MayBridge` (bool, default false).
- `Business/BridgeService` (static, actor first), `Bridge/BridgeRegistry` (singleton, in memory: the live tunnels by name; one server instance), `Bridge/BridgeEdge` (middleware).
- **`BridgeEdge` runs directly behind `UseForwardedHeaders`, before anything else of MatCloud:** a host below the bridge domain never reaches a page, a cookie, the static files or an API
  of MatCloud, whatever its path. Unknown and offline names get the same plain page (`502`), so names cannot be listed. The bridge domain itself: `404`.
- Forwarding: `Yarp.ReverseProxy`'s `IHttpForwarder` with one `SocketsHttpHandler` per tunnel whose `ConnectCallback` asks the registry for a stream. No cookies, redirects,
  decompression or proxy of its own; HTTP/1.1 to the app; WebSocket upgrades pass; no body limit; an idle limit of 10 minutes.
- Headers: whatever the visitor sent as `Forwarded`, `X-Forwarded-*`, `X-Real-IP` is thrown away and set anew with **one** value (address, scheme, host); `Host` is the public name.
  `Domain=` is removed from every `Set-Cookie` of the app.
- Limits: 128 streams per bridge (then `503`), 256 per account, 2,048 in all. One visitor (an IPv4 address, an IPv6 /64) runs 32 requests at once on a bridge and 256 on all of them;
  up to 128 more wait at most 10 s, then `503`. The proxy in front must pass on the visitor's address, else all visitors count as one. At most 20 given-back names are kept per account.
- The tunnel and its streams end **at once** when: the bridge is given back, the device is removed or signs out, the account is deactivated or loses the right, the app is switched
  off. The check runs again with every ping, so nothing outlives 30 s.
- Pages: *Konto › Brücken* (tab: address, device, connected or not, remove); *Administration › Brücken* (domain, warning, every bridge with its account, remove);
  *Administration › Benutzer* the switch „Brücken erlauben“.
- Never log paths, queries or headers of visitors.

## MatPlatform (2.9.0): `MatCloudBridge`

`AddMatCloudBridge(o => …)` beside `AddMatCloudConnection`; a hosted service that keeps the tunnel while it is wanted.

- `MatCloudBridgeOptions`: `LocalUrl` (null: the first http address the app's own server listens on, any-address → loopback) and
  `Func<IServiceProvider, CancellationToken, Task<string?>>? Problem`: a sentence why the app must not be reachable **yet**. The tunnel opens only while it is null; asked before every connect
  and every 30 s.
- `MatCloudBridge`: `GetStateAsync()`, `OpenAsync(name)`, `CloseAsync()`, `Address` (the public address while the bridge is wanted). `matplatform/bridge.json` keeps that it is wanted, and the name.
- The token stays inside `MatCloudConnection`; a disconnect there ends the bridge.

## The apps

- **MatDrive** and **MatFile** get a page *Administration › MatCloud*: connect (code), then "Über MatCloud erreichbar" with name, switch, address to copy and the state.
- `Problem`: **no account yet** (the first visitor would become the administrator). MatFile also while an administrator still has the start password `admin`; MatDrive with MatIdentity
  also until one person has signed in through it.
- Guesses of passwords are braked per visitor (IPv6 by /64) at the sign-in, WebDAV, the app API and share links, since everybody can reach them now.
- Two bridges are the same site for a browser (`SameSite` does not part them): MatFile refuses changing API calls with a cookie that come from another host.
- The bridge's address is the public address of the app when none was set by hand or by `MAT_PUBLIC_URL`, so share links and mails name one that works. Who is on the page at home
  (device sign-in, the way back from MatOffice) stays at the address they opened.
- The sign-in through MatIdentity needs the new address as a redirect address there; the local sign-in works at once.
- Not in MatDrive's module inside MatCloud: only the standalone shell has it.

## Bringing it live (an operator's steps)

1. A wildcard DNS record `*.<bridge domain>` to the server of MatCloud, and a wildcard certificate for it.
2. A wildcard route in the reverse proxy to MatCloud (WebSockets pass, no body limit, idle timeout over 60 s).
3. MatCloud's own address (`MAT_PUBLIC_URL` or *Administration › System*) and `MATCLOUD_BRIDGE_DOMAIN=<bridge domain>`, then the switch for the accounts that may have bridges.
4. When strangers get bridges: an entry of the bridge domain in the Public Suffix List, so that one bridge cannot set cookies for all of them.
