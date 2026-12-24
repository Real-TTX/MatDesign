using System.Text.RegularExpressions;
using MatDesign.Core.Studio;
using MatDesign.Web.Services;
using MatUi.Razor;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor.Compilation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;
using FilterField = MatUi.Razor.FilterField;
using FilterOption = MatUi.Razor.FilterOption;
using ListQuery = MatUi.Razor.ListQuery;
using PagerModel = MatUi.Razor.PagerModel;
using SortOption = MatUi.Razor.SortOption;
using ToolbarModel = MatUi.Razor.ToolbarModel;

namespace MatDesign.Tests;

/// <summary>
/// MatUi's Razor helpers (src/MatUi/Razor, docs/RAZOR.md): the markup the tag helpers draw, the list models, the partials compiled into the library, the
/// page base, and that every class the helpers draw is a class of the toolkit (the bundle or matui-razor.css) – so the helpers never need an app's CSS.
/// </summary>
[Collection(UiTextsCollection.Name)]
public sealed partial class RazorKitTests
{
    private static ViewContext View(ModelStateDictionary? state = null, string query = "")
    {
        var http = new DefaultHttpContext();
        http.Request.Path = "/Items/Edit";
        http.Request.QueryString = new QueryString(query);
        return new ViewContext { HttpContext = http, ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), state ?? new ModelStateDictionary()) };
    }

    private static async Task<string> RenderAsync(TagHelper helper, string tag, string content = "", params TagHelperAttribute[] attributes)
    {
        var context = new TagHelperContext(tag, [.. attributes], new Dictionary<object, object>(), "id");
        var output = new TagHelperOutput(tag, [.. attributes], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent().SetHtmlContent(content)));
        await helper.ProcessAsync(context, output);
        if (!output.IsContentModified)
        {
            output.Content.SetHtmlContent(content); // as Razor does: the children, when the helper left the content alone
        }

        using var writer = new StringWriter();
        output.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }

    [Fact]
    public async Task A_field_draws_its_label_hint_and_the_error_of_the_server()
    {
        var state = new ModelStateDictionary();
        state.SetModelValue("Name", "Typed", "Typed");
        state.AddModelError("Name", "Bitte prüfen.");
        var html = await RenderAsync(new FieldTagHelper { Name = "Name", Label = "Name", Required = true, Hint = "Ein Hinweis", Value = "Old", ViewContext = View(state) }, "mat-field");

        Assert.Contains("<div class=\"mat-field is-invalid\">", html);
        Assert.Contains("<label class=\"mat-label\" for=\"Name\">Name <span class=\"mat-req\" aria-hidden=\"true\">*</span></label>", html);
        Assert.Contains("value=\"Typed\"", html); // what the person typed, not the old value
        Assert.Contains("aria-invalid=\"true\"", html);
        Assert.Contains("aria-describedby=\"Name-hint Name-error\"", html);
        Assert.Contains(">Bitte prüfen.</span>", System.Net.WebUtility.HtmlDecode(html));
        Assert.Contains("data-msg-required=", html);
    }

    [Fact]
    public async Task A_field_draws_every_kind()
    {
        var view = View();
        Assert.Contains("<input type=\"hidden\" name=\"On\" value=\"false\" />", await RenderAsync(new FieldTagHelper { Name = "On", Kind = "switch", Label = "An", Value = true, ViewContext = view }, "mat-field"));
        Assert.Contains("class=\"mat-check\"", await RenderAsync(new FieldTagHelper { Name = "Ok", Kind = "check", Label = "Ok", ViewContext = view }, "mat-field"));
        Assert.Contains("<textarea class=\"mat-textarea\"", await RenderAsync(new FieldTagHelper { Name = "Notes", Kind = "textarea", ViewContext = view }, "mat-field"));
        var select = await RenderAsync(new FieldTagHelper { Name = "K", Kind = "select", Options = [new Choice("", "Alle"), new Choice("a", "A", "Erste")], ViewContext = view }, "mat-field");
        Assert.Contains("data-picker=\"select\"", select);
        Assert.Contains("data-placeholder=\"Alle\"", select);
        Assert.Contains("<span class=\"mat-picker__desc\">Erste</span>", select);
        Assert.Contains("data-max-size=\"5\"", await RenderAsync(new FieldTagHelper { Name = "File", Kind = "file", MaxSize = "5", ViewContext = view }, "mat-field"));
        var radios = await RenderAsync(new FieldTagHelper { Name = "R", Kind = "radios", Label = "Wahl", Value = "b", Options = [new Choice("a", "A"), new Choice("b", "B")], ViewContext = view }, "mat-field");
        Assert.Contains("<legend class=\"mat-legend\">Wahl</legend>", radios);
        Assert.Contains("value=\"b\" checked", radios);
        Assert.Contains("type=\"password\" id=\"P\" name=\"P\" value=\"\"", await RenderAsync(new FieldTagHelper { Name = "P", Kind = "password", Value = "secret", ViewContext = view }, "mat-field"));
    }

    [Fact]
    public async Task The_buttons_stand_in_one_row_and_delete_keeps_the_query_of_the_page()
    {
        var html = await RenderAsync(new ButtonRowTagHelper { Save = "Speichern", Back = "/Items", DeleteHandler = "Delete", ViewContext = View(query: "?key=a%20b&handler=Old") },
            "mat-buttons", "<a class=\"mat-btn\">Kopieren</a>");

        Assert.StartsWith("<div class=\"mat-btn-row mat-btn-row--form\"><button type=\"submit\" class=\"mat-btn mat-btn--primary\">", html);
        Assert.True(html.IndexOf("Zurück", StringComparison.Ordinal) < html.IndexOf("Kopieren", StringComparison.Ordinal));
        Assert.True(html.IndexOf("Kopieren", StringComparison.Ordinal) < html.IndexOf("mat-btn-row__spacer", StringComparison.Ordinal));
        Assert.Contains("formaction=\"/Items/Edit?key=a%20b&amp;handler=Delete\"", html);
        Assert.Contains("mat-btn--danger mat-btn--collapse", html);
        Assert.Equal("/Items/Edit?x=1&handler=Go", ButtonRowTagHelper.HandlerUrl(View(query: "?x=1").HttpContext.Request, "Go"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")] // what Razor makes of save="@(may ? "Speichern" : null)": a text of a helper gets an empty text, never null
    public async Task A_button_that_is_not_given_is_left_out(string? none)
    {
        const string own = "<a class=\"mat-btn\">Kopieren</a>";
        Task<string> Row(string? save, string? back) => RenderAsync(new ButtonRowTagHelper { Save = save, Back = back, DeleteHandler = none, ViewContext = View() }, "mat-buttons", own);

        Assert.Equal($"<div class=\"mat-btn-row mat-btn-row--form\">{own}</div>", await Row(none, none));
        Assert.StartsWith("<div class=\"mat-btn-row mat-btn-row--form\"><a class=\"mat-btn mat-btn--secondary mat-btn--collapse\" href=\"/Items\"", await Row(none, "/Items"));
        Assert.EndsWith($"<span>Speichern</span></button>{own}</div>", await Row("Speichern", none));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Delete_asks_the_question_of_the_toolkit_when_the_page_gives_none(string? none)
    {
        // an empty data-confirm is no question for the script: Delete went ahead without asking
        var html = await RenderAsync(new ButtonRowTagHelper { DeleteHandler = "Delete", DeleteConfirm = none, ViewContext = View() }, "mat-buttons");
        Assert.Contains(" data-confirm=\"Wirklich löschen?\"", System.Net.WebUtility.HtmlDecode(html));
    }

    /// <summary>Every attribute of every tag helper that takes a text. Not here: the two whose empty text says something (<see cref="An_empty_text_that_says_something_is_kept"/>).</summary>
    public static TheoryData<Type, string> Texts()
    {
        var data = new TheoryData<Type, string>();
        foreach (var helper in typeof(FieldTagHelper).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(TagHelper))))
        {
            foreach (var text in helper.GetProperties().Where(p => p.PropertyType == typeof(string) && p.IsDefined(typeof(HtmlAttributeNameAttribute), false)))
            {
                if (text.Name is not (nameof(FieldTagHelper.ShowValue) or nameof(TabTagHelper.Href)))
                {
                    data.Add(helper, text.Name);
                }
            }
        }

        return data;
    }

    /// <summary>What a page writes with a helper; the kinds of a field one by one.</summary>
    private static IEnumerable<Func<TagHelper>> Uses(Type helper) => helper.Name switch
    {
        nameof(ButtonRowTagHelper) => [() => new ButtonRowTagHelper { Save = "Speichern", Back = "/Items", DeleteHandler = "Delete", ViewContext = View() }],
        nameof(TableTagHelper) => [() => new TableTagHelper { Caption = "Benutzer" }],
        nameof(TabsTagHelper) => [() => new TabsTagHelper { Label = "Konto" }],
        nameof(TabTagHelper) => [() => new TabTagHelper { Href = "/Account", Icon = "key" }],
        nameof(FieldTagHelper) => new[]
        {
            "text", "password", "number", "url", "search", "email", "tel", "date", "time", "textarea", "select", "picker", "tags", "colour", "date-picker", "time-picker", "radios", "switch",
            "check", "file", "otp",
        }.Select(kind => (Func<TagHelper>)(() => new FieldTagHelper
        {
            Name = "Person.Name", Kind = kind, Label = "Name", Hint = "Ein Hinweis", Required = true, ShowIf = "#Kind", ShowValue = "a", Options = [new Choice("", "Keine"), new Choice("a", "A")],
            ViewContext = View(),
        })),
        _ => throw new NotSupportedException($"{helper.Name} is new: write here how a page uses it."),
    };

    [Theory]
    [MemberData(nameof(Texts))]
    public async Task A_text_that_is_empty_counts_as_not_given(Type helper, string property)
    {
        // Razor hands the null of hint="@(x ? "…" : null)" on as an empty text: a helper that asks for null draws an empty hint, a pattern that refuses everything ...
        var text = helper.GetProperty(property)!;
        var missing = text.GetValue(Activator.CreateInstance(helper));
        foreach (var use in Uses(helper))
        {
            async Task<string> With(object? value)
            {
                var page = use();
                text.SetValue(page, value);
                return await RenderAsync(page, "x", "Text");
            }

            Assert.Equal(await With(missing), await With(string.Empty));
        }
    }

    [Fact]
    public async Task An_empty_text_that_says_something_is_kept()
    {
        // "while the other field is empty" (matui.js) and "this page"
        var field = await RenderAsync(new FieldTagHelper { Name = "Reason", ShowIf = "#Person", ShowValue = "", ViewContext = View() }, "mat-field");
        Assert.StartsWith("<div class=\"mat-field\" data-show-if=\"#Person\" data-show-value=\"\">", field);
        Assert.Equal("<a class=\"mat-tab\" href=\"\">Allgemein</a>", await RenderAsync(new TabTagHelper { Href = "" }, "mat-tab", "Allgemein"));

        // an option of a picker that the page names with an empty value ("no swatches"), unlike swatches="", which is not given
        var colour = await RenderAsync(new FieldTagHelper { Name = "Colour", Kind = "colour", PickerOptions = "swatches= sep=;", ViewContext = View() }, "mat-field");
        Assert.Contains("data-picker=\"colour\" data-swatches=\"\" data-sep=\";\">", colour);
    }

    [Fact]
    public async Task A_table_has_its_wrapper_and_a_caption_for_screen_readers()
    {
        var html = await RenderAsync(new TableTagHelper { Caption = "Benutzer" }, "mat-table", "<tbody></tbody>");
        Assert.Equal("<div class=\"mat-table-wrap\"><table class=\"mat-table\"><caption class=\"mat-sr-only\">Benutzer</caption><tbody></tbody></table></div>", html);
    }

    [Theory]
    [InlineData(HtmlAttributeValueStyle.DoubleQuotes)]
    [InlineData(HtmlAttributeValueStyle.SingleQuotes)]
    [InlineData(HtmlAttributeValueStyle.NoQuotes)]
    public async Task A_table_keeps_the_class_and_the_id_the_page_gives_it(HtmlAttributeValueStyle quotes)
    {
        var html = await RenderAsync(new TableTagHelper { Caption = "Benutzer" }, "mat-table", "<tbody></tbody>",
            new TagHelperAttribute("class", new HtmlString("app-people"), quotes), new TagHelperAttribute("id", new HtmlString("people")));
        Assert.StartsWith("<div class=\"mat-table-wrap app-people\" id=\"people\"><table class=\"mat-table\">", html);
    }

    [Fact]
    public async Task The_tabs_are_a_named_bar_of_links_and_the_current_one_is_marked()
    {
        Assert.Equal("<nav class=\"mat-tabs\" aria-label=\"Konto\"></nav>", await RenderAsync(new TabsTagHelper { Label = "Konto" }, "mat-tabs"));
        Assert.Equal("<nav class=\"mat-tabs\" aria-label=\"Bereiche\"></nav>", await RenderAsync(new TabsTagHelper(), "mat-tabs"));
        Assert.Equal("<a class=\"mat-tab is-active\" href=\"/Account\" aria-current=\"page\">Allgemein</a>",
            await RenderAsync(new TabTagHelper { Href = "/Account", Active = true }, "mat-tab", "Allgemein"));
        Assert.Equal("<a class=\"mat-tab\" href=\"/Account/Security\"><svg class=\"mat-icon\" aria-hidden=\"true\" focusable=\"false\"><use href=\"#mat-i-key\"></use></svg>Sicherheit</a>",
            await RenderAsync(new TabTagHelper { Href = "/Account/Security", Icon = "key" }, "mat-tab", "Sicherheit"));
    }

    [Fact]
    public async Task The_tabs_and_their_bar_keep_the_class_the_page_gives_them()
    {
        Assert.Equal("<nav class=\"mat-tabs app-tabs\" aria-label=\"Konto\"></nav>",
            await RenderAsync(new TabsTagHelper { Label = "Konto" }, "mat-tabs", "", new TagHelperAttribute("class", new HtmlString("app-tabs"))));
        Assert.Equal("<a class=\"mat-tab app-tab\" href=\"/Account\">Allgemein</a>",
            await RenderAsync(new TabTagHelper { Href = "/Account" }, "mat-tab", "Allgemein", new TagHelperAttribute("class", new HtmlString("app-tab"))));
        Assert.Equal("<a class=\"mat-tab is-active app-tab\" href=\"/Account\" aria-current=\"page\">Allgemein</a>",
            await RenderAsync(new TabTagHelper { Href = "/Account", Active = true }, "mat-tab", "Allgemein", new TagHelperAttribute("class", new HtmlString("app-tab"))));
    }

    [Fact]
    public void A_choice_keeps_the_signatures_libraries_were_compiled_against()
    {
        // ThixClip.Web, ThixCalendar.Web, ThixContacts.Web were built against 0.16/0.17: Choice(string, string, string) and its Deconstruct must stay (binary)
        Assert.NotNull(typeof(Choice).GetConstructor([typeof(string), typeof(string), typeof(string)]));
        Assert.NotNull(typeof(Choice).GetMethod("Deconstruct", [typeof(string).MakeByRefType(), typeof(string).MakeByRefType(), typeof(string).MakeByRefType()]));
        Assert.Equal(new Choice("a", "A", "h", null), new Choice("a", "A", "h"));
        Assert.Null(new Choice("a", "A").Colour);
        var (value, label, hint) = new Choice("a", "A", "h", "#112233");
        Assert.Equal(("a", "A", "h"), (value, label, hint));
    }

    [Fact]
    public void The_toolbar_model_keeps_every_tool_in_its_addresses()
    {
        var toolbar = new ToolbarModel
        {
            Id = "items",
            Action = "/Items",
            Search = "anna",
            Filters = [new FilterField("group", "Gruppe", [new FilterOption("g1", "Eins")], "g1"), new FilterField("show", "Anzeigen", [], null)],
            SortOptions = [new SortOption("name", "Name"), new SortOption("date", "Datum")],
            Sort = "date",
            Descending = true,
            DefaultSort = "name",
            Keep = new Dictionary<string, string?> { ["folder"] = "7" },
            Total = 1234,
            Matching = 3,
            Noun = "Einträge",
            NounOne = "Eintrag",
        };

        Assert.Equal("/Items?folder=7&q=anna&group=g1&sort=date&dir=desc", toolbar.UrlWithPage(1));
        Assert.Equal("/Items?folder=7&q=anna&group=g1&sort=date&dir=desc&page=3", toolbar.UrlWithPage(3));
        Assert.Equal("/Items?folder=7&q=anna&sort=date&dir=desc", toolbar.UrlWithout("group"));
        Assert.Equal("/Items?folder=7", toolbar.UrlReset());
        Assert.Equal("3 von 1.234 Einträge", toolbar.CountText);
        Assert.Equal((1, true, true, "Datum"), (toolbar.ActiveFilters, toolbar.SortActive, toolbar.AnyActive, toolbar.SortLabel));
    }

    [Fact]
    public void A_toolbar_without_a_search_keeps_none_in_its_addresses()
    {
        ToolbarModel Jobs(bool search) => new()
        {
            Id = "jobs", Action = "/Jobs", ShowSearch = search, Search = "anna", Filters = [new FilterField("state", "Status", [new FilterOption("failed", "Fehler")], null)],
        };

        Assert.True(new ToolbarModel { Id = "jobs", Action = "/Jobs" }.ShowSearch);
        Assert.Equal((true, true, "/Jobs?q=anna&page=2"), (Jobs(true).SearchActive, Jobs(true).AnyActive, Jobs(true).UrlWithPage(2)));
        Assert.Equal((false, false, "/Jobs?page=2"), (Jobs(false).SearchActive, Jobs(false).AnyActive, Jobs(false).UrlWithPage(2)));
    }

    [Fact]
    public void The_pager_shows_first_last_and_two_around_the_page()
    {
        var pager = new PagerModel { Page = 6, PageSize = 10, Total = 200, Url = p => $"?page={p}" };
        Assert.Equal([1, 0, 4, 5, 6, 7, 8, 0, 20], pager.Window());
        Assert.Equal((51, 60, 20), (pager.From, pager.To, pager.Pages));
        Assert.Equal([1], new PagerModel { Page = 1, PageSize = 10, Total = 0, Url = p => "" }.Window());
    }

    [Fact]
    public void The_query_of_a_list_is_read_as_the_toolbar_writes_it()
    {
        var request = new DefaultHttpContext().Request;
        request.QueryString = new QueryString("?page=3&q=%20anna%20&show=favorites&dir=DESC&bad=1");
        Assert.Equal(3, ListQuery.Page(request));
        Assert.Equal("anna", ListQuery.Text(request, "q"));
        Assert.Equal("favorites", ListQuery.Choice(request, "show", "favorites"));
        Assert.Null(ListQuery.Choice(request, "bad", "2"));
        Assert.True(ListQuery.Descending(request));
        request.QueryString = new QueryString("?page=-2");
        Assert.Equal(1, ListQuery.Page(request));
        Assert.True(ListQuery.Descending(request, byDefault: true));
    }

    [Fact]
    public void Icons_initials_numbers_and_dates()
    {
        Assert.Equal("<svg class=\"mat-icon x\" aria-hidden=\"true\" focusable=\"false\"><use href=\"#mat-i-star\"></use></svg>", UiHtml.Icon("star", "x").ToString());
        Assert.Throws<ArgumentException>(() => UiHtml.Icon("star\"><script>"));
        Assert.Equal(("AM", "?"), (UiHtml.Initials("anna maria müller"), UiHtml.Initials(" ")));
        Assert.Equal(("1.234.567", "-1.000", "12"), (UiHtml.Number(1234567), UiHtml.Number(-1000), UiHtml.Number(12)));
        Assert.Equal(("–", "512\u00A0B", "1,5\u00A0KB", "12\u00A0MB", "2,0\u00A0GB"),
            (UiHtml.Bytes(null), UiHtml.Bytes(512), UiHtml.Bytes(1536), UiHtml.Bytes(12L * 1024 * 1024), UiHtml.Bytes(2L * 1024 * 1024 * 1024)));

        var zone = UiDates.Zone;
        try
        {
            UiDates.Zone = TimeZoneInfo.CreateCustomTimeZone("plus2", TimeSpan.FromHours(2), "plus2", "plus2");
            Assert.Equal("14.11.2026, 15:47", UiDates.Stamp(new DateTime(2026, 11, 14, 13, 47, 0, DateTimeKind.Utc)));
            Assert.Equal("–", UiDates.Stamp(null));
            Assert.Equal("Heute", UiDates.DayHeading(DateTime.UtcNow));
            Assert.Equal("gerade eben", UiDates.Ago(DateTime.UtcNow));
            Assert.Equal("vor 2 Stunden", UiDates.Ago(DateTime.UtcNow.AddHours(-2.5)));
        }
        finally
        {
            UiDates.Zone = zone;
        }
    }

    [Fact]
    public void The_page_base_sends_back_only_to_an_address_of_the_app()
    {
        var page = new TestPage();
        var http = new DefaultHttpContext();
        var action = new ActionContext(http, new RouteData(), new PageActionDescriptor());
        page.PageContext = new PageContext(action) { ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()) };
        page.Url = new UrlHelper(action);
        page.TempData = new TempDataDictionary(http, new NoTempData());

        Assert.Equal("/Items?page=2", Assert.IsType<LocalRedirectResult>(page.GoBack("/Items?page=2")).Url);
        Assert.Equal("/Items", Assert.IsType<LocalRedirectResult>(page.GoBack("https://evil.example/")).Url);
        page.Say("Gespeichert.");
        Assert.Equal("Gespeichert.", page.TempData[UiPageModel.FlashKey]);
        page.Field("Name", null);
        Assert.Equal("Das hat nicht geklappt.", page.ModelState["Name"]!.Errors.Single().ErrorMessage);
    }

    [Fact]
    public void The_addresses_of_the_package_files_are_files_of_the_toolkit_in_the_order_of_the_bundle()
    {
        var root = Path.Combine(TestPaths.RepoRoot, "src", "MatUi", "wwwroot");
        string FileOf(string address) => Path.Combine(root, address[UiAssets.Root.Length..].Replace('/', Path.DirectorySeparatorChar));
        Assert.All(UiAssets.Stylesheets.Append(UiAssets.Script).Append(UiAssets.BootScript), a => Assert.True(File.Exists(FileOf(a)), a));
        Assert.True(File.Exists(Path.Combine(root, UiAssets.Sprite["_content/MatUi/".Length..].Replace('/', Path.DirectorySeparatorChar))));
        Assert.Same(UiAssets.CssParts, ToolkitFiles.CssParts);
        Assert.Equal(UiAssets.Root + "css/matui-razor.css", UiAssets.Stylesheets[^1]);

        // every part of the toolkit is in the list (a new part is bundled and linked, or it is the helpers' own file)
        var parts = Directory.GetFiles(Path.Combine(root, "css"), "*.css").Select(Path.GetFileName).Where(f => f != "matui-razor.css").Order();
        Assert.Equal(parts, UiAssets.CssParts.Order());
    }

    [Fact]
    public void The_partials_are_compiled_into_the_library()
    {
        var items = new RazorCompiledItemLoader().LoadItems(typeof(FieldTagHelper).Assembly).Select(i => i.Identifier).ToList();
        foreach (var partial in new[] { "_MatToolbar", "_MatViews", "_MatColumns", "_MatPager", "_MatEmpty", "_MatFormSummary" })
        {
            Assert.Contains($"/Pages/Shared/{partial}.cshtml", items);
        }

        // nothing of the library sits where an app's own library has its pages, layouts or _ViewStart
        Assert.All(items, i => Assert.True(i == "/Pages/_ViewImports.cshtml" || i.StartsWith("/Pages/Shared/_Mat", StringComparison.Ordinal), i));
    }

    [Fact]
    public void Every_class_the_helpers_draw_is_a_class_of_the_toolkit()
    {
        var css = ToolkitFiles.CssParts.Select(p => TestPaths.ReadToolkit("css/" + p)).Append(TestPaths.ReadToolkit("css/matui-razor.css"));
        var known = MarkupChecks.ClassesIn(css);
        var root = Path.Combine(TestPaths.RepoRoot, "src", "MatUi");
        var sources = Directory.GetFiles(Path.Combine(root, "Razor"), "*.cs").Concat(Directory.GetFiles(Path.Combine(root, "Pages", "Shared"), "*.cshtml"));
        var drawn = sources.SelectMany(f => ClassAttribute().Matches(File.ReadAllText(f)).SelectMany(m => m.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
            .Where(c => ClassName().IsMatch(c) && !c.StartsWith("is-", StringComparison.Ordinal))
            .ToHashSet();
        Assert.NotEmpty(drawn);
        Assert.Empty(drawn.Where(c => !known.Contains(c)).Order());
        Assert.All(drawn, c => Assert.StartsWith("mat-", c));

        // matui-razor.css: tokens of MatUi only, no colour of its own
        Assert.DoesNotMatch(@"#[0-9a-fA-F]{3,8}\b|rgba?\(|hsla?\(", TestPaths.ReadToolkit("css/matui-razor.css"));
    }

    [GeneratedRegex(@"class=\\?""([^""\\]+)\\?""")]
    private static partial Regex ClassAttribute();

    /// <summary>A literal class name (a prefix, a hyphen, the rest), not a piece of a Razor or C# expression around it.</summary>
    [GeneratedRegex("^[a-z]{2,}-[a-z0-9_-]+$")]
    private static partial Regex ClassName();

    private sealed class TestPage : UiPageModel
    {
        public IActionResult GoBack(string? returnUrl) => Back(returnUrl, "/Items");

        public void Say(string message) => Flash(message);

        public void Field(string field, string? message) => AddError(field, message);
    }

    private sealed class NoTempData : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
