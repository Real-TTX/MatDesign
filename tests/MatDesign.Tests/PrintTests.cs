using System.Text.RegularExpressions;
using MatDesign.Core;
using MatDesign.Web.Services;

namespace MatDesign.Tests;

/// <summary>
/// SHELL-23: paper shows the content of a page and not its frame, always in the light colours: one block of what is left out (matui.layout.css), one of the colours (matui.tokens.css), and the
/// button that prints (how a printed page looks is held by tests/e2e/run.js in a browser).
/// </summary>
public sealed class PrintTests
{
    private const string Weight = ":root:not(#mat-print)";
    private static readonly string[] Parts = ["tokens", "base", "shell", "controls", "forms", "pickers", "lists", "dialogs", "layout", "apps"];
    private static readonly string Js = TestPaths.ReadToolkit("js/matui.js");

    private static string Css(string part) => Regex.Replace(TestPaths.ReadToolkit($"css/matui.{part}.css"), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);

    /// <summary>The print block of a part: it is the last thing in the file.</summary>
    private static string Block(string part)
    {
        var css = Css(part);
        return css[css.IndexOf("@media print", StringComparison.Ordinal)..];
    }

    [Fact]
    public void There_is_one_block_for_the_layout_and_one_for_the_colours()
    {
        Assert.Equal(["tokens", "layout"], Parts.Where(p => Regex.IsMatch(Css(p), @"@media[^{]*\bprint\b")));
        foreach (var part in new[] { "tokens", "layout" })
        {
            Assert.Single(Regex.Matches(Css(part), @"@media[^{]*\bprint\b"));
            var block = Block(part);
            // to the end of the file: one block and nothing behind it
            Assert.Equal(block.Count(c => c == '{'), block.Count(c => c == '}'));
            Assert.Equal(block.TrimEnd().Length - 1, block.IndexOf("\n}", StringComparison.Ordinal) + 1);
            Assert.DoesNotContain("!important", block);
        }

        Assert.DoesNotMatch(@"#[0-9a-fA-F]{3,8}\b(?=[;,\s)])|rgba?\(|hsla?\(|: (white|black)\b", Block("layout"));
        Assert.Contains("@page { margin: 15mm; }", Block("layout"));
        Assert.Contains("@media screen { .mat-print-only { display: none; } }", Css("layout"));
    }

    [Fact]
    public void The_frame_and_everything_that_is_pressed_is_left_out()
    {
        var hidden = string.Concat(Regex.Matches(Block("layout"), @"([^{}]*)\{ display: none; \}", RegexOptions.Singleline).Select(m => m.Groups[1].Value));
        foreach (var name in new[] { "mat-nav", "mat-nav__find", "mat-tree--nav", "mat-topbar", "mat-worktabs", "mat-footer", "mat-toolbar", "mat-chips", "mat-pager", "mat-actions", "mat-btn-row", "mat-btn", "mat-bulk", "mat-table__cell-actions", "mat-table__actions", "mat-table__select", "mat-toasts", "mat-menu", "mat-no-print", "mat-chart__toggle", "mat-views__tools" })
        {
            Assert.Matches($@"\.{name}[,\s)]", hidden);
        }

        // a class that is hidden here is one of the toolkit: a class that was renamed would be printed again
        var all = string.Concat(Parts.Select(Css)) + Js;
        Assert.All(Regex.Matches(hidden, @"\.(mat-[\w-]+)").Select(m => m.Groups[1].Value).Distinct().Where(c => c is not ("mat-no-print" or "mat-print-target")), c => Assert.True(Regex.Matches(all, $@"\b{c}(?![\w-])").Count > 1, c));
        // the weight, so that what a component or an app says for the screen does not come back
        Assert.All(Regex.Matches(Block("layout"), @"(?<=[;}{]\s*)(?=[.:])([^{};]+)\{").Select(m => m.Groups[1].Value.Trim()), s => Assert.All(Regex.Split(s, @",\s*(?=[.:]\S*#mat-print)"), one => Assert.Contains("not(#mat-print)", one)));
    }

