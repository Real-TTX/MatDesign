# MatCloud for every app

**A concept of 2026-12-06** (the owner: "one general solution for the MatCloud integration and the mail through it"). It covers both the Thix apps (desktop programs
for Windows and macOS) and the Mat apps (web apps). Which app already does what is in [APPS.md](APPS.md). The protocol itself stays in MatCloud's `docs/CONTRACT.md`.
The logic a module shares with its apps (parser, rules, records) is a domain package of the app, never a copy: [DOMAIN-PACKAGES.md](DOMAIN-PACKAGES.md).
When the app has a web app (MatDo), the module itself is that web app's code, built in the app's repository: [PRODUCT-MODULES.md](PRODUCT-MODULES.md) (a concept).

## The idea in one paragraph

MatCloud offers a small set of **services** to every app it knows: sign-in, the general sync, mail and backups; to a web app at home also an address of its own (the bridge). Every app uses them the same way, through the contract
it copies (`MatCloud.Contract`, `MatCloudClient`). There is **no code per app in MatCloud**: an app is known by one line in `CloudApps` (its id, its name, a sentence) and its
brand. A **module** (pages in the browser, an API of its own) remains the exception for apps that need more than the services (ThixClip, ThixNote, ThixCalendar, MatDrive,
ThixContacts, MatDo). A module never repeats a product that has a web app of its own; that web app ships it (PRODUCT-MODULES.md). A Mat app uses the same services as a Thix app: it signs in like a device, from its Connections area.

## 1. The services

| Service | Routes | For | State |
| --- | --- | --- | --- |
| Sign-in | `/api/v1/devices/link` (in the browser, every account), `/devices/login` (password), `/devices/handoff` (MatLauncher) | every app | live |
| General sync | `/api/v1/sync/changes`, `/wait`, `/push` | every app without a module | live |
| **Mail** | `/api/v1/mail`, `/api/v1/mail/send` | every app | **live (6.12.2026), step 1** |
| **Backups** | `/api/v1/backups` | every app | **built (12.12.2026), contract 1.29.0, step 3** |
| **Bridge** | `/api/v1/bridge` | web apps on a server that ask for it (MatDrive, MatFile) | being built, [BRIDGE.md](BRIDGE.md) |

A service is on for every app. An administrator switches **an app** off (403, as today), not a service per app. Mail is available only when MatCloud has a way to send
(section 2).

## 2. Mail through MatCloud

**Who sends:** any signed-in device of any app (a Thix app on a computer, or a Mat app connected in step 4). It sends in the name of its MatCloud account.

**How MatCloud sends:** through MatSMTP when it is bound (`mail.smtp`, the `MATSMTP_*` variables, as every Mat app does; PLATFORM.md "Mail through MatSMTP"). Otherwise it uses
the administrator's own SMTP settings (Administration › Mail: server, port, encryption, user, password, sender address, test mail). With neither, the service answers
`available: false` and the apps do not offer it.

**Routes** (device token, protocol header, as every route):

- `GET /api/v1/mail` returns `MailStatus { available, senderAddress, maxRecipients, maxMessageBytes, dailyLimit, sentToday, monthlyLimit?, sentMonth, note? }` for the account. The app asks before it offers "über MatCloud".
- `POST /api/v1/mail/send` takes `MailMessage { to[], cc[], bcc[], subject, text, html?, senderName?, replyTo?, attachments[] { fileName, contentType, content (base64) } }` and returns
  `MailSent { id, sentAt }`.
  Status codes: 400 (`field`) for a wrong field, 413 when it is too large, 403 when an administrator stopped the account, 429 above a limit, 503 when mail is not set up, 502 when the mail server refused it
  (its message, in German).

**Sender:** the mail is **from the cloud's sender address** with the app's sender name: `"Muster GmbH" <cloud@example.com>`. **Reply-To** is the app's `replyTo` (the company's
address). It is never sent *from* the company's address: SPF and DKIM of that domain would fail, and the mail would land in spam.

**Limits:** at most 50 recipients and 20 MB per message including attachments. Under Administration › Mail › Grenzen the administrator sets, per account, 24 hours (default 200) and 30 days (default none), all accounts together in 24 hours (to protect the mail account of the provider) and fewer recipients per mail. Under Administration › Benutzer one account gets its own limits or is stopped.

**Records:** the account sees its **sent mails** (Konto › Gesendete Mails): when, app, device, recipients, subject, size and outcome. They are kept for 90 days.
The text and the attachments are never stored or logged. An administrator sees only the counts per day, not the mails of others (MatCloud's rule: an administrator has no
access to the data of others).

**For the apps:** `MatCloudClient.GetMailStatusAsync` and `SendMailAsync` come with the contract copy, so every app has them without code of its own in MatCloud.

## 3. How an app sends a mail: one order

Every app that sends mail offers the same ways, in this order. The first one that is available is the default. The person can choose another in the app's settings
("Senden über"), and the app always says where a mail goes ("Wird über MatCloud gesendet").

**A Thix app (desktop):**

