namespace MatDesign.Web.Services;

/// <summary>
/// What an app needs in which people work in several things at once: the open things as tabs in the header bar (SHELL-21), the button that folds the menu to its icons (SHELL-22),
/// the user's own things as a tree in the menu (LIST-17), rows with a tile and quiet actions (LIST-09), and the divider with a word.
/// </summary>
internal static class WorkAreaComponents
{
    private static string I(string name, string? extraClass = null) => ComponentCatalog.Icon(name, extraClass);

    /// <summary>A tab: its icon, its name, its state (a tone and the words for it) and its X.</summary>
    private static string Tab(string id, string icon, string title, string? tone = null, string? state = null, bool active = false)
        => $"""
            <div class="mat-worktab{(active ? " is-active" : string.Empty)}" role="presentation">
              <button type="button" class="mat-worktab__main" role="tab" id="{id}" aria-controls="{id}-panel" aria-selected="{(active ? "true" : "false")}">{I(icon)}<span class="mat-worktab__title">{title}</span>{(tone is null ? string.Empty : $"<span class=\"mat-worktab__state mat-worktab__state--{tone}\"><span class=\"mat-sr-only\">, {state}</span></span>")}</button>
              <button type="button" class="mat-worktab__close" tabindex="-1" aria-label="Close {title}">{I("x")}</button>
            </div>
            """;

    private static string Panel(string id, string text, bool active = false)
        => $"""<div class="mat-card" role="tabpanel" id="{id}-panel" aria-labelledby="{id}"{(active ? string.Empty : " hidden")}><div class="mat-card__body">{text}</div></div>""";

    private static string Tool(string icon, string label)
        => $"""<button type="button" class="mat-btn mat-btn--ghost mat-btn--icon" aria-label="{label}" data-tip="{label}">{I(icon)}</button>""";

    private static string FoldButton
        => $"""<button type="button" class="mat-btn mat-btn--ghost mat-btn--icon mat-topbar__fold" data-nav-fold aria-label="Menu" aria-expanded="true">{I("sidebar")}</button>""";

    private static string TreeItem(string name, string icon, string more = "", string attributes = "")
        => $"""<li class="mat-tree__item"{attributes}><div class="mat-tree__row"><span class="mat-tree__icon">{I(icon)}</span><span class="mat-tree__label">{name}</span>{more}</div></li>""";

    private static string Row(string name, string detail, string icon, string colour, string place, string last)
        => $"""
            <tr>
              <td data-label="Name"><div class="mat-table__name"><span class="mat-item__tile" data-colour="{colour}">{I(icon)}</span><span><a href="#">{name}</a><small>{detail}</small></span></div></td>
              <td data-label="Folder">{place}</td>
              <td data-label="Last used" class="mat-muted">{last}</td>
              <td class="mat-table__cell-actions"><div class="mat-table__actions mat-table__actions--quiet">{SmallAction("external", "Open " + name + " in a new window", "New window")}{SmallAction("edit", "Edit " + name, "Edit")}</div></td>
            </tr>
            """;

    private static string SmallAction(string icon, string name, string tip)
        => $"""<button type="button" class="mat-btn mat-btn--ghost mat-btn--icon mat-btn--sm" aria-label="{name}" data-tip="{tip}">{I(icon)}</button>""";

