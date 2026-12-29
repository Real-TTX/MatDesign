using System.Globalization;
using MatUi.Razor;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FilterField = MatUi.Razor.FilterField;
using FilterOption = MatUi.Razor.FilterOption;
using PagerModel = MatUi.Razor.PagerModel;
using SortOption = MatUi.Razor.SortOption;
using ToolbarModel = MatUi.Razor.ToolbarModel;

namespace MatDesign.Tests;

/// <summary>
/// The markup of MatUi's Razor helpers held to files (Golden/RazorKit/&lt;scene&gt;.&lt;language&gt;.html): every tag helper and every partial in a set of scenes,
/// in German and in English. The German files were written by 0.16.0/0.17.0, before the texts became two languages, so German stays byte for byte what the
/// apps (MatCloud and its modules) draw, also on a host without a culture (MatCloud runs with invariant globalization). <c>MATUI_GOLDEN_WRITE=1</c> writes
/// the files that are missing (a new scene, a new language), <c>MATUI_GOLDEN_WRITE=all</c> every file (then LOOK at the diff).
/// </summary>
[Collection(UiTextsCollection.Name)]
public sealed class RazorKitGoldenTests
{
    private static string Folder => Path.Combine(TestPaths.RepoRoot, "tests", "MatDesign.Tests", "Golden", "RazorKit");

    public static TheoryData<string> Scenes() => [.. KitScenes.Partials.Keys.Concat(KitScenes.Helpers.Keys).Order()];

    [Theory]
    [MemberData(nameof(Scenes))]
    public async Task German_is_what_the_apps_draw(string scene)
    {
        Assert.Equal(Expected(scene, "de"), await DrawAsync(scene, "de-DE"));
    }

    [Theory]
    [MemberData(nameof(Scenes))]
    public async Task A_host_without_a_culture_draws_German(string scene)
    {
        Assert.Equal(Expected(scene, "de"), await DrawAsync(scene, string.Empty));
    }

    [Theory]
    [MemberData(nameof(Scenes))]
    public async Task English_is_drawn_for_an_English_culture(string scene)
    {
        Assert.Equal(Expected(scene, "en"), await DrawAsync(scene, "en-US"));
        Assert.Equal(Expected(scene, "en"), await DrawAsync(scene, "en-GB"));
    }

    [Theory]
    [InlineData("toolbar-no-search", new[] { "jobs-filter", "jobs-sort", "jobs-columns", "/Jobs?view=tiles", "3 von 1.234 Aufträge" })]
    [InlineData("toolbar-count", new[] { "12 Einträge" })]
    public async Task A_toolbar_without_a_search_draws_everything_else_and_the_count_last(string scene, string[] inOrder)
    {
        var html = System.Net.WebUtility.HtmlDecode(await DrawAsync(scene, "de-DE"));
        var bar = html[..html.IndexOf("<form ", StringComparison.Ordinal)];

        Assert.DoesNotContain("type=\"search\"", html);
        Assert.DoesNotContain("name=\"q\"", html);
        Assert.DoesNotContain("mat-toolbar__search", html);
        var at = inOrder.Select(part => bar.IndexOf(part, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, at);
        Assert.Equal(at.Order(), at);
    }

    internal static async Task<string> DrawAsync(string scene, string culture)
    {
        var before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        var info = culture.Length == 0 ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(culture);
        CultureInfo.CurrentCulture = info;
        CultureInfo.CurrentUICulture = info;
        try
        {
            return KitScenes.Partials.ContainsKey(scene) ? await KitServer.DrawAsync(scene, culture) : await KitScenes.Helpers[scene]();
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = before;
        }
    }

    internal static string Expected(string scene, string language)
    {
        var file = Path.Combine(Folder, $"{scene}.{language}.html");
        var write = Environment.GetEnvironmentVariable("MATUI_GOLDEN_WRITE");
        if (write == "all" || (write == "1" && !File.Exists(file)))
        {
            Directory.CreateDirectory(Folder);
            var culture = language == "de" ? "de-DE" : "en-US";
            File.WriteAllText(file, DrawAsync(scene, culture).GetAwaiter().GetResult());
        }

        return File.ReadAllText(file).Replace("\r\n", "\n");
    }
}

/// <summary>The scenes: what a toolbar, a pager, an empty state, a form summary and each tag helper draw with typical models.</summary>
internal static class KitScenes
{
    public static ToolbarModel FullToolbar() => new()
    {
        Id = "items",
        Action = "/Items",
        Label = "Notizen",
        Search = "anna",
        SearchPlaceholder = "Titel, Text",
        Filters = [new FilterField("group", "Gruppe", [new FilterOption("g1", "Eins"), new FilterOption("g2", "Zwei")], "g1"), new FilterField("show", "Anzeigen", [new FilterOption("starred", "Markiert")], null)],
        SortOptions = [new SortOption("name", "Name"), new SortOption("date", "Datum")],
        Sort = "date",
        Descending = true,
        DefaultSort = "name",
        Views = [new ViewOption("/Items?view=list", "list", "Liste", true), new ViewOption("/Items?view=tiles", "grid", "Kacheln", false)],
        Keep = new Dictionary<string, string?> { ["folder"] = "7" },
        Total = 1234,
        Matching = 3,
        Noun = "Notizen",
        NounOne = "Notiz",
    };

