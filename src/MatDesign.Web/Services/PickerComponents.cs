namespace MatDesign.Web.Services;

/// <summary>
/// The pickers (FORM-15): a select with pictures, descriptions and tags, a date and a period, a time and a time range, a colour. They are fields that
/// are filled in a panel; on a phone the panel is full screen. The real input inside holds the value in a fixed format. The calendar that is always shown and
/// the appointment picker (a day and a time to book) are FORM-18.
/// </summary>
internal static class PickerComponents
{
    private static string I(string name, string? extraClass = null) => ComponentCatalog.Icon(name, extraClass);

    private static string Tile(string icon) => "<span class=\"mat-picker__img\" aria-hidden=\"true\">" + I(icon) + "</span>";

    /// <summary>An option of a select: a tile with an icon, a name, a description and tags (a tag that starts with ! is the accent pill).</summary>
    private static string Option(string value, string icon, string name, string description, params string[] tags)
    {
        var tagHtml = tags.Length == 0
            ? string.Empty
            : "<span class=\"mat-picker__tags\">" + string.Concat(tags.Select(t => t.StartsWith('!') ? "<span class=\"mat-pill mat-pill--accent\">" + t[1..] + "</span>" : "<span class=\"mat-tag\">" + t + "</span>")) + "</span>";
        return "<button type=\"button\" class=\"mat-picker__option\" data-value=\"" + value + "\">" + Tile(icon) +
               "<span class=\"mat-picker__text\"><span class=\"mat-picker__name\">" + name + "</span><span class=\"mat-picker__desc\">" + description + "</span>" + tagHtml + "</span></button>";
    }

    /// <summary>A plain option of a list of checks: just a label (a key in lower case and digits, so that the posted value stays simple).</summary>
    private static string Check(string value, string label, bool disabled = false)
        => "<button type=\"button\" class=\"mat-picker__option\" data-value=\"" + value + "\"" + (disabled ? " disabled" : string.Empty) + ">" + label + "</button>";

    /// <summary>The options of a list of checks, one per line, indented by the given number of spaces (so that the code shown beside the example lines up). An option that starts with ! cannot be chosen.</summary>
    private static string Checks(int indent, params (string Value, string Label)[] options)
        => string.Join("\n", options.Select((o, i) => (i == 0 ? string.Empty : new string(' ', indent)) + Check(o.Value, o.Label.TrimStart('!'), o.Label.StartsWith('!'))));

    private static string Days(int indent) => Checks(indent, ("mon", "Monday"), ("tue", "Tuesday"), ("wed", "Wednesday"), ("thu", "Thursday"), ("fri", "Friday"), ("sat", "Saturday"), ("sun", "Sunday"));

    private static string Countries(int indent) => Checks(indent, ("at", "Austria"), ("be", "Belgium"), ("dk", "Denmark"), ("fr", "France"), ("de", "Germany"), ("it", "Italy"), ("nl", "Netherlands"),
        ("pl", "Poland"), ("es", "Spain"), ("se", "Sweden"), ("ch", "Switzerland"));

    private static string Channels(int indent) => Checks(indent, ("mail", "E-mail"), ("push", "Push message"), ("sms", "!Text message (not available)"), ("chat", "Chat"));

    /// <summary>An option that is only words: a name and, if there is one, a line under it and a colour (a dot before the name). It is what the script makes of an option that is created.</summary>
    private static string Plain(string value, string name, string? description = null, string? colour = null)
        => "<button type=\"button\" class=\"mat-picker__option\" data-value=\"" + value + "\"" + (colour is null ? string.Empty : " data-colour=\"" + colour + "\"") +
           "><span class=\"mat-picker__text\"><span class=\"mat-picker__name\">" + name + "</span>" +
           (description is null ? string.Empty : "<span class=\"mat-picker__desc\">" + description + "</span>") + "</span></button>";

