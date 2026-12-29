using System.Text.Json.Serialization;

namespace MatDesign.Core;

/// <summary>
/// The tokens an app sets for itself (docs/PRODUCT.md, stage 12): <see cref="Light"/> and <see cref="Dark"/> map the name of a token (<c>--mat-radius</c>) to a value, written on
/// <c>[data-app="id"]</c> after the brand. Only a safe subset of the tokens is open to an app (<c>AppOverrides</c>: shape, spacing, type, motion), and the dark values only for a token that has one.
/// </summary>
public sealed record AppTokens(IReadOnlyDictionary<string, string> Light, IReadOnlyDictionary<string, string> Dark)
{
    /// <summary>True when it sets at least one token.</summary>
    [JsonIgnore]
    public bool HasValues => (Light?.Count ?? 0) > 0 || (Dark?.Count ?? 0) > 0;

    /// <summary>The values of a mode (never null).</summary>
    public IReadOnlyDictionary<string, string> Values(bool dark) => (dark ? Dark : Light) ?? new Dictionary<string, string>();
}

/// <summary>
/// One app of the Mat family as the design system knows it. <see cref="Accent"/> is the colour the toolkit uses (the identity colour,
/// adjusted where the original failed WCAG AA with white text). What was found in the app's own files is kept next to it, so the
/// site can show where the apps differ today. <see cref="Tokens"/> and <see cref="Properties"/> are what the app sets for itself on top of the brand (stage 12 of
/// docs/PRODUCT.md): null for every app that sets nothing, and then nothing is written.
/// </summary>
public sealed record MatApp(
    string Id,
    string Name,
    string Tagline,
    string Category,
    string Accent,
    string Glyph,
    string Repo,
    string? FoundAccent = null,
    string? LogoColor = null,
    string? OnAccent = null,
    string? AccentText = null,
    int? Port = null,
    string CssPrefix = "",
    string TokenScheme = "",
    string Notes = "",
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AppTokens? Tokens = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyDictionary<string, string>? Properties = null)
{
    /// <summary>True when the app sets at least one token or component property of its own.</summary>
    [JsonIgnore]
    public bool HasOverrides => (Tokens?.HasValues ?? false) || (Properties?.Count ?? 0) > 0;

    [JsonIgnore]
    public Rgb AccentRgb => Rgb.Parse(Accent);

    /// <summary>The colour of text on a filled accent surface.</summary>
    [JsonIgnore]
    public Rgb OnAccentRgb => Rgb.Parse(OnAccent ?? "#ffffff");
}

/// <summary>The apps of the family. The accents here must equal those in <c>matui.apps.css</c> (a unit test checks it).</summary>
public static class AppRegistry
{
    public const string Platform = "Platform";
    public const string Infrastructure = "Infrastructure";
    public const string Productivity = "Productivity";
    public const string Data = "Monitoring and data";
    public const string Business = "Business";
    public const string Home = "Home and fun";

    public static IReadOnlyList<string> Categories { get; } = [Platform, Infrastructure, Productivity, Data, Business, Home];

