using System.Net;
using System.Text.RegularExpressions;
using MatDesign.Core;
using MatDesign.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using ColumnsQuery = MatUi.Razor.ListQuery;

namespace MatDesign.Tests;

/// <summary>
/// LIST-19: the saved views above a list and the choice of its columns: the documentation, the markup contract of the row and its dialogs (in the examples and in what the partials of MatUi
/// draw), the CSS, the script and what <c>ListQuery.Columns</c> reads (clicks, keys and widths are held by tests/e2e/run.js in a browser).
/// </summary>
[Collection(UiTextsCollection.Name)]
public sealed partial class ViewsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string Js = TestPaths.ReadToolkit("js/matui.js");
    private static readonly string Css = TestPaths.ReadToolkit("css/matui.lists.css");
    private static readonly string Adopting = File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "docs", "ADOPTING.md"));

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex BlockComment();

    [GeneratedRegex(@"<a class=""(mat-views__item[^""]*)"" href=""([^""]+)""( aria-current=""page"")?>")]
    private static partial Regex Item();

    [GeneratedRegex(@"<li class=""mat-item"" data-item-key=""([^""]+)"">(.*?)</li>", RegexOptions.Singleline)]
    private static partial Regex Row();

    private static ComponentDoc Views => ComponentCatalog.All.Single(c => c.Id == "views");

    private static ComponentDoc Columns => ComponentCatalog.All.Single(c => c.Id == "columns");

    /// <summary>The rows of saved views: the examples of the catalogue and what the partial draws.</summary>
    public static TheoryData<string> Rows() => ["example-0", "example-1", "views", "views-changed"];

    private static async Task<string> Markup(string which)
        => which.StartsWith("example-", StringComparison.Ordinal) ? Views.Examples[which[^1] - '0'].Html : which == "columns-example" ? Columns.Examples[0].Html : await RazorKitGoldenTests.DrawAsync(which, "en-US");

    /// <summary>The markup of one dialog, a dialog inside it left out.</summary>
    private static string Dialog(string html, string id)
    {
        var from = html.IndexOf($"id=\"{id}\" aria-labelledby=\"{id}-title\"", StringComparison.Ordinal);
        Assert.True(from > 0, $"there is no dialog {id}");
        var depth = 1;
        var body = new System.Text.StringBuilder();
        foreach (Match part in Regex.Matches(html[from..], @"<dialog\b|</dialog>|[^<]+|<"))
        {
            depth += part.Value == "<dialog" ? 1 : part.Value == "</dialog>" ? -1 : 0;
            if (depth == 0)
            {
                break;
            }

            if (depth == 1 && part.Value != "</dialog>")
            {
                body.Append(part.Value);
            }
        }

        return body.ToString();
    }

    /// <summary>The words on the buttons of the foot of a dialog, in their order.</summary>
    private static List<string> Foot(string dialog)
    {
        var foot = dialog[dialog.IndexOf("mat-dialog__foot", StringComparison.Ordinal)..];
        return Regex.Matches(foot, @"<(button|a)\b.*?</\1>|mat-btn-row__spacer", RegexOptions.Singleline)
            .Select(m => m.Value == "mat-btn-row__spacer" ? "|" : Regex.Replace(m.Value, "<[^>]+>", string.Empty).Trim()).ToList();
    }

    [Fact]
    public void The_two_components_are_documented_next_to_the_toolbar_and_follow_the_rule()
    {
        var order = ComponentCatalog.All.Where(c => c.Group == "Lists and data").Select(c => c.Id).ToList();
        Assert.Equal(order.IndexOf("toolbar") + 1, order.IndexOf("views"));
        Assert.Equal(order.IndexOf("views") + 1, order.IndexOf("columns"));
        Assert.Equal(["LIST-19", "LIST-19"], new[] { Views.Rules[0], Columns.Rules[0] });

        var rule = RuleBook.Get("LIST-19");
        Assert.NotNull(rule);
        Assert.Equal(RuleLevel.May, rule.Level);
        Assert.Equal(RuleBook.Design, rule.Source);
        Assert.Contains("`mat-views`", rule.Statement);
        Assert.Contains("never edited in the row (LIST-01)", rule.Statement);
        Assert.All(Regex.Matches(rule.Statement, @"\b[A-Z]+-\d\d\b").Select(m => m.Value), id => Assert.NotNull(RuleBook.Get(id)));
        // the order of a list begins with the row
        Assert.Contains("saved views (LIST-19), toolbar, applied chips", RuleBook.Get("LIST-05")!.Statement);
        Assert.Contains("LIST-19", PatternCatalog.All.Single(p => p.Id == "list").Rules);
        Assert.Contains("| `<partial name=\"_MatViews\" model=\"SavedViewsModel\" />` |", File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "docs", "RAZOR.md")));
        Assert.Contains("**Saved views** (`LIST-19`, optional)", Adopting);
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public async Task The_row_is_a_nav_with_a_name_every_view_is_a_link_and_one_is_the_current_one(string which)
    {
        var html = await Markup(which);
        Assert.Matches(@"<nav class=""mat-views""[^>]* aria-label=""[^""]+"" data-views>", html);
        var nav = html[..html.IndexOf("</nav>", StringComparison.Ordinal)];
        var items = Item().Matches(nav);
        Assert.InRange(items.Count, 2, 5);
        Assert.Equal(items.Count, Regex.Matches(nav, @"class=""mat-views__item\b").Count);
        var current = Assert.Single(items, i => i.Groups[3].Success);
        Assert.Equal(["is-active"], items.Where(i => i.Groups[1].Value.Contains("is-active")).Select(_ => "is-active"));
        Assert.Contains("is-active", current.Groups[1].Value);

        // changed is a dot and a word, and only then the current view can be saved: a form that posts its key and the state of the list
        var changed = current.Groups[1].Value.Contains("is-changed");
        Assert.Equal(changed, nav.Contains("<span class=\"mat-sr-only\">changed</span>"));
        Assert.Equal(changed, nav.Contains("<form class=\"mat-views__save\" method=\"post\""));
        Assert.Equal(which is "example-1" or "views-changed", changed);
        Assert.Equal(changed ? 1 : 0, Regex.Matches(nav, @"<input type=""hidden"" name=""view"" value=""(waiting|open)"" />").Count);
        Assert.Equal(changed, nav.Contains("<input type=\"hidden\" name=\"q\""));
    }

    [Theory]
    [InlineData("example-0", "sv-new", "sv-manage")]
    [InlineData("views", "invoices-view-new", "invoices-views-manage")]
    public async Task The_dialogs_have_their_buttons_in_the_order_of_the_rules_and_a_name_has_forty_characters(string which, string create, string manage)
    {
        var html = await Markup(which);
        Assert.Contains($"data-dialog-open=\"{create}\" aria-haspopup=\"dialog\"", html);
        Assert.Contains($"data-dialog-open=\"{manage}\" aria-haspopup=\"dialog\"", html);

        var newView = Dialog(html, create);
        Assert.Equal(["Save", "Cancel"], Foot(newView));
        Assert.Matches(@"<form class=""mat-dialog__form"" method=""post"" [^>]*data-validate", newView);
        Assert.Matches(@"name=""name""[^>]* maxlength=""40"" required autofocus", newView);
        Assert.Contains("name=\"default\" value=\"true\"", newView);
        Assert.Contains("<input type=\"hidden\" name=\"status\" value=\"open\" />", newView);

        var views = Dialog(html, manage);
        Assert.Equal(["Apply", "Cancel"], Foot(views));
        Assert.Contains("data-itemlist data-reorder>", views);
    }

    [Fact]
    public async Task Everyone_is_offered_only_when_the_app_has_shared_views()
    {
        Assert.DoesNotContain("name=\"shared\"", await Markup("views"));
        Assert.Contains("name=\"shared\" value=\"true\"", await Markup("views-changed"));
    }

    [Theory]
    [InlineData("example-0", "sv-manage", "all")]
    [InlineData("views", "invoices-views-manage", "all")]
    public async Task A_view_can_be_moved_renamed_and_deleted_and_one_of_the_app_cannot(string which, string manage, string given)
    {
        var html = await Markup(which);
        var dialog = Dialog(html, manage);
        var rows = Row().Matches(dialog).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        Assert.True(rows.Count >= 3);
        foreach (var (key, row) in rows)
        {
            if (key == given)
            {
                Assert.DoesNotContain("<button", row);
                Assert.DoesNotContain("<input", row);
                continue;
            }

            // the handle first, then the name; the order is a hidden field, so it is sent as the rows stand
            Assert.Matches(@"^\s*<div class=""mat-item__row"">\s*<button type=""button"" class=""mat-item__handle"" aria-label=""Move [^""]+""", row);
            Assert.Contains($"<input type=\"hidden\" name=\"order\" value=\"{key}\" />", row);
            // the name is changed in a dialog of its own, never in the row (LIST-01)
            Assert.DoesNotContain("type=\"text\"", row);
            Assert.Matches(@"data-dialog-open=""[^""]+"" aria-haspopup=""dialog"" aria-label=""Rename ", row);
            Assert.Matches($@"<input class=""mat-input"" type=""text"" [^>]*name=""rename\[{key}\]""[^>]* maxlength=""40"" required", html);
            // deleting asks first and does not check the names
            Assert.Matches($@"<button type=""submit""[^>]* name=""delete"" value=""{key}"" formnovalidate[^>]* data-confirm=""[^""]+\?"" data-confirm-danger data-confirm-ok=""Delete"">", row);
        }

        // the views of the app stand in a group of their own, before the others
        Assert.Matches(@"data-reorder>\s*<li class=""mat-itemlist__group"">\s*<ul class=""mat-itemlist__items"">\s*<li class=""mat-item"" data-item-key=""all"">", dialog);
        // Enter in a name presses the first submit button of the form: it is one that saves
        var form = html[html.IndexOf("<form", html.IndexOf($"id=\"{manage}\"", StringComparison.Ordinal), StringComparison.Ordinal)..];
        Assert.StartsWith("<button type=\"submit\" class=\"mat-btn mat-btn--primary\">", form[form.IndexOf("<button type=\"submit\"", StringComparison.Ordinal)..]);
    }

    [Theory]
    [InlineData("columns-example", "co-columns", "name")]
    [InlineData("columns", "invoices-columns", "number")]
    public async Task The_columns_are_a_get_form_with_a_check_per_row_in_the_order_of_the_rows(string which, string id, string fixedKey)
    {
        var dialog = Dialog(await Markup(which), id);
        Assert.Matches(@"<form class=""mat-dialog__form"" method=""get""", dialog);
        Assert.Equal(["Apply", "Cancel", "|", "Reset"], Foot(dialog));
        var rows = Row().Matches(dialog);
        Assert.Equal(4, rows.Count);
        Assert.All(rows, m =>
        {
            var (key, row) = (m.Groups[1].Value, m.Groups[2].Value);
            Assert.Contains("class=\"mat-item__handle\"", row);
            if (key == fixedKey)
            {
                // always there: a check that is on and cannot be changed sends nothing, the hidden field does
                Assert.Matches(@"type=""checkbox"" id=""[^""]+"" checked disabled />", row);
                Assert.Contains($"<input type=\"hidden\" name=\"cols\" value=\"{key}\" />", row);
            }
            else
            {
                Assert.Matches($@"type=""checkbox"" id=""[^""]+"" name=""cols"" value=""{key}""( checked(=""checked"")?)? />", row);
            }
        });
        Assert.Equal(fixedKey, rows[0].Groups[1].Value);
    }

    [Fact]
    public async Task The_state_of_the_list_goes_along_without_what_the_dialog_itself_decides()
    {
        var columns = await Markup("columns");
        Assert.Contains("<input type=\"hidden\" name=\"view\" value=\"open\" />", columns);
        Assert.DoesNotContain("number,customer,total", columns);
        Assert.DoesNotContain("name=\"q\"", columns); // an empty value is no state

        // the key of the view is sent by Save view only: a new view is no longer the old one
        Assert.DoesNotContain("name=\"view\"", await Markup("views"));
        Assert.Single(Regex.Matches(await Markup("views-changed"), "name=\"view\""));
    }

    [Fact]
    public async Task A_form_that_posts_carries_the_token_of_the_app()
    {
        Assert.Equal(3, Regex.Matches(await Markup("views-changed"), "name=\"__RequestVerificationToken\"").Count);
        Assert.DoesNotContain("__RequestVerificationToken", await Markup("columns"));
    }

    [Fact]
    public async Task The_toolbar_has_the_button_only_when_it_is_given_the_dialog()
    {
        Assert.Contains("data-dialog-open=\"invoices-columns\"", await Markup("toolbar-columns"));
        Assert.DoesNotContain("Columns", await Markup("toolbar-full"));
        Assert.DoesNotContain("Columns", await Markup("toolbar-plain"));
    }

    [Theory]
    [InlineData("", "number,customer,total")] // nothing chosen: the list's own columns
    [InlineData("?cols=", "number,customer,total")]
    [InlineData("?cols=nothing,known", "number,customer,total")]
    [InlineData("?cols=number&cols=due&cols=customer", "number,due,customer")] // the form of the dialog
    [InlineData("?cols=due,number,customer", "due,number,customer")] // a link: the order stays
    [InlineData("?cols=due,%20customer,,due,secret", "number,due,customer")] // unknown and double keys go, the fixed column stays
    [InlineData("?cols=DUE,total", "number,total")]
    public void The_columns_of_an_address_are_the_known_ones_in_their_order(string query, string expected)
    {
        var request = new DefaultHttpContext().Request;
        request.QueryString = new QueryString(query);
        string[] allowed = ["number", "customer", "total", "due"];
        Assert.Equal(expected.Split(','), ColumnsQuery.Columns(request, allowed, ["number", "customer", "total"], "number"));
    }

    [Fact]
    public void The_row_stands_first_in_a_list_and_scrolls_in_itself()
    {
        Assert.Contains(".mat-list > .mat-views { order: -1; }", Css);
        var from = Css.IndexOf("/* ---- Saved views (LIST-19)", StringComparison.Ordinal);
        var to = Css.IndexOf("/* ---- Context menu", StringComparison.Ordinal);
        Assert.True(from > Css.IndexOf("/* ---- Tabs", StringComparison.Ordinal) && to > from && to < Css.IndexOf("/* ---- Lists of rows (LIST-15)", StringComparison.Ordinal), "the CSS of the views is not between the tabs and the context menu");
        var style = BlockComment().Replace(Css[from..to], string.Empty);
        Assert.Matches(@"\.mat-views__list \{[^}]*min-width: 0;[^}]*overflow-x: auto;", style);
        // it looks like a tab and takes the properties of the tabs
        Assert.Contains("min-height: var(--mat-tabs-height, var(--mat-control-h))", style);
        Assert.Contains("border-bottom: var(--mat-tabs-indicator-width, 2px) solid transparent", style);
        Assert.Contains(".mat-views__item.is-changed::after", style);
        Assert.Contains("@media (max-width: 600px)", style);
        Assert.DoesNotMatch(@"#[0-9a-fA-F]{3,8}\b|rgba?\(", style);
        Assert.DoesNotContain("!important", style);
    }

    [Fact]
    public void The_script_stores_nothing_is_documented_and_started_with_the_page()
    {
        var from = Js.IndexOf("saved views (LIST-19, matui.lists.css)", StringComparison.Ordinal);
        var to = Js.IndexOf("  // a meter is filled by data", StringComparison.Ordinal);
        Assert.True(from > 0 && to > from, "the section of the views was not found before init");
        var script = Js[from..to];
        // the section is inside slices that other tests read
        foreach (var part in new[] { "/*", ".style.", "innerHTML", "outerHTML", "insertAdjacentHTML", "'*'", "localStorage", "sessionStorage", "http:", "https:" })
        {
            Assert.DoesNotContain(part, script);
        }

        Assert.Contains("  var views = { init: initViews };", script);
        Assert.Contains("    views: views,", Js);
        var init = Js[Js.IndexOf("  function init() {", StringComparison.Ordinal)..];
        Assert.Contains("initViews();", init[..init.IndexOf("\n  }", StringComparison.Ordinal)]);
        Assert.Contains("initViews(scope);", Js[Js.IndexOf("    refresh: function (scope)", StringComparison.Ordinal)..]);
        var header = Js[..Js.IndexOf("(function () {", StringComparison.Ordinal)];
        Assert.Contains("data-views ", header);
        Assert.Contains("MatUi.views.init", header);
        Assert.Contains("mat-views", File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "CHANGELOG.md")));
    }

    [Fact]
    public async Task The_sample_list_has_the_row_and_the_columns_only_when_it_is_asked_for_them()
    {
        using var client = factory.CreateClient();
        Assert.DoesNotContain("mat-views", await client.GetStringAsync("/Preview?view=list"));

        var html = await client.GetStringAsync("/Preview?view=list&views=1&saved=review&status=Review&cols=date&cols=name");
        Assert.Matches(@"<a class=""mat-views__item is-active is-changed"" href=""[^""]*saved=review[^""]*"" aria-current=""page"">\s*<span>Needs review</span>\s*<span class=""mat-badge mat-badge--warn"">3</span>", html);
        Assert.Contains("<thead><tr><th scope=\"col\">Date</th><th scope=\"col\">Name</th><th scope=\"col\"><span class=\"mat-sr-only\">Actions</span></th></tr></thead>", Regex.Replace(html, @">\s+<", "><"));
        Assert.DoesNotContain("is-changed", await client.GetStringAsync("/Preview?view=list&views=1&saved=review&status=Review"));

        // the sample keeps nothing: its forms come back to the list
        using var still = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var answer = await still.PostAsync("/api/demo/views?view=list&views=1&saved=review", new FormUrlEncodedContent([new("order", "failed")]));
        Assert.Equal(HttpStatusCode.Redirect, answer.StatusCode);
        Assert.Equal("/Preview?view=list&views=1&saved=review", answer.Headers.Location!.OriginalString);
    }
}
