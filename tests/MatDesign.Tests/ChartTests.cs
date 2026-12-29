using System.Globalization;
using System.Text.RegularExpressions;
using MatDesign.Core;
using MatDesign.Web.Services;

namespace MatDesign.Tests;

/// <summary>TABLE-06: the chart, its documentation, its markup contract (a figure with one table), its texts, its script and its CSS (the drawing itself is held by tests/e2e/run.js in a browser).</summary>
public partial class ChartTests
{
    private static readonly string Js = TestPaths.ReadToolkit("js/matui.js");
    private static readonly string Css = TestPaths.ReadToolkit("css/matui.controls.css");
    private static readonly string Adopting = File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "docs", "ADOPTING.md"));

    [GeneratedRegex(@"(?s)var CH_TEXT = \{\s*en: \{(.*?)\},\s*de: \{(.*?)\}\s*\};")]
    private static partial Regex Texts();

    [GeneratedRegex(@"\b([a-z]+): '((?:[^'\\]|\\.)*)'")]
    private static partial Regex Text();

    [GeneratedRegex(@"chText\((?:on \? )?'([a-z]+)'(?: : '([a-z]+)')?")]
    private static partial Regex TextCall();

    [GeneratedRegex(@"<td([^>]*)>([^<]*)</td>")]
    private static partial Regex Cell();

    [GeneratedRegex(@"<tr[^>]*>.*?</tr>", RegexOptions.Singleline)]
    private static partial Regex Row();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex BlockComment();

    [GeneratedRegex(@"(?<selector>[^{}]+)\{(?<body>[^{}]*)\}")]
    private static partial Regex Rule();

    private static ComponentDoc Component => ComponentCatalog.All.Single(c => c.Id == "chart");

    public static TheoryData<int> Examples()
    {
        var data = new TheoryData<int>();
        data.AddRange([.. Enumerable.Range(0, Component.Examples.Count)]);
        return data;
    }

    /// <summary>The script of the chart, from its heading to the heading of the menus in a shell's bar.</summary>
    private static string Script
    {
        get
        {
            var from = Js.IndexOf("chart (TABLE-06, matui.controls.css)", StringComparison.Ordinal);
            var to = Js.IndexOf("the menus of a page in a shell's bar", StringComparison.Ordinal);
            Assert.True(from > 0 && to > from, "the section of the chart was not found");
            return Js[from..to];
        }
    }

    /// <summary>The rules of the chart in the stylesheet, comments left out: behind the stats, before the timeline.</summary>
    private static string Style
    {
        get
        {
            var from = Css.IndexOf("/* ---- Chart (TABLE-06)", StringComparison.Ordinal);
            var to = Css.IndexOf("/* ---- Timeline", StringComparison.Ordinal);
            Assert.True(from > Css.IndexOf(".mat-stats {", StringComparison.Ordinal) && to > from, "the CSS of the chart was not found between the stats and the timeline");
            return BlockComment().Replace(Css[from..to], string.Empty);
        }
    }

    [Fact]
    public void The_chart_is_documented_among_the_content_and_follows_its_rule()
    {
        Assert.Equal("Content", Component.Group);
        Assert.Equal("TABLE-06", Component.Rules[0]);
        Assert.True(Component.Examples.Count >= 4);
        var order = ComponentCatalog.All.Where(c => c.Group == "Content").Select(c => c.Id).ToList();
        Assert.Equal(order.IndexOf("meter") + 1, order.IndexOf("chart"));

        var rule = RuleBook.Get("TABLE-06");
        Assert.NotNull(rule);
        Assert.Equal(RuleLevel.Should, rule.Level);
        Assert.Equal(RuleBook.Design, rule.Source);
        Assert.Contains("mat-chart", rule.Statement);
        Assert.Contains("at most four series, a ring at most six segments", rule.Statement);
        Assert.True(rule.Statement.Length <= 1200, $"the statement has {rule.Statement.Length} characters");
        // the rule cites what exists
        Assert.All(Regex.Matches(rule.Statement, @"\b[A-Z]+-\d\d\b").Select(m => m.Value), id => Assert.NotNull(RuleBook.Get(id)));
        // the dashboard has one, as a pattern and as a page
        Assert.Contains("TABLE-06", PatternCatalog.All.Single(p => p.Id == "dashboard").Rules);
        Assert.Contains("<figure class=\"mat-chart\" data-chart=\"bar\">", File.ReadAllText(TestPaths.Web("Pages/Preview.cshtml")));
    }

    [Fact]
    public void The_examples_show_every_kind_with_a_stack_an_area_a_running_period_and_a_value_below_zero()
    {
        var all = string.Join("\n", Component.Examples.Select(e => e.Html));
        foreach (var part in new[] { "data-chart=\"bar\"", "data-chart=\"line\"", "data-chart=\"ring\"", " data-stacked", " data-area", "<tr data-partial>", "data-value=\"-", " data-unit=\"", " data-chart-max=\"100\"", "<tfoot>", "mat-chart--sm" })
        {
            Assert.Contains(part, all);
        }
    }

    [Theory]
    [MemberData(nameof(Examples))]
    public void An_example_is_a_figure_with_a_name_and_one_table_whose_cells_have_their_label_their_text_and_their_number(int index)
    {
        var html = Component.Examples[index].Html;
        Assert.StartsWith("<figure class=\"mat-chart", html);
        Assert.EndsWith("</figure>", html.TrimEnd());
        Assert.Single(Regex.Matches(html, "<figure"));
        Assert.Matches(@"<figure[^>]* data-chart=""(bar|line|ring)""[^>]*>\s*<figcaption class=""mat-chart__title"">[^<]+</figcaption>\s*<table", html);
        Assert.Single(Regex.Matches(html, "<table"));
        Assert.Contains("<table class=\"mat-table mat-chart__data\">", html);
        // what the script draws is not in the markup: a page without it has the table and nothing that waits for it
        Assert.DoesNotContain("<svg", html);
        Assert.DoesNotContain("<button", html);
        Assert.DoesNotContain("style=", html);

        // the head: the name of the categories, then one name for each series, at most four (a ring has one)
        var head = Regex.Match(html, @"<thead><tr>(.*?)</tr></thead>").Groups[1].Value;
        var names = Regex.Matches(head, @"<th scope=""col""[^>]*>([^<]+)</th>").Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(Regex.Matches(head, "<th").Count, names.Count);
        var ring = html.Contains("data-chart=\"ring\"", StringComparison.Ordinal);
        Assert.InRange(names.Count - 1, 1, ring ? 1 : 4);

        var rows = Row().Matches(html[html.IndexOf("<tbody>", StringComparison.Ordinal)..]).Select(m => m.Value).ToList();
        Assert.InRange(rows.Count, 2, ring ? 7 : 12);
        Assert.All(rows, row =>
        {
            Assert.Single(Regex.Matches(row, @"<th scope=""row"">[^<]+</th>"));
            var cells = Cell().Matches(row).ToList();
            Assert.Equal(names.Count - 1, cells.Count);
            Assert.Equal(Regex.Matches(row, "<td").Count, cells.Count);
            for (var i = 0; i < cells.Count; i++)
            {
                // the label is the name of the series (TABLE-02), the number has a point, the text is the number as a person reads it
                Assert.Equal(names[i + 1], Regex.Match(cells[i].Groups[1].Value, @"data-label=""([^""]*)""").Groups[1].Value);
                var raw = Regex.Match(cells[i].Groups[1].Value, @"data-value=""([^""]*)""").Groups[1].Value;
                Assert.True(double.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value), $"'{raw}' is not a number");
                var text = Regex.Replace(cells[i].Groups[2].Value, @"[^\d.-]", string.Empty);
                Assert.Equal(value, double.Parse(text, CultureInfo.InvariantCulture));
            }
        });
    }

    [Fact]
    public void The_foot_of_the_ring_is_the_sum_of_its_segments()
    {
        var html = Component.Examples.Single(e => e.Html.Contains("data-chart=\"ring\"", StringComparison.Ordinal)).Html;
        static double Sum(string part) => Regex.Matches(part, @"data-value=""([^""]+)""").Sum(m => double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture));
        var foot = html.IndexOf("<tfoot>", StringComparison.Ordinal);
        Assert.Equal(Sum(html[..foot]), Sum(html[foot..]));
        Assert.InRange(Regex.Matches(html[..foot], @"<th scope=""row"">").Count, 2, 6);
    }

    [Fact]
    public void The_chart_has_every_text_in_both_languages_and_asks_only_for_texts_that_exist()
    {
        var match = Texts().Match(Js);
        Assert.True(match.Success, "the text tables of the chart were not found");
        var en = Text().Matches(match.Groups[1].Value).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        var de = Text().Matches(match.Groups[2].Value).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        Assert.Equal(en.Keys.Order(), de.Keys.Order());
        var asked = TextCall().Matches(Script).SelectMany(m => new[] { m.Groups[1].Value, m.Groups[2].Value }).Where(k => k.Length > 0).Distinct().Order();
        Assert.Equal(asked, en.Keys.Order());
        // the placeholders agree
        Assert.All(en, t => Assert.Equal(Regex.Matches(t.Value, @"\{\d\}").Select(m => m.Value).Order(), Regex.Matches(de[t.Key], @"\{\d\}").Select(m => m.Value).Order()));
        Assert.Equal(["Als Tabelle zeigen", "Als Diagramm zeigen", "laufend", "{0}: {1}"], [de["table"], de["chart"], de["partial"], de["pair"]]);

        Assert.Single(Regex.Matches(Js, @"var CH_TEXT = "));
        // a page can change a text with data-ch-<name> on <html>, and ADOPTING.md says so (CODE-11)
        Assert.Contains("'data-ch-' + key.toLowerCase()", Script);
        Assert.Contains("| `data-ch-<name>` |", Adopting);
        Assert.Contains("`CH_TEXT`", Adopting);
    }

    [Fact]
    public void The_script_is_documented_in_its_header_started_with_the_page_and_found_by_refresh()
    {
        var header = Js[..Js.IndexOf("(function () {", StringComparison.Ordinal)];
        foreach (var part in new[] { "data-chart=\"bar|line|ring\"", "data-stacked", "data-area", "data-partial", "data-unit", "data-chart-max", "data-value", "mat-chart__readout", "data-ch-<name>", "mat:chart-select", "MatUi.chart.init / refresh" })
        {
            Assert.Contains(part, header);
        }

        var init = Js[Js.IndexOf("  function init() {", StringComparison.Ordinal)..];
        Assert.Contains("initCharts();", init[..init.IndexOf("\n  }", StringComparison.Ordinal)]);
        Assert.Contains("initCharts(scope);", Js[Js.IndexOf("    refresh: function (scope)", StringComparison.Ordinal)..]);
        Assert.Contains("    chart: chart,", Js);
        Assert.Contains("    init: initCharts,\n    refresh: chRefresh,\n    table: function (ref, on)", Script);
        Assert.Contains("| `mat:chart-select` | the `.mat-chart` |", Adopting);
        Assert.Contains("mat-chart", File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "CHANGELOG.md")));
    }

    [Fact]
    public void The_script_keeps_the_rules_of_the_slice_of_the_file_it_is_in_and_builds_no_name_from_parts()
    {
        // the upload, search and wizard tests read the script up to the init section: no block comment in here, not even in a string
        foreach (var part in new[] { "/*", ".style.", "innerHTML", "outerHTML", "insertAdjacentHTML", "'*'", "http:", "https:" })
        {
            Assert.DoesNotContain(part, Script);
        }

        // the white label renames mat- names on token boundaries: a name written from two strings would be missed
        Assert.DoesNotMatch(@"mat[a-z_-]*['""]\s*\+", Regex.Replace(Script, @"nextId\('[^']*'\)", string.Empty));
        Assert.DoesNotMatch(@"\+\s*['""](mat[-:]|is-|--)", Script);
        // geometry is in attributes, the colour of a part comes from its series
        Assert.DoesNotContain("'style'", Script);
        Assert.DoesNotMatch(@"'(fill|stroke|color)'|\b(fill|stroke): ", Script);
        Assert.True(Regex.Matches(Script, @"'data-series'").Count >= 6);
    }

    [Fact]
    public void The_drawing_is_one_named_group_with_hidden_content_and_the_table_keeps_its_roles()
    {
        Assert.Contains("chSvg('svg', { 'class': 'mat-chart__plot', role: 'group', tabindex: '0' })", Script);
        Assert.Contains("c.svg.setAttribute('aria-labelledby', title.id);", Script);
        Assert.Contains("chSvg('g', { 'aria-hidden': 'true' })", Script);
        Assert.Contains("c.readout.setAttribute('aria-live', 'polite');", Script);
        Assert.Contains("c.data.table.classList.toggle('mat-sr-only', !on);", Script);
        Assert.Contains("c.toggle.setAttribute('aria-pressed', on ? 'true' : 'false');", Script);
        foreach (var role in new[] { "'rowgroup'", "'row'", "'cell'", "'columnheader'", "'rowheader'" })
        {
            Assert.Contains(role, Script);
        }

        // a running period says it in the table too, not only by its tint (COLOR-04)
        Assert.Contains("' (' + chText('partial') + ')'", Script);
    }

    [Fact]
    public void The_stylesheet_draws_the_chart_flat_and_only_from_tokens()
    {
        var style = Style;
        foreach (var part in new[] { "!important", "gradient", "shadow", "blur", "filter:" })
        {
            Assert.DoesNotContain(part, style);
        }

        Assert.DoesNotMatch(@"#[0-9a-fA-F]{3,8}\b", style);
        Assert.DoesNotMatch(@"\b(rgb|rgba|hsl|hsla|oklch|oklab)\(", style);
        // every fill, stroke, background and colour is a token, the ink of the series, a mix of the two, or nothing
        foreach (Match rule in Rule().Matches(style))
        {
            foreach (Match d in Regex.Matches(rule.Groups["body"].Value, @"(?<![\w-])(?:fill|stroke|background|color)\s*:\s*([^;]+)"))
            {
                Assert.Matches(@"^(none|var\(--mat-[a-z0-9-]+\)|color-mix\(in srgb, var\(--mat-[a-z0-9-]+\) (\d+%|var\(--mat-chart-tint\)), (transparent|var\(--mat-surface\))\))$", d.Groups[1].Value.Trim());
            }
        }
    }

    [Fact]
    public void The_series_have_the_four_colours_of_the_rule_and_a_ring_two_steps_of_the_accent()
    {
        var inks = Regex.Matches(Style, @"\.mat-chart \[data-series=""(\d)""\] \{ --mat-chart-ink: ([^;]+); \}").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        Assert.Equal(["1", "2", "3", "4", "5", "6"], inks.Keys.Order());
        Assert.Equal(["var(--mat-accent)", "var(--mat-border-strong)", "var(--mat-info)", "var(--mat-warning)"], new[] { "1", "2", "3", "4" }.Select(k => inks[k]));
        Assert.All(new[] { "5", "6" }, k => Assert.Matches(@"^color-mix\(in srgb, var\(--mat-accent\) \d+%, var\(--mat-surface\)\)$", inks[k]));
        // the third and the fourth line can be told apart without their colour, in the drawing and in the legend
        Assert.Matches(@"\.mat-chart__line\[data-series=""3""\] \{ stroke-dasharray:", Style);
        Assert.Matches(@"\.mat-chart__line\[data-series=""4""\] \{ stroke-dasharray:", Style);
        Assert.Contains("[data-chart=\"line\"] .mat-chart__key[data-series=\"3\"] { border-top-style: dashed; }", Style);
        Assert.Contains("[data-chart=\"line\"] .mat-chart__key[data-series=\"4\"] { border-top-style: dotted; }", Style);
        // the limits of the script are the ones of the rule
        Assert.Contains("CH_SERIES = 4, CH_SEGMENTS = 6", Script);
    }

    [Fact]
    public void Text_and_lines_of_the_drawing_use_the_tokens_of_text_and_borders_and_motion_only_when_it_is_wanted()
    {
        var style = Style;
        Assert.Contains(".mat-chart__axis { fill: var(--mat-text-muted); font-size: var(--mat-fs-xs);", style);
        Assert.Contains(".mat-chart__grid { stroke: var(--mat-border);", style);
        Assert.Contains(".mat-chart__bar { rx: var(--mat-radius-xs); }", style);
        Assert.Contains("height: var(--mat-chart-height, 220px);", style);
        // the small chart is a share of the one property, so an app that sets its height keeps the two sizes apart
        Assert.Contains(".mat-chart--sm > .mat-chart__plot { height: calc(var(--mat-chart-height, 220px) * 7 / 11); }", style);
        Assert.Contains("column-gap: var(--mat-chart-bar-gap, 2px);", style);
        // every transition is inside the block for people who did not ask for less motion
        var motion = style.IndexOf("@media (prefers-reduced-motion: no-preference)", StringComparison.Ordinal);
        Assert.True(motion > 0);
        Assert.DoesNotContain("transition", style[..motion]);
        // without the script the table is there: only a page with scripts waits for the drawing, and only for a moment
        Assert.Contains("@media (scripting: enabled)", style);
        Assert.Contains("mat-chart-wait 1s step-end", style);
    }
}