    public static IReadOnlyList<MatApp> All { get; } =
    [
        new("mattiverse", "Mattiverse", "Launcher and store for your Docker apps", Platform, "#6164ec", "sparkles", "Mattiverse",
            FoundAccent: "#6366f1", LogoColor: "#4f46e5", Port: 8030, CssPrefix: "mat-", TokenScheme: "--accent, --bg, --surface"),
        new("matos", "MatOS", "A desktop for your Docker host, in the browser", Platform, "#8558ec", "monitor", "MatOS",
            FoundAccent: "#8b5cf6", CssPrefix: "mat-, wp-, sm-", TokenScheme: "--accent plus --mat-* (two sets)"),
        new("matdesign", "MatDesign", "Design and identity of all Mat apps", Platform, "#d6336c", "palette", "MatDesign",
            Port: 8060, CssPrefix: "mat-", TokenScheme: "--mat-*",
            Notes: "This site. Its toolkit (MatUi) is the reference."),
        new("matidentity", "MatIdentity", "Single sign-on for all Mat apps", Platform, "#a21a50", "key", "MatIdentity",
            Port: 2300, CssPrefix: "mat-", TokenScheme: "--mat-*",
            Notes: "New app (2026-10-15): built on MatUi from the start. Its logo is a keyhole whose top is a head (identity + lock) on the flat accent tile."),

        new("matdock", "MatDock", "Advanced Docker management", Infrastructure, "#1d78be", "whale", "MatDock",
            FoundAccent: "#2496ed", LogoColor: "#2496ed", Port: 4455, CssPrefix: "mat-", TokenScheme: "--accent, --bg, --surface"),
        new("matcad", "Matcad", "Reverse proxy with automatic HTTPS", Infrastructure, "#9a3412", "route", "Matcad",
            FoundAccent: "#2f6feb", LogoColor: "#9a3412", Port: 4433, CssPrefix: "(none)", TokenScheme: "--primary, --bg, --surface"),
        new("matddns", "Matddns", "DynDNS client with failover", Infrastructure, "#204db6", "globe", "Matddns",
            FoundAccent: "#4f8cff", LogoColor: "#4f8cff", Port: 4060, CssPrefix: "dt-", TokenScheme: "--accent, --panel"),
        new("matsmtp", "MatSMTP", "SMTP relay", Infrastructure, "#f5b800", "mail", "MatSMTP",
            FoundAccent: "#e8a200", LogoColor: "#e8a200", OnAccent: "#0b1020", AccentText: "#8a6100", Port: 2525, CssPrefix: "mat-", TokenScheme: "--mat-*",
            Notes: "New app (2026-10-19): the mail relay of the family, one of the engines of Mattiverse. Sun yellow, so the text on it is dark (like Matarchive) and its links are a dark amber. Its own logo is amber #e8a200 with dark ink; it takes #f5b800 with its next copy of the toolkit."),
        new("matai", "MatAi", "The AI engine of the Mat family", Infrastructure, "#a21caf", "sparkles", "MatAi",
            FoundAccent: "#a21caf", LogoColor: "#a21caf", Port: 2310, CssPrefix: "mat-, ai-", TokenScheme: "--mat-*",
            Notes: "New app (2026-11-28): the AI gateway of the family (OpenAI-compatible, policies, chat; provides ai.openai), on MatUi from the start. Deep orchid, white text 6.3:1; close to MatDrive (0.40) but kept: it is the colour of its logo, two sparkles."),
        new("matgate", "MatGate", "One login for your home network", Infrastructure, "#0a7d57", "shield", "MatGate",
            Port: 8088, Notes: "No stylesheet of its own in the repository (the UI comes from Apache Guacamole), so the accent is a proposal."),
        new("matbu", "MatBu", "Backup and sync", Infrastructure, "#0b7f8a", "archive", "MatBu",
            FoundAccent: "#0b7f8a", LogoColor: "#0b7f8a", CssPrefix: "(none)", TokenScheme: "--teal, --ink, --card",
            Notes: "Light theme uses #297c73 for the teal, dark theme #0b7f8a."),
        new("matarchive", "Matarchive", "Backup and sync jobs", Infrastructure, "#14b8a6", "archive", "Matarchive",
            FoundAccent: "#14b8a6", OnAccent: "#0b1020", AccentText: "#128477", CssPrefix: "(none)", TokenScheme: "--accent, --panel",
            Notes: "Only a dark theme. The accent is light, so text on it is dark."),

        new("matmail", "MatMail", "Mail gateway with a web mail client", Productivity, "#475569", "mail-m", "MatMail",
            FoundAccent: "#475569", LogoColor: "#475569", Port: 9933, CssPrefix: "mm-", TokenScheme: "--color-*",
            Notes: "The accent is slate, the colour MatMail started with (user-selectable), and the logo follows it. The app icon is an envelope whose flap is an M, with a seal and a stamp in warm colours."),
        new("matpaper", "MatPaper", "Document management system", Productivity, "#268538", "paperclip", "MatPaper",
            FoundAccent: "#2f9e44", LogoColor: "#268538", Port: 4994, CssPrefix: "mp-", TokenScheme: "--color-*",
            Notes: "Has schemes (standard, paper, contrast, black) and a user-selectable accent. Green darkened for white text."),
        new("matdo", "MatDo", "Tasks and projects", Productivity, "#d03d33", "list-checks", "Matdo",
            FoundAccent: "#d03d33", LogoColor: "#d03d33", Port: 6006, CssPrefix: "mat-, md-", TokenScheme: "--mat-*",
            Notes: "Rewritten (2026-10) on MatUi. Its red is close to Todoist's, a little darker and warmer, so white text on it passes AA. Its logo is a short checklist (two checks, two lines) on the red tile."),
        new("matfile", "MatFile", "File explorer for your NAS", Productivity, "#3472d8", "hard-drive", "MatFile",
            FoundAccent: "#3b82f6", LogoColor: "#3b82f6", Port: 2222, CssPrefix: "mf-, mfx-", TokenScheme: "--mf-*"),
        new("matdrive", "MatDrive", "Files in the browser: drives, sharing, versions, WebDAV", Productivity, "#8e24aa", "folder", "MatDrive",
            Port: 4810, CssPrefix: "md-", Notes: "The drive of the family (like the cloud drives people know) with the storage locations of MatFile; opens office files in MatOffice."),
        new("matoffice", "MatOffice", "Office in the browser: Docs, Sheets, Slides, Base", Productivity, "#205a8e", "file-text", "MatOffice",
            Port: 4820, CssPrefix: "mo-", Notes: "Four editors in one app (documents, spreadsheets, presentations, databases); the editors are its special UI, each with the colour of its app."),
        new("matcloud", "MatCloud", "The cloud of the Thix apps: clipboard, notes and settings on every device", Productivity, "#0369a1", "cloud", "MatCloud",
            Port: 4950, CssPrefix: "mc-", TokenScheme: "--mat-*",
            Notes: "New app (2026-11-17): the cloud of the Thix desktop apps (it replaced ThixClip.Cloud). A platform with app modules (ThixClip: the clipboard history) and a general sync for every other app. Sky blue, white text 5.9:1; its logo is a white cloud with two arrows on the flat accent tile."),
        new("matvote", "MatVote", "Polls, surveys and random draws through an anonymous link", Productivity, "#c2189b", "vote", "MatVote",
            FoundAccent: "#c2189b", LogoColor: "#c2189b", Port: 7083, CssPrefix: "mv-", TokenScheme: "--mat-*",
            Notes: "New app (2026-12-01): polls, surveys and random draws that anyone answers through an anonymous link, on MatUi from the start. Magenta, white text 5.4:1, 0.76 from MatAi (the nearest); in dark mode its links are #f57ad6. Its logo is a ballot box with a card and a check on the flat accent tile."),
        new("matcms", "MatCMS", "Block-based CMS for websites", Productivity, "#2563eb", "template", "MatCMS",
            FoundAccent: "#2563eb", LogoColor: "#3b82f6", Port: 9101, CssPrefix: "el-, le-, admin-", TokenScheme: "--accent, --bg, --surface",
            Notes: "MatCMS Cloud (9100) shares the admin shell."),
        new("matgit", "MatGit", "Git server: repositories, issues, pull requests and organizations", Productivity, "#7c5a00", "commit-graph", "MatGit",
            FoundAccent: "#7c5a00", LogoColor: "#7c5a00", Port: 7084, CssPrefix: "mat-, mg-", TokenScheme: "--mat-*",
            Notes: "New app (2026-11-30): the Git server of the family (git over HTTP and SSH on 7022, issues, pull requests, webhooks, a Gitea-compatible API), on MatUi from the start. Bronze, white text 6.3:1; its first rust #9c3d12 was 0.19 from Matcad. Its logo is a commit graph on the flat accent tile."),
        new("matroom", "MatRoom", "Room planner in 2D and 3D with AI", Productivity, "#8b5e3c", "floor-plan", "MatRoom",
            FoundAccent: "#8b5e3c", LogoColor: "#8b5e3c", Port: 7081, CssPrefix: "mr-", TokenScheme: "--mat-*",
            Notes: "New app (2026-12-06): a room planner in 2D and 3D with AI, an alternative to 4Plan, on MatUi from the start; the first app that consumes ai.openai. Walnut, white text 5.6:1, 0.56 from MatGit (the nearest); in dark mode its links are #e0b48c. Its logo is a floor plan with a door on the accent tile."),

        new("matmon", "Matmon", "Monitoring for your services", Data, "#295cff", "activity", "Matmon",
            FoundAccent: "#295cff", LogoColor: "#1b86d0", Port: 8099, CssPrefix: "(feature names)", TokenScheme: "--matmon-*",
            Notes: "A logo with a teal-to-blue gradient; the UI is blue."),
        new("matstat", "Matstat", "Data integration, statistics and reporting", Data, "#4338ca", "bar-chart", "Matstat",
            FoundAccent: "#4338ca", CssPrefix: "mat-", TokenScheme: "--mat-*"),
        new("msbi", "msBi", "Self-hosted business intelligence", Data, "#6d5df6", "layers", "msBi",
            FoundAccent: "#6d5df6", Port: 2442, CssPrefix: "ms-", TokenScheme: "--ms-accent + Bootstrap"),

        new("matbiz", "MatBiz", "Modular ERP", Business, "#17b0a7", "briefcase", "MatBiz", OnAccent: "#0b1020", AccentText: "#0a7570",
            FoundAccent: "#17b0a7", Port: 2501, CssPrefix: "mat-, biz-", TokenScheme: "--mat-*",
            Notes: "Rebuilt (2026-12) on MatUi as a package. The accent is light, so text on it is dark and links use a darker shade."),
        new("schulio", "Schulio", "School registration for parents and schools", Business, "#2d5fb8", "book", "Schulio",
            FoundAccent: "#2d5fb8", Port: 8020, CssPrefix: "admin-, ui-", TokenScheme: "--ui-*, --schulio-*",
            Notes: "Only the administration uses MatUi (compact). The parent area and the school pages keep their own CSS: every school brings four colours of its own and a top navigation."),

        new("matsplit", "MatSplit", "Shared expenses for trips and flats", Home, "#bf5610", "dollar", "MatSplit",
            FoundAccent: "#ef6c14", LogoColor: "#e4570a", Port: 4774, CssPrefix: "ms-", TokenScheme: "--ms-*",
            Notes: "Warm palette. Orange darkened for white text."),
        new("mattrakr", "MatTrakr", "Movies, series and books", Home, "#6c5ce7", "progress-play", "MatTrakr",
            FoundAccent: "#6c5ce7", Port: 9242, CssPrefix: "mt-", TokenScheme: "--mt-*"),
        new("matplay", "MatPlay", "Scorekeeper for game nights", Home, "#00819b", "gamepad", "MatPlay",
            FoundAccent: "#0099b8", LogoColor: "#00e5ff", Port: 4664, CssPrefix: "mp-", TokenScheme: "--primary, --panel",
            Notes: "Neon look in dark mode (cyan, pink, lime). Cyan darkened for white text."),
        new("matlan", "Matlan", "Language practice", Home, "#418251", "message-square", "Matlan",
            FoundAccent: "#4d9b61", CssPrefix: "(none)", TokenScheme: "--accent, --panel"),
    ];

    public static MatApp? Get(string id) => All.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
}

/// <summary>An accent a user can choose in the settings of any app (the same ten as in Matdo, plus their contrast-checked values).</summary>
public sealed record AccentPreset(string Id, string Name, string Value);

public static class AccentPresets
{
    public static IReadOnlyList<AccentPreset> All { get; } =
    [
        new("purple", "Purple", "#8300bc"),
        new("indigo", "Indigo", "#3f51b5"),
        new("ocean", "Ocean", "#1a73e8"),
        new("teal", "Teal", "#008578"),
        new("forest", "Forest", "#1c863a"),
        new("gold", "Gold", "#966d07"),
        new("sunset", "Sunset", "#ca4c09"),
        new("red", "Red", "#cb4538"),
        new("berry", "Berry", "#c2185b"),
        new("graphite", "Graphite", "#546e7a"),
    ];
}