    public static IReadOnlyList<ComponentDoc> All { get; } =
    [
        new("worktabs", "Open things as tabs", "Navigation", "layers",
            "Documents, connections or terminals that stay open while the user goes from one to the other: tabs in the header bar, with the state of each, an X, a button for one more and the tools of the one in front.",
            ["SHELL-21", "SHELL-17", "SHELL-08", "COLOR-04", "A11Y-02", "A11Y-09", "MOBILE-04"],
            [
                new("Connections, with their tools", $"""
                    <header class="mat-topbar mat-topbar--tabs">
                      {FoldButton}
                      <div class="mat-worktabs" role="tablist" aria-label="Open connections" data-worktabs>
                        <div class="mat-worktab mat-worktab--fixed" role="presentation">
                          <button type="button" class="mat-worktab__main" role="tab" id="wt-start" aria-controls="wt-start-panel" aria-selected="false">{I("home")}<span class="mat-worktab__title">Start</span></button>
                        </div>
                        {Tab("wt-web", "server", "web-server", "ok", "connected", active: true)}
                        {Tab("wt-office", "monitor", "Office PC", "busy", "connecting")}
                        {Tab("wt-backup", "terminal", "backup-store", "error", "connection lost")}
                      </div>
                      <button type="button" class="mat-btn mat-btn--ghost mat-btn--icon" aria-label="New connection" data-tip="New connection">{I("plus")}</button>
                      <div class="mat-topbar__tools" role="toolbar" aria-label="web-server">
                        {Tool("copy", "Copy")}
                        {Tool("upload", "Send a file")}
                        <span class="mat-topbar__sep" aria-hidden="true"></span>
                        {Tool("keyboard", "Keys")}
                        {Tool("power", "Disconnect")}
                      </div>
                    </header>
                    <div class="mat-stack">
                      {Panel("wt-start", "The start page: everything that can be opened.")}
                      {Panel("wt-web", "The session on web-server.", active: true)}
                      {Panel("wt-office", "The session on Office PC.")}
                      {Panel("wt-backup", "The session on backup-store.")}
                    </div>
                    """, "The start page is the first tab and has no X (`mat-worktab--fixed`). The dot after a name is the state of that connection and carries its words for screen readers. Choose a tab, close one with its X, a middle click or Delete: its neighbour comes to the front.", Frame: "bar"),
                new("Documents, one not saved", $"""
                    <header class="mat-topbar mat-topbar--tabs">
                      <div class="mat-worktabs" role="tablist" aria-label="Open documents" data-worktabs>
                        {Tab("wt-report", "file-text", "Quarterly report", "warn", "not saved", active: true)}
                        {Tab("wt-plan", "file-text", "Project plan for the move to the new office in spring")}
                        {Tab("wt-notes", "file-text", "Notes")}
                      </div>
                      <button type="button" class="mat-btn mat-btn--ghost mat-btn--icon" aria-label="New document" data-tip="New document">{I("plus")}</button>
                      <div class="mat-topbar__actions">
                        {Tool("search", "Search")}
                        {Tool("bell", "Notifications")}
                      </div>
                    </header>
                    <div class="mat-stack">
                      {Panel("wt-report", "The report, with a change that is not saved.", active: true)}
                      {Panel("wt-plan", "The project plan.")}
                      {Panel("wt-notes", "The notes.")}
                    </div>
                    """, "A long name ends in dots; the tabs shrink to a least width, then the strip scrolls (a mouse wheel moves it sideways) and the plus stays beside it. The icons of the whole app keep their place at the right end (SHELL-17).", Frame: "bar"),
                new("Tabs that are pages", $"""
                    <header class="mat-topbar mat-topbar--tabs">
                      <nav class="mat-worktabs" aria-label="Open projects" data-worktabs>
                        <div class="mat-worktab is-active"><a class="mat-worktab__main" href="#" aria-current="page">{I("folder")}<span class="mat-worktab__title">Website</span></a><button type="button" class="mat-worktab__close" aria-label="Close Website">{I("x")}</button></div>
                        <div class="mat-worktab"><a class="mat-worktab__main" href="#">{I("folder")}<span class="mat-worktab__title">Shop</span></a><button type="button" class="mat-worktab__close" aria-label="Close Shop">{I("x")}</button></div>
                      </nav>
                    </header>
                    """, "Where every open thing is a page of its own the tabs are links in a `nav`, the current one with `aria-current`. The server draws the strip; the script only takes the X, the middle click and the keys.", Frame: "bar"),
            ],
            [
                "One tab stop: the arrow keys, Home and End walk along the strip, Enter or Space opens a tab, Delete closes it. Walking over a tab does not open it, because opening can be a session or a large document.",
                "The page hears `mat:worktab-select` and `mat:worktab-close` with `{ tab, panel }` and can cancel both: to ask before something unsaved is closed, call `preventDefault()`, ask, then `MatUi.worktabs.close(tab)`.",
                "A tab that the page adds is markup like the others, followed by `MatUi.refresh()`; `MatUi.worktabs.select(tab)` brings it to the front.",
                "Tones of the state: ok, warn, error, busy (it pulses, not with reduced motion). The words for it stand inside the dot, for screen readers.",
                "`mat-topbar__tools` holds what the thing in front can do, in groups with `mat-topbar__sep` between them. On a phone put them behind one icon that opens a menu.",
                "For the parts of one page use the tabs of the page (`mat-tabs`), not these.",
            ]),

        new("divider", "Divider", "Content", "minus",
            "A line between two parts, or a word between two ways to do the same.",
            ["COLOR-04", "A11Y-01"],
            [
                new("A line", """
                    <div>
                      <p>What you see first.</p>
                      <hr class="mat-divider" />
                      <p>What comes after it.</p>
                    </div>
                    """, "An `hr`. Between the parts of a card or a form the headings do more than a line (FORM-02)."),
                new("With a word", $"""
                    <div class="mat-stack">
                      <button type="button" class="mat-btn mat-btn--primary mat-btn--block">{I("login")}<span>Sign in</span></button>
                      <div class="mat-divider mat-divider--text"><span>or</span></div>
                      <button type="button" class="mat-btn mat-btn--secondary mat-btn--block">{I("key")}<span>Sign in with a passkey</span></button>
                    </div>
                    """, "Between the usual way and another one, above all on a sign-in page. A `div` with the word in it, so a screen reader reads the word."),
            ],
            []),
    ];

