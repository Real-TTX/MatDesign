using System.Text.RegularExpressions;
using MatDesign.Web.Services;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MatDesign.Tests;

/// <summary>
/// SHELL-21 (open things as tabs in the header bar), SHELL-22 (the menu folded to its icons), the tree in the menu (LIST-17) and quiet row actions (LIST-09): the markup, the CSS and
/// what the two scripts have to agree on. How it behaves is seen in the browser (tests/e2e/run.js, "A work area").
/// </summary>
public sealed partial class WorkAreaTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static string Css(string part) => Regex.Replace(TestPaths.ReadToolkit($"css/matui.{part}.css"), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);

    private static string Example(string component, string title)
        => ComponentCatalog.All.Single(c => c.Id == component).Examples.Single(e => e.Title == title).Html;

    /// <summary>The blocks of the media queries whose condition contains <paramref name="condition"/>, and the CSS without them.</summary>
    private static (string Inside, string Outside) Split(string css, string condition)
    {
        var inside = new List<string>();
        var outside = css;
        foreach (Match m in MediaRegex().Matches(css))
        {
            var depth = 1;
            var i = m.Index + m.Length;
            while (i < css.Length && depth > 0)
            {
                depth += css[i] == '{' ? 1 : css[i] == '}' ? -1 : 0;
                i++;
            }

            var block = css[m.Index..i];
            if (m.Value.Contains(condition, StringComparison.Ordinal))
            {
                inside.Add(block);
                outside = outside.Replace(block, string.Empty, StringComparison.Ordinal);
            }
        }

        return (string.Join("\n", inside), outside);
    }

    [GeneratedRegex(@"@media[^{]*\{")]
    private static partial Regex MediaRegex();

    [GeneratedRegex(@"<button[^>]*class=""mat-worktab__close""[^>]*>")]
    private static partial Regex CloseRegex();

    [GeneratedRegex(@"<span class=""mat-worktab__state[^""]*"">(.*?)</span></span>")]
    private static partial Regex StateRegex();

    [Fact]
    public async Task Tabs_stand_in_the_header_bar_in_the_place_of_the_breadcrumb()
    {
        var client = factory.CreateClient();

        var with = await client.GetStringAsync("/Preview?app=matmail&view=list&tabs=1");
        var without = await client.GetStringAsync("/Preview?app=matmail&view=list");

        Assert.Contains("<header class=\"mat-topbar mat-topbar--tabs\">", with);
        Assert.Contains("data-worktabs", with);
        Assert.DoesNotContain("class=\"mat-crumbs\"", with);
        Assert.Contains("<header class=\"mat-topbar\">", without);
        Assert.Contains("class=\"mat-crumbs\"", without);
        Assert.DoesNotContain("data-worktabs", without);
    }

    [Fact]
    public void Every_X_of_a_tab_says_what_it_closes_and_every_state_has_its_words()
    {
        var html = string.Join("\n", ComponentCatalog.All.Single(c => c.Id == "worktabs").Examples.Select(e => e.Html));

        var closes = CloseRegex().Matches(html);
        Assert.NotEmpty(closes);
        Assert.All(closes, m => Assert.Matches(@"aria-label=""Close [^""]+""", m.Value));

        var states = StateRegex().Matches(html);
        Assert.Equal(Regex.Matches(html, "class=\"mat-worktab__state").Count, states.Count);
        Assert.All(states, m => Assert.Matches(@"^<span class=""mat-sr-only"">, \w", m.Groups[1].Value));
    }

    [Fact]
    public async Task The_button_that_folds_the_menu_is_the_first_thing_after_the_burger_on_every_page_with_a_menu()
    {
        var client = factory.CreateClient();
        foreach (var url in new[] { "/", "/Shell", "/Components/worktabs", "/Preview?app=matmail&view=list" })
        {
            var html = await client.GetStringAsync(url);
            Assert.Matches(@"class=""mat-burger""[^>]*>.*?</button>\s*<button[^>]*mat-topbar__fold[^>]*data-nav-fold[^>]*aria-label=""Menu""[^>]*aria-expanded=""true""", html.Replace("\n", " ", StringComparison.Ordinal));
        }

        Assert.DoesNotContain("data-nav=\"rail\"", await client.GetStringAsync("/Preview?app=matmail&view=list"));
        Assert.Matches(@"<html[^>]* data-nav=""rail""", await client.GetStringAsync("/Preview?app=matmail&view=list&nav=rail"));
    }

    [Fact]
    public void The_rail_is_only_for_a_wide_window()
    {
        var (inside, outside) = Split(Css("shell"), "min-width: 901px");

        Assert.Contains("[data-nav=\"rail\"] .mat-app", inside);
        Assert.DoesNotContain("data-nav=\"rail\"", outside);
    }

    [Fact]
    public void A_word_that_the_rail_leaves_out_of_sight_stays_for_screen_readers()
    {
        // the name of an item is clipped, never display: none (it would be gone for a screen reader as well)
        var rule = Regex.Match(Css("shell"), @"\[data-nav=""rail""\] :is\(([^{]*)\)\s*\{\s*position: absolute; width: 1px;[^}]*clip-path");
        Assert.True(rule.Success, "no rule that clips the words of the rail");
        Assert.Contains(".mat-nav__item > span:not([class])", rule.Groups[1].Value);
        Assert.Contains(".mat-switcher__text", rule.Groups[1].Value);
        Assert.Contains(".mat-user__text", rule.Groups[1].Value);
    }

    [Fact]
    public void Both_scripts_keep_the_choice_under_the_same_name()
    {
        const string Key = "'mat-nav:' + (root.getAttribute('data-app') || '')";

        Assert.Contains($"localStorage.getItem({Key})", TestPaths.ReadToolkit("js/matui.boot.js"));
        Assert.Contains($"localStorage.setItem({Key}", TestPaths.ReadToolkit("js/matui.js"));
    }

    [Fact]
    public void Quiet_actions_are_hidden_only_where_a_mouse_can_show_them()
    {
        var (inside, outside) = Split(Css("lists"), "hover: hover");

        Assert.Contains(".mat-table__actions--quiet { opacity: 0;", inside);
        Assert.Contains(":focus-within) .mat-table__actions--quiet", inside);
        Assert.DoesNotContain("mat-table__actions--quiet", outside);
    }

    [Fact]
    public void The_tree_of_the_menu_is_a_tree_view_with_its_search_field()
    {
        var html = Example("navmenu", "The user's own things as a tree");

        Assert.Matches(@"<ul class=""mat-tree mat-tree--nav"" id=""nav-tree-demo"" data-tree[^>]*aria-label=", html);
        Assert.Contains("data-tree-filter=\"nav-tree-demo\"", html);
        Assert.Contains("<div class=\"mat-nav__find\">", html);
    }
}