    /// <summary>A toolbar with its defaults (no label, no nouns, no names of the orders: the texts of the toolkit).</summary>
    public static ToolbarModel PlainToolbar() => new() { Id = "list", Action = "/List", SortOptions = [new SortOption("date", "Datum")], Total = 1, Matching = 1 };

    /// <summary>The saved views of a list: one of the app ("Alle"), two of the person and one for everyone; <paramref name="changed"/>: the list differs from the current one.</summary>
    public static SavedViewsModel Views(bool changed) => new()
    {
        Id = "invoices",
        Items =
        [
            new SavedView("all", "Alle", "/Invoices", 1433, Fixed: true),
            new SavedView("open", "Offen", "/Invoices?view=open&status=open", 13, Active: true, Changed: changed, IsDefault: true),
            new SavedView("due", "Überfällig", "/Invoices?view=due&status=due", 3, "error", Shared: true),
            new SavedView("drafts", "Entwürfe <2>", "/Invoices?view=drafts&status=draft", 2, "warn", Shared: true, IsDefault: true),
            new SavedView("paid", "Bezahlt", "/Invoices?view=paid&status=paid"),
        ],
        SaveAction = "/Invoices?handler=SaveView",
        CreateAction = "/Invoices?handler=CreateView",
        ManageAction = "/Invoices?handler=ManageViews",
        CanShare = changed,
        Keep = new Dictionary<string, string?> { ["view"] = "open", ["status"] = "open", ["q"] = changed ? "Müller & Co" : null },
    };

    public static ColumnsModel Columns() => new()
    {
        Id = "invoices",
        Action = "/Invoices",
        Columns = [new ColumnChoice("number", "Nummer", true, Fixed: true), new ColumnChoice("customer", "Kunde", true), new ColumnChoice("total", "Betrag", true), new ColumnChoice("due", "Fällig", false)],
        ResetUrl = "/Invoices?view=open",
        Keep = new Dictionary<string, string?> { ["view"] = "open", ["cols"] = "number,customer,total", ["q"] = "" },
    };