    /// <summary>What these pieces add to components that stand elsewhere in the catalogue.</summary>
    public static IReadOnlyList<ComponentExtension> Extensions { get; } =
    [
        new("navmenu",
            [
                new("The user's own things as a tree", $"""
                    <nav class="mat-nav__scroll" aria-label="Demo menu with a tree">
                      <ul class="mat-nav__list">
                        <li><a class="mat-nav__item is-active" href="#" aria-current="page">{I("server")}<span>All servers</span><span class="mat-nav__badge mat-nav__badge--plain">5<span class="mat-sr-only"> servers</span></span></a></li>
                        <li><a class="mat-nav__item" href="#">{I("key")}<span>Keys</span></a></li>
                      </ul>
                      <div class="mat-nav__find">
                        <div class="mat-input-icon">{I("search")}<input class="mat-input mat-input--sm" type="search" id="servers-find" placeholder="Find a server" aria-label="Find a server" autocomplete="off" data-tree-filter="servers-tree" /></div>
                      </div>
                      <ul class="mat-tree mat-tree--nav" id="servers-tree" data-tree data-tree-key="demo-nav" aria-label="Servers">
                        <li class="mat-tree__item" data-expanded>
                          <div class="mat-tree__row"><span class="mat-tree__icon mat-tree__icon--folder">{I("folder")}{I("folder-open")}</span><span class="mat-tree__label">Customers</span><span class="mat-badge mat-badge--soft mat-tree__count">2</span></div>
                          <ul class="mat-tree__group">
                            {TreeItem("web-server", "server", """<span class="mat-nav__badge mat-nav__badge--dot mat-nav__badge--ok"><span class="mat-sr-only">connected</span></span>""")}
                            {TreeItem("shop-server", "server")}
                          </ul>
                        </li>
                        <li class="mat-tree__item">
                          <div class="mat-tree__row"><span class="mat-tree__icon mat-tree__icon--folder">{I("folder")}{I("folder-open")}</span><span class="mat-tree__label">Office</span><span class="mat-badge mat-badge--soft mat-tree__count">2</span></div>
                          <ul class="mat-tree__group">
                            {TreeItem("Office PC", "monitor")}
                            {TreeItem("backup-store", "terminal")}
                          </ul>
                        </li>
                        {TreeItem("router", "network")}
                      </ul>
                    </nav>
                    """, "Folders the user made (servers, notebooks, projects) stand below the items of the app: a search field (`mat-nav__find`) and a tree (`mat-tree--nav`) in the same rows as the items, with the chevron at the end. The keys, the filter and what is remembered are those of the tree view (LIST-17).", Frame: "menu"),
            ],
            [
                "The menu can be folded to its icons (SHELL-22): a button with `data-nav-fold` in the header bar, `data-nav=\"rail\"` on `<html>`. See it at work on the page Shell.",
            ],
            Rules: ["LIST-17", "SHELL-22"]),

        new("topbar",
            [
                new("The button that folds the menu", $"""
                    <header class="mat-topbar">
                      {FoldButton}
                      <nav class="mat-crumbs" aria-label="Breadcrumb">
                        <ol><li><a href="#">Projects</a></li><li aria-current="page">Website</li></ol>
                      </nav>
                    </header>
                    """, "At the start of the bar, where the burger stands on a phone (below 901 px the burger takes its place). It folds the menu to its icons and back (SHELL-22); on this page it folds the menu of this site.", Frame: "bar"),
            ],
            ["`mat-topbar__fold` with `data-nav-fold`: the script keeps `aria-expanded` in step and remembers the choice per app."],
            Rules: ["SHELL-22", "SHELL-21"]),

        new("table",
            [
                new("A tile, two lines and quiet actions", $"""
                    <div class="mat-table-wrap">
                      <table class="mat-table">
                        <caption class="mat-sr-only">Servers</caption>
                        <thead><tr><th scope="col">Name</th><th scope="col">Folder</th><th scope="col">Last used</th><th scope="col"><span class="mat-sr-only">Actions</span></th></tr></thead>
                        <tbody>
                          {Row("web-server", "root@10.0.0.12", "terminal", "#0e7490", "Customers", "Today, 09:12")}
                          {Row("Office PC", "office.example.org", "monitor", "#1d4ed8", "Office", "Yesterday")}
                          {Row("backup-store", "10.0.0.40:5900", "archive", "#7c3aed", "Office", "2026-10-02")}
                        </tbody>
                      </table>
                    </div>
                    """, "The tile (`mat-item__tile`) says what kind of thing a row is; `data-colour` tints it with a colour of its own (COLOR-10). A `small` is the second line of the name. `mat-table__actions--quiet` shows the actions on the row the mouse is on or the focus is in; a touch screen always shows them."),
            ],
            ["Quiet actions keep their room, so nothing moves when they appear; what a row is mostly opened for stays on its name (LIST-09)."],
            Rules: ["COLOR-10"]),
    ];
}