    [Fact]
    public void A_table_is_printed_as_a_table_with_its_head_on_every_page()
    {
        var block = Block("layout");
        Assert.Contains(".mat-table thead { display: table-header-group; }", block);
        Assert.Contains(".is-col-hidden { display: table-cell; }", block);
        Assert.Matches(@":is\(tr, [^{]*\) \{ break-inside: avoid; \}", block);
        Assert.Matches(@":is\(h1, [^{]*\) \{ break-after: avoid; \}", block);
        Assert.Contains(".mat-pill { border: 1px solid currentColor; }", block);
        Assert.Contains(".mat-alert { border-color: var(--mat-border-strong); }", block);
        // paper is narrower than 720 px: a table becomes cards, and a column goes, on a narrow screen only
        foreach (var part in new[] { "base", "controls", "lists" })
        {
            var css = Css(part);
            foreach (Match media in Regex.Matches(css, @"@media \(max-width: 720px\) \{(.*?)\n\}", RegexOptions.Singleline))
            {
                Assert.DoesNotMatch(@"\.mat-table\b|\.mat-hide-sm\b|\.mat-chart\b", media.Groups[1].Value);
            }
        }

        Assert.Contains("@media screen and (max-width: 720px) { .mat-hide-sm { display: none !important; } }", TestPaths.ReadToolkit("css/matui.base.css"));
    }

    [Fact]
    public void The_colours_of_paper_are_the_light_set_on_white_whatever_the_screen_shows()
    {
        var blocks = CssTokens.ParseBlocks(TestPaths.ReadToolkit("css/matui.tokens.css"));
        var print = blocks.Where(b => b.Media == "print").ToList();
        Assert.Equal(2, print.Count);
        Assert.All(print, b => Assert.StartsWith(Weight, b.Selector));
        var paper = print[0].Declarations.ToDictionary(d => d.Name, d => d.Value);
        var light = blocks.Where(b => b.Media is null && b.Selector == ":root").SelectMany(b => b.Declarations).GroupBy(d => d.Name).ToDictionary(g => g.Key, g => g.Last().Value);

        // white, a stronger line and no shadow; everything else is the light set
        string[] white = ["--mat-bg", "--mat-bg-2", "--mat-surface", "--mat-glass", "--mat-nav-bg"];
        Assert.All(white, n => Assert.Equal("#ffffff", paper[n]));
        Assert.All(paper.Where(p => p.Key.StartsWith("--mat-shadow", StringComparison.Ordinal) || p.Key == "--mat-canvas"), p => Assert.Equal("none", p.Value));
        string[] own = [.. white, "--mat-surface-2", "--mat-border", "--mat-border-strong", "--mat-canvas", "--mat-accent-text-keep"];
        Assert.All(paper.Where(p => p.Key.StartsWith("--", StringComparison.Ordinal) && !p.Key.StartsWith("--mat-shadow", StringComparison.Ordinal) && !own.Contains(p.Key)), p => Assert.Equal(light[p.Key], p.Value));

        // every colour that the dark set, a scheme or a look changes is set back; the layer behind a dialog and the scrollbar are not on paper
        var changed = blocks.Where(b => b.Media != "print" && (b.Selector.Contains("data-theme") || b.Selector.Contains("data-scheme") || b.Selector.Contains("data-look")))
            .SelectMany(b => b.Declarations).Select(d => d.Name).Where(n => n.StartsWith("--mat-", StringComparison.Ordinal)).Distinct();
        var set = print.SelectMany(b => b.Declarations).Select(d => d.Name).ToHashSet();
        Assert.Equal(["--mat-overlay", "--mat-scroll-thumb"], changed.Where(n => Colour(n) && !set.Contains(n)).Order());
        return;

        bool Colour(string name) => light.TryGetValue(name, out var value) && Regex.IsMatch(value, @"#[0-9a-fA-F]{3,8}|rgba?\(|color-mix|gradient") && !name.StartsWith("--mat-app-", StringComparison.Ordinal);
    }

    [Fact]
    public void Printing_is_a_rule_a_page_of_the_catalogue_and_a_button()
    {
        var rule = RuleBook.Get("SHELL-23");
        Assert.NotNull(rule);
        Assert.Equal((RuleLevel.Should, RuleBook.Design), (rule.Level, rule.Source));
        Assert.Contains("light colours on white", rule.Statement);

        var doc = ComponentCatalog.All.Single(c => c.Id == "print");
        Assert.Equal("Utilities", doc.Group);
        Assert.Equal("SHELL-23", doc.Rules[0]);
        var part = doc.Examples[1].Html;
        var target = Regex.Match(part, @"data-print=""#([\w-]+)""").Groups[1].Value;
        Assert.Contains($"id=\"{target}\"", part);

        Assert.Contains("print: printPart", Js);
        Assert.Single(Regex.Matches(Js, @"window\.print\(\)"));
        Assert.Contains("window.addEventListener('afterprint', printEnd, { once: true });", Js);
        Assert.Contains("window.addEventListener('beforeprint'", Js);
        Assert.Contains("data-print ", Js[..Js.IndexOf("(function () {", StringComparison.Ordinal)]);
        Assert.Contains("## 4d. Printing (`SHELL-23`)", File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "docs", "ADOPTING.md")));
    }
}