    public static readonly Dictionary<string, Func<object>> Partials = new()
    {
        ["views"] = () => Views(changed: false),
        ["views-changed"] = () => Views(changed: true),
        ["columns"] = () => Columns(),
        ["toolbar-columns"] = () => new ToolbarModel { Id = "invoices", Action = "/Invoices", Total = 2, Matching = 2, ColumnsDialogId = Columns().DialogId },
        ["toolbar-full"] = () => FullToolbar(),
        ["toolbar-plain"] = () => PlainToolbar(),
        ["toolbar-no-search"] = () => new ToolbarModel
        {
            Id = "jobs", Action = "/Jobs", ShowSearch = false, Search = "anna", Total = 1234, Matching = 3, Noun = "Aufträge", NounOne = "Auftrag",
            Filters = [new FilterField("state", "Status", [new FilterOption("failed", "Fehler")], "failed")], SortOptions = [new SortOption("date", "Datum")], ColumnsDialogId = "jobs-columns",
            Views = [new ViewOption("/Jobs?view=list", "list", "Liste", true), new ViewOption("/Jobs?view=tiles", "grid", "Kacheln", false)],
        },
        ["toolbar-count"] = () => new ToolbarModel { Id = "list", Action = "/List", ShowSearch = false, Total = 12, Matching = 12 },
        ["pager"] = () => new PagerModel { Page = 6, PageSize = 10, Total = 200, Url = p => $"/Items?page={p}" },
        ["pager-first"] = () => new PagerModel { Page = 1, PageSize = 10, Total = 25, Url = p => $"/Items?page={p}" },
        ["empty-first"] = () => new EmptyStateModel("users", "Noch keine Einträge", "Leg den ersten an.", true, "/Items/New", "Neuer Eintrag"),
        ["empty-reset"] = () => new EmptyStateModel("users", "Nichts gefunden", "Andere Suche?", false, ResetUrl: "/Items"),
        ["form-summary"] = () => new object(),
    };

