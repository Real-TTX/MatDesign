using MatDesign.Core;

namespace MatDesign.Tests;

/// <summary>The looks of the toolkit (COLOR-12): the tokens at the end of <c>matui.tokens.css</c> and the rules at the end of <c>matui.dialogs.css</c>.</summary>
public class LooksTests
{
    private static string Css(string part) => TestPaths.ReadToolkit($"css/matui.{part}.css");

    private static IReadOnlyList<CssBlock> LookBlocks(string part) => CssTokens.ParseBlocks(Css(part)).Where(b => b.Selector.Contains("data-look", StringComparison.Ordinal)).ToList();

    private static bool IsExplicitDark(CssBlock b) => b.Media is null && b.Selector.EndsWith("[data-theme=\"dark\"]", StringComparison.Ordinal);

    private static bool IsSystemDark(CssBlock b) => b.Media is not null && b.Media.Contains("prefers-color-scheme: dark", StringComparison.Ordinal);

    private static bool IsLight(CssBlock b) => b.Media is null && !b.Selector.Contains("data-theme", StringComparison.Ordinal);

    private static bool Has(CssBlock b, string look) => b.Selector.Contains($"[data-look=\"{look}\"]", StringComparison.Ordinal);

    public static TheoryData<string> Ids => new(Looks.All.Select(l => l.Id));

    [Theory]
    [MemberData(nameof(Ids))]
    public void Every_look_has_light_and_dark_tokens(string look)
    {
        var blocks = LookBlocks("tokens");
        Assert.Contains(blocks, b => Has(b, look) && IsLight(b));
        Assert.Contains(blocks, b => Has(b, look) && IsExplicitDark(b));
        Assert.Contains(blocks, b => Has(b, look) && IsSystemDark(b));
    }