    public static IReadOnlyList<ComponentDoc> All { get; } =
    [
        new("rich-select", "Select with pictures and tags", "Forms", "tag",
            "A choice where the options need more than a word: a picture, a title, a description and tags. One choice or several, with a search for a long list.",
            ["FORM-15", "DIALOG-03", "A11Y-02", "FORM-03", "FORM-16"],
            [
                new("A choice with a picture, a description and tags", $"""
                    <div class="mat-field">
                      <label class="mat-label" for="pk-plan">Plan</label>
                      <div class="mat-picker" data-picker="select" data-placeholder="Choose a plan">
                        <input class="mat-picker__input" id="pk-plan" name="plan" value="team" />
                        <div class="mat-picker__options" hidden>
                    {Option("free", "user", "Free", "One person, one app, no backups.", "1 user")}
                    {Option("team", "users", "Team", "Shared apps, daily backups and a domain of your own.", "!Popular", "10 users", "Backups")}
                    {Option("business", "briefcase", "Business", "Single sign-on, audit log and priority support.", "Unlimited users", "Audit log")}
                        </div>
                      </div>
                      <span class="mat-hint">The picture, title and tags of the choice stay visible in the field.</span>
                    </div>
                    """, "Open it with a click, Enter, Space or the arrow keys; the arrow keys move between the options, Enter or a click chooses and Escape closes. Tabs and pills are the toolkit's own (`mat-pill`, `mat-tag`)."),
                new("Several choices, with a search and a button that clears", $"""
                    <div class="mat-field">
                      <label class="mat-label" for="pk-apps">Apps in this stack</label>
                      <div class="mat-picker" data-picker="select" data-multiple data-search data-clearable data-placeholder="Choose apps">
                        <input class="mat-picker__input" id="pk-apps" name="apps" value="mail, files" />
                        <div class="mat-picker__options" hidden>
                    {Option("mail", "mail", "Mail", "Mailboxes, aliases and a webmail.", "Needs a domain")}
                    {Option("files", "folder", "Files", "Files and shares for the family.", "Backups")}
                    {Option("calendar", "calendar", "Calendar", "Appointments and tasks that sync with a phone.")}
                    {Option("chat", "message-square", "Chat", "Rooms and direct messages.", "Needs a domain")}
                    {Option("photos", "image", "Photos", "Albums, with faces and places kept on your server.", "Backups", "Large")}
                    {Option("notes", "edit", "Notes", "Short notes that you find again.")}
                        </div>
                      </div>
                      <span class="mat-hint">One value: the chosen keys, joined by a comma (<code>data-sep</code> changes the separator).</span>
                    </div>
                    """, "The list stays open while you choose; more than two choices show their count (see Dropdown with checkboxes for plain entries and a row that ticks them all). The search finds words in the title, the description and the tags. Done closes the panel (the check boxes are drawn, so the option stays one button)."),
                new("In a form: required, with the message at the field", $"""
                    <form class="mat-form" method="get" action="/Components/rich-select" novalidate>
                      <div class="mat-field">
                        <label class="mat-label" for="pk-req">Server <span class="mat-req" aria-hidden="true">*</span></label>
                        <div class="mat-picker" data-picker="select" data-placeholder="Choose a server">
                          <input class="mat-picker__input" id="pk-req" name="server" required data-msg-required="Please choose a server." />
                          <div class="mat-picker__options" hidden>
                    {Option("home", "home", "Home server", "In the cupboard, 100 Mbit up.", "Free")}
                    {Option("vps", "cloud", "Rented server", "Always on, 1 Gbit, 4 euros a month.", "!Recommended")}
                          </div>
                        </div>
                        <span class="mat-error" aria-live="polite"></span>
                      </div>
                      <div class="mat-btn-row"><button type="submit" class="mat-btn mat-btn--primary">{I("check")}<span>Continue</span></button></div>
                    </form>
                    """, "Press Continue with nothing chosen: the message appears under the field, the field is marked and the focus goes to its button."),
                new("Create what is missing", $"""
                    <div class="mat-field">
                      <label class="mat-label" for="pk-create">Project</label>
                      <div class="mat-picker" data-picker="select" data-create-url="/api/demo/create" data-placeholder="Choose or create a project">
                        <input class="mat-picker__input" id="pk-create" name="project" value="" />
                        <div class="mat-picker__options" hidden>
                    {Plain("website", "Website", "The pages of the shop.", "#2563eb")}
                    {Plain("app", "Mobile app", null, "#16a34a")}
                    {Plain("backoffice", "Back office", "Accounting and orders.", "#d97706")}
                        </div>
                      </div>
                      <span class="mat-hint">Type a name that is not in the list: the first row creates it. <code>error</code> is refused on purpose, to show the message.</span>
                    </div>
                    """, "With `data-create-url` the panel always has the search field. While the text is not the name of an option (any case) the first row is Create and the name; it posts `name=…` and takes `{ value, name, description }` as the new option, which is chosen. Enter creates where nothing matches. A refusal keeps the panel open and says why under the search field."),
                new("Suggestions, and a name that creates", $"""
                    <div class="mat-field">
                      <label class="mat-label" for="pk-suggest">Tags</label>
                      <div class="mat-picker" data-picker="select" data-multiple data-create-url="/api/demo/create" data-suggest-url="/api/demo/suggest?set=tags" data-placeholder="Choose tags">
                        <input class="mat-picker__input" id="pk-suggest" name="tags" value="" />
                        <div class="mat-picker__options" hidden>
                    {Plain("finance", "Finance")}
                    {Plain("contracts", "Contracts")}
                    {Plain("family", "Family")}
                    {Plain("network", "Network")}
                    {Plain("work", "Work")}
                        </div>
                      </div>
                      <span class="mat-hint">Nothing is chosen, so the field counts the suggestions. They are asked for when the panel opens first.</span>
                    </div>
                    """, "`data-suggest-url` answers `{ \"items\": [ { \"value\": \"finance\" }, { \"name\": \"Invoices 2026\" } ] }`: a value is an option that is there, a name that is not an option creates it (with `data-create-url`). They stand under Suggestions, above All, until something is chosen or searched."),
                new("Suggestions only", $"""
                    <div class="mat-field">
                      <label class="mat-label" for="pk-folder">Folder</label>
                      <div class="mat-picker" data-picker="select" data-suggest-url="/api/demo/suggest?set=folders" data-placeholder="Choose a folder">
                        <input class="mat-picker__input" id="pk-folder" name="folder" value="" />
                        <div class="mat-picker__options" hidden>
                    {Plain("documents", "Documents", "Letters, contracts, invoices.")}
                    {Plain("photos", "Photos", "Scans of pictures.")}
                    {Plain("receipts", "Receipts")}
                    {Plain("manuals", "Manuals")}
                        </div>
                      </div>
                      <span class="mat-hint">Without <code>data-create-url</code> only options that are there can be suggested.</span>
                    </div>
                    """),
                new("A list too long for the page: searched on the server", $"""
                    <div class="mat-field">
                      <label class="mat-label" for="pk-person">Person</label>
                      <div class="mat-picker" data-picker="select" data-source-url="/api/demo/people" data-clearable data-placeholder="Choose a person">
                        <input class="mat-picker__input" id="pk-person" name="person" value="u7" />
                        <div class="mat-picker__options" hidden>
                    {Plain("u7", "Hannes Albers", "hannes.albers@example.com")}
                        </div>
                      </div>
                      <span class="mat-hint">2400 people; the page carries only the one that is chosen.</span>
                    </div>
                    """, "`data-source-url` (FORM-25) asks `GET /api/demo/people?q=<text>&page=<n>` when the panel opens and as the text changes, and takes `{ items: [ { value, name, description } ], more, total }`. Show more appends the next page; the line under the list says how much of how many is shown."),
                new("Both, in a form: required, with the message at the field", $"""
                    <form class="mat-form" method="get" action="/Components/rich-select" novalidate>
                      <div class="mat-field">
                        <label class="mat-label" for="pk-corr">Correspondent <span class="mat-req" aria-hidden="true">*</span></label>
                        <div class="mat-picker" data-picker="select" data-create-url="/api/demo/create" data-create-label="Create correspondent &quot;{"{0}"}&quot;" data-suggest-url="/api/demo/suggest?set=tags" data-placeholder="Choose a correspondent">
                          <input class="mat-picker__input" id="pk-corr" name="correspondent" required data-msg-required="Please choose or create a correspondent." />
                          <div class="mat-picker__options" hidden>
                    {Plain("finance", "Finance", "The bank and the tax office.")}
                    {Plain("contracts", "Contracts")}
                    {Plain("family", "Family")}
                          </div>
                        </div>
                        <span class="mat-error" aria-live="polite"></span>
                      </div>
                      <div class="mat-btn-row"><button type="submit" class="mat-btn mat-btn--primary">{I("check")}<span>Continue</span></button></div>
                    </form>
                    """, "`data-create-label` words the row for this field; `data-pk-create`, `-creating`, `-created`, `-createfailed`, `-createhint`, `-suggestions` and `-all` change the other texts, on the field or on `html`. The created option is a real option: the required message goes away and the change event fires."),
            ],
            [
                "An option is a button with `data-value`: an optional picture (`mat-picker__img`: an `img` with an empty `alt`, or an icon in a tile), a `mat-picker__name`, a `mat-picker__desc` and `mat-picker__tags`. The options sit in a `mat-picker__options` list that the script moves into the panel.",
                "The input holds the key of the option (`data-value`); with `data-multiple` it holds the keys joined by `data-sep` (default a comma and a space), so a field can change from one kind to the other without touching what it saved.",
                "`data-search` adds a search field to the panel (on a phone it is not focused at once, so the keyboard does not cover the options); `data-keywords` on an option adds words that the search finds but the list does not show.",
                "The label of the field names the button, and the button says what is chosen. On a phone the panel is full screen with an X at the top right (DIALOG-03).",
                "Create (FORM-16): `data-create-url` on the wrapper. The first row is Create and the typed text, while that is not the name of an option; choosing it posts the name and takes `{ value, name, description }` back. Only where creating is cheap and needs nothing but a name.",
                "A refusal (not 2xx, or no answer) keeps the panel open and writes the `error` of the answer, or a default text, under the search field, read aloud. While it runs the row is busy (`aria-busy`) and cannot be pressed twice; a success is announced in a live region.",
                "Suggestions (FORM-16): `data-suggest-url` is fetched with GET when the panel opens first with nothing chosen. They stand under Suggestions above All, never while searching or once a value is chosen; the closed field says \"3 suggestions\" in the colour of a link.",
                "A suggested value is that option; a suggested name that is not an option creates it (it needs `data-create-url`). From code: `MatUi.picker.set(wrapper, value)`, `.addOption(wrapper, { value, name, description, tags })` (made with `textContent`) and `.suggest(wrapper, items)`.",
                "An option with `data-colour=\"#2563eb\"` (COLOR-10) has a dot before its name, in the list and in the closed field; `addOption` and the answer of the create endpoint take `colour`.",
            ]),

        new("checkbox-select", "Dropdown with checkboxes", "Forms", "check-square",
            "A dropdown that holds a list of checkboxes: the user ticks as many entries as they like and the field says how many. With a row that ticks them all, and a search for a long list.",
            ["FORM-15", "FORM-03", "A11Y-02", "DIALOG-03", "COLOR-04"],
            [
                new("A dropdown with a list of checkboxes", $"""
                    <div class="mat-field">
                      <label class="mat-label" for="cbs-days">Days of the week</label>
                      <div class="mat-picker" data-picker="select" data-multiple data-select-all data-placeholder="Choose days">
                        <input class="mat-picker__input" id="cbs-days" name="days" value="mon, wed" />
                        <div class="mat-picker__options" hidden>
                          {Days(6)}
                        </div>
                      </div>
                      <span class="mat-hint">Posted as the ticked keys, joined by a comma: <code>mon, wed</code>.</span>
                    </div>
                    """, "The first row is Select all. Its box is empty, ticked or in between, and a click ticks everything or, when everything is ticked, takes it away. The field names one or two entries, counts three or more and says All selected when every one is. The list stays open while you choose; Done closes it."),
                new("With a search: Select all ticks what is shown", $"""
                    <div class="mat-field">
                      <label class="mat-label" for="cbs-countries">Countries</label>
                      <div class="mat-picker" data-picker="select" data-multiple data-select-all data-search data-clearable data-placeholder="Choose countries">
                        <input class="mat-picker__input" id="cbs-countries" name="countries" value="" />
                        <div class="mat-picker__options" hidden>
                          {Countries(6)}
                        </div>
                      </div>
                      <span class="mat-hint">Type <em>an</em>, tick Select all found, clear the search: only the countries that were shown are ticked.</span>
                    </div>
                    """, "Select all always means the entries that are shown: with a search it says Select all found and leaves the others as they are. Its box looks at the shown entries only, so it is ticked when all of them are, however many are ticked outside the search."),
                new("An entry that cannot be chosen", $"""
                    <div class="mat-field">
                      <label class="mat-label" for="cbs-channels">Tell me by</label>
                      <div class="mat-picker" data-picker="select" data-multiple data-select-all data-placeholder="Choose how">
                        <input class="mat-picker__input" id="cbs-channels" name="channels" value="mail" />
                        <div class="mat-picker__options" hidden>
                          {Channels(6)}
                        </div>
                      </div>
                    </div>
                    """, "A `disabled` entry is skipped by the arrow keys and by Select all; if it is ticked in the value it stays ticked. Space ticks and unticks the entry that has the focus, the arrow keys move, Home and End go to the first and the last row."),
                new("In a form: required, with the message at the field", $"""
                    <form class="mat-form" method="get" action="/Components/checkbox-select" novalidate>
                      <div class="mat-field">
                        <label class="mat-label" for="cbs-req">Days <span class="mat-req" aria-hidden="true">*</span></label>
                        <div class="mat-picker" data-picker="select" data-multiple data-select-all data-placeholder="Choose days">
                          <input class="mat-picker__input" id="cbs-req" name="open" required data-msg-required="Please choose at least one day." />
                          <div class="mat-picker__options" hidden>
                            {Days(8)}
                          </div>
                        </div>
                        <span class="mat-error" aria-live="polite"></span>
                      </div>
                      <div class="mat-btn-row"><button type="submit" class="mat-btn mat-btn--primary">{I("check")}<span>Continue</span></button></div>
                    </form>
                    """, "Press Continue with nothing ticked: the message appears under the field, the field is marked and the focus goes to its button."),
            ],
            [
                "It is the select picker of the rich select with `data-multiple`: it posts the keys of the ticked entries joined by `data-sep`. An entry can be plain: a button with `data-value` and a label, no picture and no description.",
                "`data-select-all` adds the first row, a checkbox (`role=\"checkbox\"`, `aria-checked` true, false or mixed). It acts on the entries that are shown and can be chosen: a search narrows it, a disabled entry is left alone.",
                "The field names the entries when one or two are ticked, says \"3 selected\" from three on and \"All selected\" when every entry of a list of more than two is ticked. `data-pk-selectall`, `data-pk-allselected` and `data-pk-selectfound` on `html` change the texts.",
                "Keys: the arrow keys walk the rows (Select all, then the entries), Home and End go to the first and the last, Space or Enter ticks, Escape closes and gives the focus back to the field.",
                "The box in front of every entry is drawn, so the entry stays one button; ticked is a check mark and in between is a dash, never only a colour (COLOR-04).",
            ]),

        new("tag-input", "Tags", "Forms", "tag",
            "A field in which the user adds and removes tags as chips: free text, with suggestions, or only from a list. One value is posted: the tags joined by a comma.",
            ["FORM-15", "A11Y-02", "FORM-03", "COLOR-04"],
            [
                new("Free tags", """
                    <div class="mat-field">
                      <label class="mat-label" for="pk-tags">Tags</label>
                      <div class="mat-picker" data-picker="tags" data-placeholder="Add a tag">
                        <input class="mat-picker__input" id="pk-tags" name="tags" value="finance, urgent" />
                      </div>
                      <span class="mat-hint">Enter or a comma adds what you typed, Backspace removes the last tag, an X removes one.</span>
                    </div>
                    """, "Click into the field and type. Text that you paste is split at commas and line breaks, a tag that is there is not added twice, and what is typed when you leave the field becomes a tag, so that nothing is lost when the form is sent."),
                new("Suggestions and a limit", """
                    <div class="mat-field">
                      <label class="mat-label" for="pk-labels">Labels</label>
                      <div class="mat-picker" data-picker="tags" data-max="5" data-placeholder="Add a label">
                        <input class="mat-picker__input" id="pk-labels" name="labels" value="Mail" />
                        <div class="mat-picker__options" hidden>
                          <button type="button" class="mat-picker__option" data-value="Mail">Mail</button>
                          <button type="button" class="mat-picker__option" data-value="Files">Files</button>
                          <button type="button" class="mat-picker__option" data-value="Calendar">Calendar</button>
                          <button type="button" class="mat-picker__option" data-value="Photos">Photos</button>
                          <button type="button" class="mat-picker__option" data-value="Notes">Notes</button>
                          <button type="button" class="mat-picker__option" data-value="Backups">Backups</button>
                        </div>
                      </div>
                      <span class="mat-hint">At most five. Type to narrow the list, use the arrow keys and Enter, or click; any other text can be added too.</span>
                    </div>
                    """, "The options of the list are the suggestions (the same markup as the options of a select). A suggestion that is already a tag is not offered again, and a typed text that matches a suggestion takes its spelling."),
                new("Only from the list, required", $"""
                    <form class="mat-form" method="get" action="/Components/tag-input" novalidate>
                      <div class="mat-field">
                        <label class="mat-label" for="pk-topics">Topics <span class="mat-req" aria-hidden="true">*</span></label>
                        <div class="mat-picker" data-picker="tags" data-strict data-placeholder="Choose topics">
                          <input class="mat-picker__input" id="pk-topics" name="topics" required data-msg-required="Please add at least one topic." />
                          <div class="mat-picker__options" hidden>
                            <button type="button" class="mat-picker__option" data-value="News">News</button>
                            <button type="button" class="mat-picker__option" data-value="Security">Security</button>
                            <button type="button" class="mat-picker__option" data-value="Releases">Releases</button>
                            <button type="button" class="mat-picker__option" data-value="Tips">Tips</button>
                          </div>
                        </div>
                        <span class="mat-error" aria-live="polite"></span>
                      </div>
                      <div class="mat-btn-row"><button type="submit" class="mat-btn mat-btn--primary">{I("check")}<span>Continue</span></button></div>
                    </form>
                    """, "With data-strict only the suggestions can be added: text that is not one is refused with a message under the field. Press Continue with no topic: the message appears under the field and the focus goes into it."),
            ],
            [
                "The wrapper is `mat-picker` with `data-picker=\"tags\"` around the real input (`mat-picker__input`): it holds the tags joined by `data-sep` (default a comma and a space) and is what is validated and posted. A tag cannot contain a comma.",
                "The script draws the field, a chip per tag and the text field. Enter or a comma adds; Backspace in the empty field removes the last tag; Escape closes the suggestions; the arrow keys walk them (Down opens them) and Enter takes the marked one.",
                "Left at the start of the text goes to the remove buttons of the chips; there the arrow keys walk and Backspace or Delete removes a tag.",
                "`data-max` limits the number of tags (a message says so), `data-max-length` the length of one (default 48), `data-duplicates` allows a tag twice, `data-strict` allows only the suggestions. `disabled` and `readonly` on the real input lock the field.",
                "Every remove button is named for a screen reader (\"Remove tag Finance\"); what the field refused or removed is said in a live region and under the field. The suggestions are a dropdown under the field on a phone too.",
            ]),

        new("date-picker", "Date and period", "Forms", "calendar",
            "A date or a period from a calendar: the language of the page for what is shown, one fixed format (2026-10-10) for what is posted. A period shows two months on a wide screen.",
            ["FORM-15", "DIALOG-03", "A11Y-02", "FORM-12"],
            [
                new("A date", """
                    <div class="mat-form__grid">
                      <div class="mat-field">
                        <label class="mat-label" for="pk-date">Due date</label>
                        <div class="mat-picker" data-picker="date" data-clearable data-min="2026-10-05" data-max="2026-12-31" data-placeholder="Choose a date">
                          <input class="mat-picker__input" id="pk-date" name="due" value="2026-10-10" />
                        </div>
                        <span class="mat-hint">From 5 October to 31 December 2026.</span>
                      </div>
                      <div class="mat-field">
                        <label class="mat-label" for="pk-birth">Date of birth (optional)</label>
                        <div class="mat-picker" data-picker="date" data-clearable data-placeholder="Choose a date">
                          <input class="mat-picker__input" id="pk-birth" name="birth" value="" />
                        </div>
                      </div>
                    </div>
                    """, "A click on a day chooses it and closes the panel. The arrow keys move by day and week, Home and End to the start and end of the week, Page up and down by month (with Shift by year); Enter chooses."),
                new("A period", """
                    <div class="mat-field">
                      <label class="mat-label" for="pk-period">Period</label>
                      <div class="mat-picker" data-picker="daterange" data-clearable data-placeholder="Choose a period">
                        <input class="mat-picker__input" id="pk-period" name="period" value="2026-10-12..2026-10-16" />
                      </div>
                      <span class="mat-hint">Posted as <code>2026-10-12..2026-10-16</code>.</span>
                    </div>
                    """, "The first click is the start, the second the end (a day before the start begins a new period); while the start is chosen the days up to the pointer are marked. The period is complete with its second day."),
                new("A period with flexible dates", """
                    <div class="mat-field">
                      <label class="mat-label" for="pk-flex">Stay</label>
                      <div class="mat-picker" data-picker="daterange" data-flex="1,2,3,7" data-placeholder="Choose the dates">
                        <input class="mat-picker__input" id="pk-flex" name="stay" value="2026-11-02..2026-11-06~2" />
                      </div>
                      <span class="mat-hint">Posted as <code>2026-11-02..2026-11-06~2</code>: plus or minus two days.</span>
                    </div>
                    """, "With `data-flex` (the numbers of days) the panel offers exact dates or plus or minus some days, and a period is applied with the button, because a choice of flexibility can follow the second day."),
            ],
            [
                "The field posts `2026-10-10` for a date and `2026-10-10..2026-10-14` for a period (with `~2` for the flexible days), whatever the language of the page. What the button shows follows `lang` of the page (or `data-locale` on `html`): 10 Oct 2026, 10.10.2026.",
                "`data-min` and `data-max` (a date, `today`, `tomorrow` or a distance such as `+3d`, `-1w`) disable the days outside them; `data-week-start` (0 Sunday to 6, default 1 for Monday) is read from the wrapper or from `html`.",
                "The title of the month (of the first one, when two are shown) is a button that leads to the choice of a month and a year (the grid is the one of the calendar, FORM-18).",
                "Each day has its full date as its name for a screen reader, the days are a grid that the arrow keys walk, and the months have a live title that is read when they change. On a phone the panel is full screen and shows one month.",
                "A date in a table filter or a form that only needs the phone's own picker can stay `input type=\"date\"`; the picker is for what the native control cannot do (a period, limits, the same look everywhere).",
            ]),

        new("time-picker", "Time and time range", "Forms", "clock",
            "A time of day or a time range: columns of hours and minutes to choose from, a field to type in, and the 12 or 24 hours of the language. The field posts 09:30, always 24 hours.",
            ["FORM-15", "DIALOG-03", "A11Y-02", "FORM-12"],
            [
                new("A time", """
                    <div class="mat-form__grid">
                      <div class="mat-field">
                        <label class="mat-label" for="pk-time">Start</label>
                        <div class="mat-picker" data-picker="time" data-step="15" data-clearable data-placeholder="Choose a time">
                          <input class="mat-picker__input" id="pk-time" name="start" value="09:30" />
                        </div>
                        <span class="mat-hint">In steps of 15 minutes.</span>
                      </div>
                      <div class="mat-field">
                        <label class="mat-label" for="pk-time12">Reminder</label>
                        <div class="mat-picker" data-picker="time" data-hour12="true" data-placeholder="Choose a time">
                          <input class="mat-picker__input" id="pk-time12" name="reminder" value="14:45" />
                        </div>
                        <span class="mat-hint">With 12 hours: AM and PM column; still posted as <code>14:45</code>.</span>
                      </div>
                    </div>
                    """, "Type a time (930, 9:30, 09.30, 9:30 pm) and press Enter, or choose an hour and a minute and apply. The arrow keys move in a column and the choice follows them; Now takes the time of day."),
                new("A time range", """
                    <div class="mat-field">
                      <label class="mat-label" for="pk-hours">Opening hours</label>
                      <div class="mat-picker" data-picker="timerange" data-step="30" data-clearable data-placeholder="Choose the hours">
                        <input class="mat-picker__input" id="pk-hours" name="hours" value="09:00..17:30" />
                      </div>
                      <span class="mat-hint">Posted as <code>09:00..17:30</code>.</span>
                    </div>
                    """, "The panel switches between From and To and says how long the range is; an end before the start is the next day (a night shift) and the panel says so."),
            ],
            [
                "The format of what is shown follows the language (`data-hour12=\"true|false\"` decides it for one field); what is posted is always `HH:MM` or `HH:MM..HH:MM`.",
                "`data-step` is the distance of the minutes (default 5). A time that is between the steps stays exactly as it is and is shown in its column.",
                "On a wide screen the field to type in has the focus when the panel opens; on a phone the chosen hour has it, so the keyboard does not cover the columns. Enter in the field takes the time and applies it.",
            ]),

        new("colour-picker", "Colour", "Forms", "palette",
            "A colour from a set of swatches or freely: an area for saturation and brightness, a hue slider and a hex value, with the text colour that reads best on it and how well.",
            ["FORM-15", "COLOR-04", "DIALOG-03", "A11Y-02"],
            [
                new("Swatches and the free choice", """
                    <div class="mat-field">
                      <label class="mat-label" for="pk-colour">Accent</label>
                      <div class="mat-picker" data-picker="colour" data-clearable data-placeholder="Choose a colour">
                        <input class="mat-picker__input" id="pk-colour" name="accent" value="#b4235f" />
                      </div>
                      <span class="mat-hint">Posted as <code>#b4235f</code>.</span>
                    </div>
                    """, "A swatch is chosen with one click. The area, the hue and the hex value are tried first and applied with the button; the line under them tells whether white or dark text reads better on the colour (AA is 4.5 to 1)."),
                new("Your own swatches", """
                    <div class="mat-field">
                      <label class="mat-label" for="pk-brand">Brand colour</label>
                      <div class="mat-picker" data-picker="colour" data-swatches="#5b5fe6:MatDock,#0d9488:MatMail,#c2410c:MatFile,#7c3aed:MatPaper,#0284c7:Matmon" data-placeholder="Choose a colour">
                        <input class="mat-picker__input" id="pk-brand" name="brand" value="" />
                      </div>
                      <span class="mat-hint"><code>data-swatches</code> lists colours, each with a name after a colon.</span>
                    </div>
                    """),
            ],
            [
                "The field posts `#rrggbb` in lower case, without transparency. Typing in the hex field accepts three or six digits, with or without `#`.",
                "The area is a slider for the keyboard: left and right change the saturation, up and down the brightness (with Shift in tens); the hue is a slider too. The swatches are one group for the arrow keys.",
                "The name of a swatch is the name of the button; without a name it is the hex value. The colour is never the only information: the field shows the hex value next to the chip (COLOR-04).",
            ]),

        new("calendar", "Calendar", "Forms", "calendar",
            "A month that is always shown, to choose one day, a period or several days: the grid of the date picker without a button and a panel. Days can be limited (nobody can pick the past), closed, marked with events and listed in an agenda.",
            ["FORM-18", "FORM-15", "A11Y-02", "COLOR-04", "MOBILE-04", "FORM-03"],
            [
                new("A day from today on", """
                    <div class="mat-field">
                      <label class="mat-label" for="cal-visit">Day of the visit</label>
                      <div class="mat-calendar" data-calendar data-min="today" data-max="+90d" data-disabled-weekdays="0,6" data-clearable>
                        <input class="mat-calendar__input" id="cal-visit" name="visit" value="" />
                      </div>
                      <span class="mat-hint">From today to 90 days ahead, closed on Saturdays and Sundays. Posted as <code>2026-10-14</code>.</span>
                    </div>
                    """, "`data-min` and `data-max` take a date, `today`, `tomorrow` or a distance from today (`+2d`, `-1w`, `+3m`, `+1y`), so nobody can pick the past. A day that cannot be chosen is dimmed and disabled; Today goes to the month of today."),
                new("Events and an agenda", """
                    <div class="mat-field">
                      <label class="mat-label" for="cal-events">Day</label>
                      <div class="mat-calendar" data-calendar data-agenda data-week-numbers data-events='{"2026-10-14":[{"title":"Dentist","time":"09:00","end":"09:45"},{"title":"Team lunch","time":"12:30","end":"13:30"},{"title":"Read the release notes","time":"16:00"}],"2026-10-16":[{"title":"Hand in the tax form"}],"2026-10-20":[{"title":"Backup check","time":"08:00"}],"2026-10-23":[{"title":"Parents evening","time":"18:30"},{"title":"Server maintenance","time":"22:00","end":"23:30"}],"2026-10-28":[{"title":"Quarterly review","time":"10:00","end":"11:30"}]}'>
                        <input class="mat-calendar__input" id="cal-events" name="day" value="2026-10-14" />
                      </div>
                      <span class="mat-hint">A dot under a day for each event, up to three. The events of the chosen day are listed below.</span>
                    </div>
                    """, "The events are JSON in `data-events` (an object with the days as keys, or a list with a `date` in every item) and can be replaced later with `MatUi.calendar.setEvents(element, events)`. An item is a title, or a title with `time` and `end`; one without a time is shown as \"All day\". `data-week-numbers` puts the ISO week in front of each row."),
                new("A period of two months", """
                    <div class="mat-field">
                      <label class="mat-label" for="cal-rental">Rental period</label>
                      <div class="mat-calendar" data-calendar data-mode="range" data-months="2" data-min="+3d" data-max="+1y" data-disabled="2026-12-24..2026-12-26" data-clearable>
                        <input class="mat-calendar__input" id="cal-rental" name="rental" value="" />
                      </div>
                      <span class="mat-hint">At least three days from now. The 24th to 26th of December are taken, and a period does not run across them. Posted as <code>2026-10-16..2026-10-20</code> once both days are chosen.</span>
                    </div>
                    """, "The first click is the start, the second the end (a day before the start, or one behind a taken day, begins a new period). While only the start is chosen nothing is posted, so a required field still asks for the end. A closed weekday (`data-disabled-weekdays`) does not stop a period, a taken day (`data-disabled`) does."),
                new("Several days", """
                    <div class="mat-field">
                      <label class="mat-label" for="cal-days">Days off</label>
                      <div class="mat-calendar" data-calendar data-mode="multiple" data-max-dates="4" data-week-start="0" data-clearable>
                        <input class="mat-calendar__input" id="cal-days" name="days" value="2026-10-14,2026-10-21" />
                      </div>
                      <span class="mat-hint">At most four days, the week starts on Sunday. Posted as <code>2026-10-14,2026-10-21</code>, in the order of the calendar.</span>
                    </div>
                    """, "A click adds a day or takes it away again; the line under the month counts them and says when the limit is reached."),
                new("In a form: required", $"""
                    <form class="mat-form" method="get" action="/Components/calendar" novalidate>
                      <div class="mat-field">
                        <label class="mat-label" for="cal-req">Day <span class="mat-req" aria-hidden="true">*</span></label>
                        <div class="mat-calendar" data-calendar data-min="today">
                          <input class="mat-calendar__input" id="cal-req" name="day" required data-msg-required="Please choose a day." />
                        </div>
                        <span class="mat-error" aria-live="polite"></span>
                      </div>
                      <div class="mat-btn-row"><button type="submit" class="mat-btn mat-btn--primary">{I("check")}<span>Continue</span></button></div>
                    </form>
                    """, "Press Continue with no day chosen: the message appears under the calendar, its line turns red and the focus goes to the day the keyboard is on."),
            ],
            [
                "The wrapper is `mat-calendar` with `data-calendar` around the real input (`mat-calendar__input`), which holds the value and is validated and posted. The script draws the grid into the wrapper and names it after the label. `input` and `change` fire on the real input.",
                "`data-mode` is `single` (default, `2026-10-10`), `range` (`2026-10-10..2026-10-14`, empty until both days are chosen) or `multiple` (`2026-10-10,2026-10-12`; `data-max-dates` limits them). The formats are those of FORM-15, whatever the language of the page.",
                "`data-min` and `data-max` take a date, `today`, `tomorrow` or a distance (`+2d`, `-1w`, `+3m`, `+1y`). `data-disabled` takes days and periods (`2026-10-14,2026-10-20..2026-10-24`), `data-disabled-weekdays` weekdays (`0,6`; 0 is Sunday).",
                "`data-week-start` is the first weekday (default 1, Monday), `data-week-numbers` adds the ISO weeks, `data-months=\"2\"` shows two months side by side (they wrap on a phone), `data-clearable` adds Clear next to Today.",
                "A period may run across closed weekdays but not across a day of `data-disabled`; it posts nothing until both days are chosen. `data-max-dates` refuses a further day with a message under the month.",
                "The title of the month is a button: it opens the choice of a month and then of a year, so a date of birth is not twenty clicks away. Escape goes back one step.",
                "The grid is a table of buttons: the arrow keys walk the days (days that cannot be chosen are stepped over), Home and End go to the start and end of the week, Page up and down change the month (with Shift the year), Enter or Space chooses.",
                "Every day is named with its full date, plus the number of its events or that it is unavailable. On a phone the days are 44 px high.",
                "`data-events` is JSON: an object with the days as keys (each a list of titles or `{title, time, end}`) or a list of items with a `date`. A dot per event (up to three) marks a day; `data-agenda` lists the events of the chosen day under the grid.",
                "From a script: `MatUi.calendar.setEvents(el, events)`, `setDisabled(el, {dates, weekdays, min, max})`, `setValue(el, value)` (no events) and `go(el, date)`; `MatUi.refresh(scope)` wires new calendars.",
                "The date picker uses the same grid: it shares `data-min` and `data-max` (with `today` and distances) and the jump to a month and a year.",
            ]),

        new("slot-picker", "Appointment picker", "Forms", "calendar",
            "A day and a time to book, as in a doctor's practice: a month in which only the days with a free appointment can be chosen, then the times of the day, taken ones marked, and a shortcut to the next free appointment. One value is posted: 2026-10-14T09:30.",
            ["FORM-18", "FORM-15", "DIALOG-03", "A11Y-02", "COLOR-04", "FORM-03"],
            [
                new("A doctor's practice", """
                    <div class="mat-field">
                      <label class="mat-label" for="pk-slot">Appointment</label>
                      <div class="mat-picker" data-picker="slot" data-min="today" data-min-notice="2h" data-duration="15" data-group data-clearable data-placeholder="Choose an appointment">
                        <input class="mat-picker__input" id="pk-slot" name="appointment" value="" />
                      </div>
                      <span class="mat-hint">Appointments of 15 minutes, none sooner than two hours from now, closed at weekends. Posted as <code>2026-10-14T09:30..09:45</code>.</span>
                    </div>
                    """, "The times of a month are asked for when the month is shown (the page answers `mat:slots-needed` with `MatUi.picker.setSlots`; here the script of this site plays the server). Days without a free appointment are struck through and cannot be chosen, the others carry a dot. Next free appointment chooses the first free time."),
                new("Days without a free time are left out", """
                    <div class="mat-field">
                      <label class="mat-label" for="pk-pickup">Pick-up of the rental car</label>
                      <div class="mat-picker" data-picker="slot" data-min="+3d" data-max="+60d" data-unavailable="hide" data-hour12="true" data-placeholder="Choose a time">
                        <input class="mat-picker__input" id="pk-pickup" name="pickup" value="" />
                      </div>
                      <span class="mat-hint">At least three days ahead and at most 60. Taken times are not listed. With 12 hours it is still posted as <code>2026-10-17T14:45</code>.</span>
                    </div>
                    """, "With `data-unavailable=\"hide\"` a day that has no free time is not drawn at all, and a taken time is not listed; with `mark` (the default) they are dimmed, struck through and say \"Taken\"."),
                new("In a form: required", $"""
                    <form class="mat-form" method="get" action="/Components/slot-picker" novalidate>
                      <div class="mat-field">
                        <label class="mat-label" for="pk-slot-req">Appointment <span class="mat-req" aria-hidden="true">*</span></label>
                        <div class="mat-picker" data-picker="slot" data-min="tomorrow" data-placeholder="Choose an appointment">
                          <input class="mat-picker__input" id="pk-slot-req" name="visit" required data-msg-required="Please choose an appointment." />
                        </div>
                        <span class="mat-error" aria-live="polite"></span>
                      </div>
                      <div class="mat-btn-row"><button type="submit" class="mat-btn mat-btn--primary">{I("check")}<span>Book</span></button></div>
                    </form>
                    """, "From tomorrow on. Press Book with nothing chosen: the message appears under the field and the focus goes to its button."),
            ],
            [
                "The wrapper is `mat-picker` with `data-picker=\"slot\"` around the real input. It posts `2026-10-14T09:30`; with `data-duration` (minutes) the end too, `2026-10-14T09:30..09:45` (an end before the start is the next day, as in a time range).",
                "The button shows the choice in the language of the page (Wed 14 Oct 2026 · 09:30 – 09:45); the times use the clock of the page (`data-hour12=\"true|false\"`). A line above the buttons of the panel says what is chosen; Apply takes it.",
                "Availability is data: `data-slots='{\"2026-10-14\": [\"09:00\", \"09:15\"]}'` lists the free times of a day. `{\"free\": [...], \"taken\": [...]}` for a day lists the taken ones too.",
                "A taken time is disabled and says \"Taken\" (never only a colour), or is left out with `data-unavailable=\"hide\"`. A day without a free time is struck through and cannot be chosen (absent with `hide`); a day with one carries a dot.",
                "Without `data-slots` (or with `data-lazy`) a month is asked for when it is shown and not known: the wrapper fires `mat:slots-needed` (it bubbles; `detail.month` is `2026-10`, plus `from`, `to` and `picker`).",
                "The page answers with `MatUi.picker.setSlots(detail.picker, data, detail.month)` (the same JSON) or `MatUi.picker.slotsFailed(detail.picker, detail.month)`, which shows a message with Try again. Meanwhile the panel says it is loading.",
                "`data-min` and `data-max` take a date, `today`, `tomorrow` or a distance (`+2d`); nothing before today is ever offered. `data-min-notice` (`2h`, `30m`, `1d`) hides what starts sooner than now plus the notice.",
                "`data-group` groups the times into morning, afternoon and evening; `data-duration` shows the length of an appointment; `data-clearable` adds Clear.",
                "Next free appointment looks from the first day that may be booked, asks for the following months when they are not known (for a year, or up to `data-max`) and chooses the first free time.",
                "Without a value the panel opens on the month of the first free appointment, found like Next free appointment but not chosen: on the last day of a month that is the next month. Months that are asked for are asked one by one; the first button pressed ends that. A value keeps its month.",
                "Keyboard: the arrow keys walk the days of the month, Enter chooses a day and moves the focus to its times, the arrow keys walk the times like a grid, Escape closes the panel.",
                "On a wide screen the month and the times sit side by side; on a phone the panel is a full-screen sheet with an X (DIALOG-03), the month above the times.",
            ]),
    ];
}