    public static readonly Dictionary<string, Func<Task<string>>> Helpers = new()
    {
        ["field-text"] = () => Field(new FieldTagHelper { Name = "Name", Label = "Name", Required = true, Hint = "Ein Hinweis", Placeholder = "Anna", MaxLength = 50 }, error: "Bitte prüfen."),
        ["field-optional"] = () => Field(new FieldTagHelper { Name = "Note", Label = "Notiz", Optional = true, Value = "x" }),
        ["field-required-own-message"] = () => Field(new FieldTagHelper { Name = "Mail", Label = "E-Mail", Kind = "email", Required = true, MsgRequired = "Die Adresse fehlt." }),
        ["field-switch"] = () => Field(new FieldTagHelper { Name = "On", Label = "An", Kind = "switch", Value = true }),
        ["field-check"] = () => Field(new FieldTagHelper { Name = "Ok", Label = "Einverstanden", Kind = "check" }),
        ["field-textarea"] = () => Field(new FieldTagHelper { Name = "Text", Label = "Text", Kind = "textarea", Rows = 6, Full = true, Value = "a<b" }),
        ["field-select"] = () => Field(new FieldTagHelper { Name = "Folder", Label = "Ordner", Kind = "select", Value = "b", Options = [new Choice("", "Kein Ordner"), new Choice("a", "A", "Erster"), new Choice("b", "B")] }),
        ["field-radios"] = () => Field(new FieldTagHelper { Name = "Kind", Label = "Art", Kind = "radios", Value = "b", Hint = "Eine wählen", Options = [new Choice("a", "A"), new Choice("b", "B", "Zweiter")] }),
        ["field-file"] = () => Field(new FieldTagHelper { Name = "File", Label = "Datei", Kind = "file", Accept = ".png", MaxSize = "5242880" }),
        ["field-password"] = () => Field(new FieldTagHelper { Name = "Password", Label = "Passwort", Kind = "password", Required = true, Value = "geheim" }),
        ["field-show-if"] = () => Field(new FieldTagHelper { Name = "Url", Label = "Adresse", Kind = "url", ShowIf = "#Kind", ShowValue = "link" }),
        ["buttons-full"] = () => Render(new ButtonRowTagHelper { Save = "Speichern", Back = "/Items", DeleteHandler = "Delete", ViewContext = View(query: "?id=3") }, "mat-buttons", "<a class=\"mat-btn mat-btn--secondary\">Kopieren</a>"),
        ["buttons-defaults"] = () => Render(new ButtonRowTagHelper { Back = "/Items", DeleteHandler = "Delete", ViewContext = View() }, "mat-buttons"),
        ["field-picker"] = () => Field(new FieldTagHelper { Name = "Owner", Label = "Zuständig", Kind = "picker", Multiple = true, SelectAll = true, Clearable = true, CreateUrl = "/people/new",
            Options = [new Choice("", "Niemand"), new Choice("1", "Anna", "anna@example.com"), new Choice("2", "Bert")] }),
        ["field-tags"] = () => Field(new FieldTagHelper { Name = "Tags", Label = "Schlagwörter", Kind = "tags", Value = "rot,blau", Max = "8", Strict = true, PickerOptions = "max-length=20 duplicates",
            Options = [new Choice("rot", "rot", Colour: "#b4235f"), new Choice("blau", "blau", Colour: "#1d4ed8"), new Choice("grün", "grün", Colour: "kein")] }),
        ["field-colour"] = () => Field(new FieldTagHelper { Name = "Colour", Label = "Farbe", Kind = "colour", Value = "#0f766e", Swatches = "#b4235f:Beere,#0f766e:Petrol", Optional = true }),
        ["field-date-picker"] = () => Field(new FieldTagHelper { Name = "Due", Label = "Fällig", Kind = "date-picker", Optional = true, Min = "today", Value = "2026-12-24" }),
        ["field-time-picker"] = () => Field(new FieldTagHelper { Name = "At", Label = "Uhrzeit", Kind = "time-picker", Step = "15", Required = true }),
        ["field-otp"] = () => Field(new FieldTagHelper { Name = "Code", Label = "Code", Kind = "otp", Required = true, Length = 6 }),
        ["field-number"] = () => Field(new FieldTagHelper { Name = "Count", Label = "Anzahl", Kind = "number", Min = "1", Max = "99", Step = "1", Value = 3 }),
        ["field-tel"] = () => Field(new FieldTagHelper { Name = "Phone", Label = "Telefon", Kind = "tel", Pattern = "[0-9 +]+", Optional = true }),
        ["table"] = () => Render(new TableTagHelper { Caption = "Benutzer" }, "mat-table", "<tbody><tr><td data-label=\"Name\">Anna</td></tr></tbody>"),
        ["dates"] = () => Task.FromResult(Dates()),
        ["text-helpers"] = () => Task.FromResult(string.Join("\n",
            UiHtml.Icon("star").ToString(), UiHtml.Initials("Anna Berger"), UiHtml.Number(1234567), UiHtml.Bytes(1500), UiHtml.Bytes(3_500_000), UiHtml.Bytes(null),
            new PagerModel { Page = 1, PageSize = 10, Total = 0, Url = _ => "" }.Pages.ToString(CultureInfo.InvariantCulture),
            FullToolbar().CountText, PlainToolbar().CountText) + "\n"),
    };

    /// <summary>The dates of a fixed day, read in a fixed zone (the relative ones from now: today, yesterday, a weekday, an older day, minutes, hours, days ago).</summary>
    private static string Dates()
    {
        var zone = UiDates.Zone;
        try
        {
            UiDates.Zone = TimeZoneInfo.Utc;
            var now = DateTime.UtcNow;
            string[] lines =
            [
                UiDates.Stamp(new DateTime(2026, 11, 14, 13, 47, 0, DateTimeKind.Utc)),
                UiDates.DayHeading(now), UiDates.DayHeading(now.AddDays(-1)),
                UiDates.DayHeading(new DateTime(2019, 3, 5, 12, 0, 0, DateTimeKind.Utc)),
                UiDates.Short(new DateTime(2019, 3, 5, 9, 14, 0, DateTimeKind.Utc)),
                UiDates.Ago(now), UiDates.Ago(now.AddMinutes(-1.5)), UiDates.Ago(now.AddMinutes(-5.5)), UiDates.Ago(now.AddHours(-1.5)), UiDates.Ago(now.AddHours(-5.5)),
                UiDates.Ago(now.AddDays(-1.5)), UiDates.Ago(now.AddDays(-5.5)),
            ];
            return string.Join("\n", lines) + "\n";
        }
        finally
        {
            UiDates.Zone = zone;
        }
    }