1. **The server of its library**, when the document lives on one that can send: ThixBill sends through MatBill, ThixPaper through MatPaper. The mail then goes out where the
   document is kept, and it appears in the server's history (MatBill's dunning, the invoice's log).
2. **MatCloud**, when the app is signed in and the cloud says `available`.
3. **Its own SMTP settings** (server, port, encryption, user, password, sender).
4. **The mail program**: a `.eml` file with the attachment, or `mailto:`. This is always possible.

**A Mat app (web):**

1. **MatSMTP** (`mail.smtp`), when it is bound.
2. **Its own SMTP settings.**
3. **MatCloud**, when the app is connected (step 4).

MatBill has no MatSMTP: its "Senden über" is *automatic* (its own mail server when it is set up, else MatCloud), *own mail server* or *MatCloud*. MatPaper has no SMTP settings
of its own: MatSMTP when it is bound, else MatCloud.

## 4. Mat apps become cloud apps

- **Built (13.12.2026):** MatPlatform **2.7.0** `MatCloudConnection` (PLATFORM.md "Connected to MatCloud"), MatCloud contract **1.30.0** (the app ids `matbill` and
  `matpaper`, devices with the platform `server`), MatBill and MatPaper as the first Mat apps.
- A Mat app connects to **one account** of MatCloud, the account of the company that runs it. It uses the sign-in in the browser that every Thix app uses. In its
  **Connections area** a button "Mit MatCloud verbinden" asks for the address, shows the code, and opens MatCloud's confirm page. The token is kept in MatPlatform's binding store
  (a secret, protected). This works without Mattiverse (the second ground rule of APP-MODEL.md).
- Its app id goes into `CloudApps` like a Thix app's (`matbill`, `matpaper` …), one line each.
- **MatPlatform** gets the shared code once (`MatCloudConnection`: link, poll, token, the client of mail and backups, the state for the Connections area). It also declares the
  optional capability `cloud.account`, so a broker shows it. Later a broker may bind it (MatCloud would then provide `cloud.account`: a token for the account the
  administrator picks). That needs no change in the apps.
- What a Mat app gets from it: mail when MatSMTP is not there, backups to MatCloud, and later what the general sync offers.
- **Reachable from outside:** with MatPlatform **2.9.0** `MatCloudBridge` a Mat app behind a router gets the address `https://<name>.<bridge domain>` ([BRIDGE.md](BRIDGE.md)). It is off until
  the operator of the MatCloud names a domain, and an account needs the right to it.

## 5. Backups to MatCloud

- **Routes** (contract 1.29.0, MatCloud CONTRACT.md "Backups"): `GET /api/v1/backups` lists the backups of the app in the account (of every device, so a new computer restores the old one's). `PUT /api/v1/backups/{name}?keep=&encrypted=` uploads a file (streamed in one request, up to 2 GB; pieces like the Drive are not built yet) and answers its SHA-256.
  `GET /api/v1/backups/{id}` downloads one, and `DELETE /api/v1/backups/{id}` removes it.
- **Keeping:** the last 10 per app and device (an app may ask for fewer), and a quota per account (`MATCLOUD_BACKUP_QUOTA_GB`, default 10, 507 when full). The oldest backup goes first. The files lie in MatCloud's volume (`/data/backups`), no table. MatCloud's pages show
  them under Apps und Daten › the app › Sicherungen, where they can be downloaded or deleted.
- **Encryption:** an app may encrypt a backup with a password before it uploads it. ThixBill, for example, holds invoices and customers. MatCloud stores the bytes as it
  gets them and never sees the password.
- **A Thix app:** "Sicherung nach MatCloud" in its settings, daily or by hand, with restore from the list. **A Mat app:** MatPlatform runs the backup, and the app hands it a
  stream of its data (database dump plus files).

## 6. Steps

1. **MatCloud mail** (contract 1.23.0): the routes, the sent mails, MatCloud's own SMTP settings, and `mail.smtp` consumed optionally.
2. **ThixBill as the pilot:** invoices, cancellations and quotes by mail, in the order of section 3 – **built 12.12.2026** for MatCloud and the mail program (`.eml`); MatBill (no mail route in its app API yet), own SMTP and reminders are open.
3. **MatCloud backups** (contract **1.29.0**, built 12.12.2026) and the first app that uses them (ThixBill: a library on a folder, NAS or cloud folder, by hand or daily, restored into a new folder library). Encryption with a password in the app is not built yet.
4. **MatPlatform `MatCloudConnection`** (**2.7.0**, built 13.12.2026), with MatBill as the first Mat app: mail through MatCloud beside its own SMTP, a backup target MatCloud
   (encrypted with the plan's password) and `POST /api/app/v1/documents/{id}/mail`, so ThixBill can send through MatBill (ThixBill does not use it yet). Then MatPaper:
   documents by mail (to the tax advisor by default) and backup tasks to MatCloud (not encrypted yet). Both connect in their settings (MatBill: Einstellungen › MatCloud,
   MatPaper: System › App connections). MatCloud contract **1.30.0** gave them app ids of their own (`matbill`, `matpaper`), so their backups never mix with the desktop apps'.
5. **The rest, app by app.** APPS.md gets a new column value as each app moves.