    [Fact]
    public void The_two_places_that_write_the_dark_set_of_a_look_are_identical()
    {
        // COLOR-02: data-theme="dark" and "the system is dark" give a look the same colours.
        var blocks = LookBlocks("tokens");
        string Key(CssBlock b) => b.Selector[..b.Selector.IndexOf(')') ];
        var explicitDark = blocks.Where(IsExplicitDark).SelectMany(b => b.Declarations.Select(d => (Key(b), d.Name, d.Value))).ToHashSet();
        var systemDark = blocks.Where(IsSystemDark).SelectMany(b => b.Declarations.Select(d => (Key(b), d.Name, d.Value))).ToHashSet();
        Assert.NotEmpty(explicitDark);
        Assert.Empty(explicitDark.Except(systemDark));
        Assert.Empty(systemDark.Except(explicitDark));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void What_a_look_sets_in_light_it_sets_in_dark(string look)
    {
        // A token the dark set does not have (a shadow of the look, the glow) would keep its light value in dark. Radii and type sizes are the same in both.
        var blocks = LookBlocks("tokens").Where(b => Has(b, look)).ToList();
        var light = blocks.Where(IsLight).SelectMany(b => b.Declarations).Select(d => d.Name).ToHashSet();
        var dark = blocks.Where(IsExplicitDark).SelectMany(b => b.Declarations).Select(d => d.Name).ToHashSet();
        var missing = light.Where(n => !dark.Contains(n) && !n.StartsWith("--mat-radius", StringComparison.Ordinal) && !n.StartsWith("--mat-fs-", StringComparison.Ordinal)).ToList();
        Assert.True(missing.Count == 0, $"{look} sets in light but not in dark: {string.Join(", ", missing)}");
    }

    [Fact]
    public void A_look_weighs_as_much_as_root_so_a_brand_and_a_scheme_win()
    {
        // The tokens: :root:where([data-look=...]) has the weight of :root. The brand (later, on :root) and a scheme (:root[data-scheme=...]) win over it.
        Assert.All(LookBlocks("tokens"), b => Assert.StartsWith(":root:where([data-look=", b.Selector));
        var tokens = Css("tokens");
        Assert.True(tokens.IndexOf(":root:where([data-look=", StringComparison.Ordinal) < tokens.IndexOf(":root[data-scheme=", StringComparison.Ordinal), "the looks come before the colour schemes");
    }

    [Fact]
    public void The_rules_of_a_look_weigh_as_much_as_the_class_they_change_and_stay_out_of_the_scheme_contrast()
    {
        // The states of a control (hover, focus, invalid, disabled) are more specific than the class: they must still win over a look.
        var rules = LookBlocks("dialogs");
        Assert.NotEmpty(rules);
        Assert.All(rules, b => Assert.StartsWith(":where(:root", b.Selector));
        // only the weight of the page title is the same under every scheme; lines and shadows are the scheme contrast's
        Assert.All(rules.Where(b => !b.Selector.EndsWith(" h1", StringComparison.Ordinal)), b => Assert.Contains(":not([data-scheme=\"contrast\"])", b.Selector));
        foreach (var part in new[] { "base", "shell", "controls", "forms", "pickers", "lists", "layout", "apps" })
        {
            Assert.DoesNotContain("data-look", Css(part));
        }
    }

    [Fact]
    public void The_glow_is_the_only_radial_gradient_and_belongs_to_airy()
    {
        // COLOR-06: no gradient background in the standard look; the look airy has one glow behind the page.
        var withGradient = CssTokens.ParseBlocks(Css("tokens")).Where(b => b.Declarations.Any(d => d.Value.Contains("radial-gradient", StringComparison.Ordinal))).ToList();
        Assert.NotEmpty(withGradient);
        Assert.All(withGradient, b =>
        {
            Assert.True(Has(b, "airy") && !Has(b, "depth"), b.Selector);
            Assert.All(b.Declarations.Where(d => d.Value.Contains("radial-gradient", StringComparison.Ordinal)), d => Assert.Equal("--mat-canvas", d.Name));
        });
        Assert.Contains("background-image: var(--mat-canvas)", Css("dialogs"));
    }

    [Fact]
    public void A_phone_and_an_installed_app_show_airy_without_the_glow()
    {
        // The status bar above the header bar has one colour (theme-color): a glow under it would meet it with a seam.
        var off = LookBlocks("dialogs").Where(b => b.Media is not null && Has(b, "airy")).ToList();
        Assert.Contains(off, b => b.Media!.Contains("max-width: 900px", StringComparison.Ordinal)
            && b.Media.Contains("display-mode: standalone", StringComparison.Ordinal)
            && b.Selector.Contains(":is(body, .mat-app, .mat-topbar)", StringComparison.Ordinal));
        // the declarations of a plain property are not read by CssTokens (it reads tokens): the text of the media block
        var css = Css("dialogs");
        var start = css.IndexOf("@media (max-width: 900px), (display-mode: standalone)", StringComparison.Ordinal);
        Assert.True(start > 0, "the media block of the phone and the installed app is missing");
        var block = css[start..css.IndexOf("\n}", start, StringComparison.Ordinal)];
        Assert.Contains("background-image: none;", block);
        // it comes after the rule that draws the glow, with the same weight, so it wins
        Assert.True(css.IndexOf("background-image: var(--mat-canvas)", StringComparison.Ordinal) < start, "the rule without the glow must come after the one with it");
    }

    [Fact]
    public void Under_a_look_the_script_writes_the_colour_of_the_header_bar_into_theme_color()
    {
        var script = TestPaths.ReadToolkit("js/matui.js");
        var start = script.IndexOf("function syncBarColour()", StringComparison.Ordinal);
        Assert.True(start > 0, "syncBarColour is missing");
        var body = script[start..script.IndexOf("function syncBarColourSoon()", start, StringComparison.Ordinal)];
        Assert.Contains("root.hasAttribute('data-look')", body);
        Assert.Contains("meta[name=\"theme-color\"]", body);
        Assert.Contains("$('.mat-topbar')", body);
        // a page that keeps the colour itself (a shell of its own) says so, and the script leaves its metas alone: the check comes before anything is written
        Assert.Contains("root.getAttribute('data-theme-color') === 'own'", body[..body.IndexOf("var colour", StringComparison.Ordinal)]);
        // and when it goes, the script writes the colour at once, not only at the next change of the colours
        Assert.Contains("new MutationObserver(syncBarColour).observe(root, { attributes: true, attributeFilter: ['data-theme-color'] })", script, StringComparison.Ordinal);
        foreach (var name in new[] { "mat:theme", "mat:scheme", "mat:accent" })
        {
            Assert.Contains($"'{name}'", script[script.IndexOf("function syncBarColourSoon()", StringComparison.Ordinal)..]);
        }
    }

    [Fact]
    public void A_look_never_sets_an_accent_token()
    {
        var accent = LookBlocks("tokens").SelectMany(b => b.Declarations).Where(d => d.Name.StartsWith("--mat-accent", StringComparison.Ordinal) || d.Name == "--mat-app-accent" || d.Name == "--mat-on-accent").ToList();
        Assert.Empty(accent);
    }

    [Fact]
    public void Only_known_looks_are_written()
    {
        Assert.Equal("airy", Looks.Normalize("airy"));
        Assert.Equal("depth", Looks.Normalize("depth"));
        Assert.Null(Looks.Normalize("standard"));
        Assert.Null(Looks.Normalize("\"><script>"));
        Assert.Null(Looks.Normalize(null));
    }
}