    private static ViewContext View(ModelStateDictionary? state = null, string query = "")
    {
        var http = new DefaultHttpContext();
        http.Request.Path = "/Items/Edit";
        http.Request.QueryString = new QueryString(query);
        return new ViewContext { HttpContext = http, ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), state ?? new ModelStateDictionary()) };
    }

    private static Task<string> Field(FieldTagHelper field, string? error = null)
    {
        var state = new ModelStateDictionary();
        if (error is not null)
        {
            state.AddModelError(field.Name, error);
        }

        field.ViewContext = View(state);
        return Render(field, "mat-field");
    }

    private static async Task<string> Render(TagHelper helper, string tag, string content = "")
    {
        var context = new TagHelperContext(tag, [], new Dictionary<object, object>(), "id");
        var output = new TagHelperOutput(tag, [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent().SetHtmlContent(content)));
        await helper.ProcessAsync(context, output);
        if (!output.IsContentModified)
        {
            output.Content.SetHtmlContent(content);
        }

        using var writer = new StringWriter();
        output.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer + "\n";
    }
}

/// <summary>A host of the partials in memory: one MVC action that draws a scene's partial (the form summary with two errors of the server).</summary>
internal static class KitServer
{
    private static readonly Lazy<Task<WebApplication>> App = new(StartAsync);

    public static async Task<string> DrawAsync(string scene, string culture)
    {
        var client = (await App.Value).GetTestClient();
        var html = await client.GetStringAsync($"/kit/{scene}?culture={Uri.EscapeDataString(culture)}");
        // the anti-forgery token of a form that posts is another one every time
        return System.Text.RegularExpressions.Regex.Replace(html, @"(<input name=""__RequestVerificationToken"" type=""hidden"" value="")[^""]+", "$1TOKEN").Replace("\r\n", "\n");
    }

    private static async Task<WebApplication> StartAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing", ApplicationName = typeof(KitServer).Assembly.GetName().Name });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddControllersWithViews().AddApplicationPart(typeof(FieldTagHelper).Assembly).AddApplicationPart(typeof(KitServer).Assembly);
        var app = builder.Build();
        app.Use(async (http, next) =>
        {
            var culture = http.Request.Query["culture"].ToString();
            var info = culture.Length == 0 ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(culture);
            CultureInfo.CurrentCulture = info;
            CultureInfo.CurrentUICulture = info;
            await next();
        });
        app.MapControllers();
        await app.StartAsync();
        return app;
    }
}

/// <summary>The one action of <see cref="KitServer"/>.</summary>
public sealed class KitController : Controller
{
    [HttpGet("/kit/{scene}")]
    public IActionResult Draw(string scene)
    {
        if (scene == "form-summary")
        {
            ModelState.AddModelError("Name", "Der Name fehlt.");
            ModelState.AddModelError(string.Empty, "Das ging nicht.");
            return PartialView("/Pages/Shared/_MatFormSummary.cshtml", ModelState);
        }

        var name = scene.Split('-')[0] switch
        {
            "toolbar" => "_MatToolbar",
            "views" => "_MatViews",
            "columns" => "_MatColumns",
            "pager" => "_MatPager",
            _ => "_MatEmpty",
        };
        return PartialView($"/Pages/Shared/{name}.cshtml", KitScenes.Partials[scene]());
    }
}

/// <summary>The tests that read or change MatUi's one table of texts (<see cref="UiTexts"/>) run one after the other.</summary>
[CollectionDefinition(Name)]
public sealed class UiTextsCollection
{
    public const string Name = "MatUi texts";
}
