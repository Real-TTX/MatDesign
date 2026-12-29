using System.Net;
using System.Text.RegularExpressions;
using MatDesign.Core;
using MatDesign.Web.Services;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MatDesign.Tests;

/// <summary>
/// LIST-20: a list with a read-only preview beside it: the documentation, the markup contract (in the examples, in the sample app and in what the demo endpoint answers), the CSS and the script
/// (clicks, keys, the address and the widths are held by tests/e2e/run.js in a browser).
/// </summary>
public sealed partial class SplitTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string Js = TestPaths.ReadToolkit("js/matui.js");
    private static readonly string Css = TestPaths.ReadToolkit("css/matui.lists.css");
    private static readonly string Adopting = File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "docs", "ADOPTING.md"));

    [GeneratedRegex(@"<(tr|li)\b([^>]*\bdata-split-url=""[^""]*""[^>]*)>(.*?)</\1>", RegexOptions.Singleline)]
    private static partial Regex Row();

    [GeneratedRegex(@"<aside class=""mat-split__pane"" id=""([^""]+)"" aria-label=""([^""]+)"">(.*?)</aside>", RegexOptions.Singleline)]
    private static partial Regex Pane();

    [GeneratedRegex(@"\b(\w+): '((?:[^'\\]|\\.)*)'")]
    private static partial Regex Text();

    [GeneratedRegex(@"spText\('(\w+)'")]
    private static partial Regex TextCall();

    private static ComponentDoc Split => ComponentCatalog.All.Single(c => c.Id == "split");

    /// <summary>The section of the script: the preview and printing.</summary>
    private static string Script
    {
        get
        {
            var from = Js.IndexOf("a list with a preview beside it, and printing (LIST-20, SHELL-23)", StringComparison.Ordinal);
            var to = Js.IndexOf("  // a meter is filled by data", StringComparison.Ordinal);
            Assert.True(from > 0 && to > from, "the section of the preview was not found before init");
            return Js[from..to];
        }
    }

    private static string Attribute(string tag, string name) => WebUtility.HtmlDecode(Regex.Match(tag, $@"\b{name}=""([^""]*)""").Groups[1].Value);

    [Fact]
    public void The_component_is_documented_among_the_lists_and_follows_the_rule()
    {
        var order = ComponentCatalog.All.Where(c => c.Group == "Lists and data").Select(c => c.Id).ToList();
        Assert.True(order.IndexOf("split") > order.IndexOf("table"), "the preview stands behind the table");
        Assert.Equal("LIST-20", Split.Rules[0]);
        Assert.Contains("LIST-01", Split.Rules);

        var rule = RuleBook.Get("LIST-20");
        Assert.NotNull(rule);
        Assert.Equal((RuleLevel.May, RuleBook.Design), (rule.Level, rule.Source));
        Assert.Contains("read only", rule.Statement);
        Assert.Contains("1200 px", rule.Statement);
        Assert.Contains("ordinary link to the page of its item (LIST-09)", rule.Statement);
        Assert.All(Regex.Matches(rule.Statement, @"\b[A-Z]\w+-\d\d\b").Select(m => m.Value), id => Assert.NotNull(RuleBook.Get(id)));
        // the rule of the owner stays as it is: an item has a page of its own
        Assert.Equal(RuleBook.Owner, RuleBook.Get("LIST-01")!.Source);

        var list = PatternCatalog.All.Single(p => p.Id == "list");
        Assert.Contains("LIST-20", list.Rules);
        Assert.Contains("**Preview beside a list** (`LIST-20`, optional)", Adopting);
        Assert.Contains("| `data-sp-<name>` |", Adopting);
        Assert.Contains("mat-split", File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "CHANGELOG.md")));
    }

    [Fact]
    public void Every_row_is_a_link_to_its_page_and_says_where_its_preview_is()
    {
        Assert.Equal(3, Split.Examples.Count);
        foreach (var example in Split.Examples)
        {
            var rows = Row().Matches(example.Html);
            Assert.InRange(rows.Count, 2, 3);
            Assert.Equal(rows.Count, Regex.Matches(example.Html, "data-split-key=").Count);
            Assert.All(rows, r =>
            {
                Assert.Matches(@"(<td class=""mat-table__primary""[^>]*><a |<a class=""mat-item__main"" )href=""#split""", r.Value);
                Assert.StartsWith($"/api/demo/preview?item={Attribute(r.Groups[2].Value, "data-split-key")}", Attribute(r.Groups[2].Value, "data-split-url"));
            });
            // the row that is shown is told by its tint and by its attribute, and only when something is shown
            var shown = example.Html.Contains("mat-split__head");
            Assert.Equal(shown ? 1 : 0, rows.Count(r => r.Groups[2].Value.Contains("is-selected") && r.Groups[2].Value.Contains("aria-current=\"true\"")));
            Assert.Equal(shown ? 1 : 0, Regex.Matches(example.Html, "aria-current=").Count);
        }

        // three previews on one page need three names in its address
        Assert.Equal(["", "document", "contract"], Split.Examples.Select(e => Attribute(e.Html, "data-split-param")));
    }

    [Fact]
    public async Task The_preview_has_a_name_a_title_a_link_to_the_page_and_nothing_to_edit()
    {
        using var client = factory.CreateClient();
        var answer = await client.GetAsync("/api/demo/preview?item=insurance-policy&theme=dark&other=%22%3E");
        Assert.Equal("text/html", answer.Content.Headers.ContentType!.MediaType);
        var piece = await answer.Content.ReadAsStringAsync();
        Assert.Contains("href=\"/Preview?theme=dark&amp;view=form\"", piece);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/demo/preview?item=nothing")).StatusCode);

        var panes = Split.Examples.Select(e => Pane().Match(e.Html)).ToList();
        Assert.All(panes, p => Assert.Equal("Preview", p.Groups[2].Value));
        foreach (var html in panes.Take(2).Select(p => p.Groups[3].Value).Append(piece))
        {
            Assert.DoesNotMatch(@"<(input|select|textarea|form)\b|contenteditable", html);
            var head = html[html.IndexOf("<header class=\"mat-split__head\">", StringComparison.Ordinal)..html.IndexOf("</header>", StringComparison.Ordinal)];
            Assert.Matches(@"<h2 class=""mat-split__title"">[^<]+</h2>", head);
            Assert.Matches(@"<a class=""[^""]*mat-split__open"" href=""[^""]+"" aria-label=""[^""]+""", head);
            Assert.Matches(@"<button type=""button""[^>]* data-split-close aria-label=""[^""]+""", head);
            Assert.Contains("class=\"mat-split__body", html);
            Assert.Contains("class=\"mat-split__side", html);
        }

        // the button Print prints the preview it stands in
        Assert.All(panes.Take(2), p => Assert.Contains($"data-print=\"#{p.Groups[1].Value}\"", p.Groups[3].Value));
        Assert.Contains("class=\"mat-empty\"", panes[2].Groups[3].Value);
    }

    [Fact]
    public async Task The_sample_list_draws_the_preview_of_the_address_without_the_script()
    {
        using var client = factory.CreateClient();
        Assert.DoesNotContain("mat-split", await client.GetStringAsync("/Preview?view=list"));

        var empty = await client.GetStringAsync("/Preview?view=list&split=1");
        Assert.DoesNotContain("aria-current=\"true\"", empty);
        Assert.Contains("Choose a row to see it here.", empty);

        var chosen = await client.GetStringAsync("/Preview?view=list&split=1&sel=insurance-policy");
        Assert.DoesNotContain("Choose a row to see it here.", chosen);
        Assert.Contains("<h2 class=\"mat-split__title\">Insurance policy</h2>", chosen);
        var row = Assert.Single(Row().Matches(chosen), r => r.Groups[2].Value.Contains("aria-current=\"true\""));
        Assert.Contains("data-split-key=\"insurance-policy\"", row.Groups[2].Value);
        Assert.Contains("class=\"is-selected\"", row.Groups[2].Value);
        // what was typed into the address is no preview
        Assert.Contains("Choose a row to see it here.", await client.GetStringAsync("/Preview?view=list&split=1&sel=%3Cb%3E"));
    }

    [Fact]
    public void The_preview_is_there_from_1200_pixels_and_only_on_the_screen()
    {
        var from = Css.IndexOf("/* ---- A list with a preview beside it (LIST-20)", StringComparison.Ordinal);
        var to = Css.IndexOf("/* ---- Lists of rows (LIST-15)", StringComparison.Ordinal);
        Assert.True(from > 0 && to > from, "the CSS of the preview is not before the rows");
        var style = Css[from..to];
        Assert.Contains("\n.mat-split__pane { display: none; }\n@media screen and (min-width: 1200px) {", style);
        // the compact density (docs/ADOPTING.md 2b) is the only other block: it says how tight the preview is, not where it is drawn
        var media = Regex.Matches(style, @"@media [^{]+").Select(m => m.Value.Trim()).ToList();
        Assert.Single(media, "@media (pointer: fine)");
        Assert.All(media.Where(m => m != "@media (pointer: fine)"), m => Assert.StartsWith("@media screen and (min-width: 1", m));
        var compact = style[style.IndexOf("@media (pointer: fine)", StringComparison.Ordinal)..];
        Assert.DoesNotContain("display:", compact);
        foreach (var part in new[] { ".mat-split {", ".mat-split__head {", ".mat-split__title {", ".mat-split__actions {", ":is(.mat-split__body, .mat-split__side) {" })
        {
            Assert.Contains($":where(:root[data-density=\"compact\"]) {part}", compact);
        }

        Assert.Contains("minmax(min(420px, 50%), 1fr) minmax(0, var(--mat-split-pane, 46%))", style);
        Assert.Contains(".mat-split.is-closed > .mat-split__pane { display: none; }", style);
        Assert.Contains("@media screen and (min-width: 1500px)", style);
        Assert.Contains("matchMedia('(min-width: 1200px)')", Script);
        Assert.DoesNotContain("!important", style);
        Assert.Equal(["--mat-split-gap", "--mat-split-pane"], ComponentProperties.Parse(Css).Where(p => p.Component == "split").Select(p => p.Name).Order());
    }

    [Fact]
    public void The_script_speaks_two_languages_and_every_text_can_be_changed()
    {
        var table = Regex.Match(Script, @"var SP_TEXT = \{\s*en: \{(.*?)\},\s*de: \{(.*?)\}\s*\};", RegexOptions.Singleline);
        Assert.True(table.Success, "SP_TEXT was not found");
        var en = Text().Matches(table.Groups[1].Value).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        var de = Text().Matches(table.Groups[2].Value).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        Assert.Equal(en.Keys.Order(), de.Keys.Order());
        Assert.Equal(TextCall().Matches(Script).Select(m => m.Groups[1].Value).Distinct().Order(), en.Keys.Order());
        Assert.All(en, t => Assert.Equal(t.Value.Contains("{0}"), de[t.Key].Contains("{0}")));
        Assert.Equal(["Vorschau", "Vorschau schließen", "Auf eigener Seite öffnen"], [de["preview"], de["close"], de["open"]]);
        Assert.Contains("root.getAttribute('data-sp-' + key)", Script);
    }

    [Fact]
    public void The_script_loads_from_its_own_origin_only_and_puts_nodes_in_not_text()
    {
        Assert.Contains("return url.origin === location.origin ? url : null;", Script);
        Assert.Contains("mode: 'same-origin'", Script);
        Assert.Single(Regex.Matches(Script, @"\bfetch\("));
        Assert.Contains("new DOMParser().parseFromString(text, 'text/html')", Script);
        Assert.Contains("pane.replaceChildren.apply(pane, nodes);", Script);
        Assert.Contains("window.MatUi.refresh(pane);", Script);
        Assert.Contains("history.replaceState(", Script);
        // the section is inside slices that other tests read, and a name is never made from parts
        foreach (var part in new[] { "/*", ".style.", "innerHTML", "outerHTML", "insertAdjacentHTML", "'*'", "localStorage", "sessionStorage", "http:", "https:", "'mat-split__' +", "'mat:' +", "'is-' +" })
        {
            Assert.DoesNotContain(part, Script);
        }

        var init = Js[Js.IndexOf("  function init() {", StringComparison.Ordinal)..];
        Assert.Contains("initSplits();", init[..init.IndexOf("\n  }", StringComparison.Ordinal)]);
        Assert.Contains("initSplits(scope);", Js[Js.IndexOf("    refresh: function (scope)", StringComparison.Ordinal)..]);
        Assert.Contains("    split: split,", Js);
        var header = Js[..Js.IndexOf("(function () {", StringComparison.Ordinal)];
        foreach (var part in new[] { "data-split ", "data-split-url", "data-split-key", "data-split-param", "data-split-close", "data-sp-<name>", "MatUi.split.init", "mat:split-select", "mat:split-loaded", "mat:split-close" })
        {
            Assert.Contains(part, header);
        }
    }
}
