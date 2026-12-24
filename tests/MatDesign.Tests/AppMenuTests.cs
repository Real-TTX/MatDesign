namespace MatDesign.Tests;

/// <summary>
/// The menus of a page in a shell's bar (docs/PLATFORM.md "The menus of the window in front"): the page's side in matui.js answers only a shell it trusts, never posts to
/// every origin, takes a command only from its parent and the trusted origin and runs only a command of an item that is offered. The browser checks (tests/e2e/run.js,
/// "The menus of a page in a shell") see it work.
/// </summary>
public class AppMenuTests
{
    private static readonly string Js = TestPaths.ReadToolkit("js/matui.js");

    private static string Section
    {
        get
        {
            var start = Js.IndexOf("// ------------------------------------------------------------------------------- the menus of a page in a shell's bar", StringComparison.Ordinal);
            Assert.True(start >= 0, "the section of the menus is not in matui.js");
            return Js[start..Js.IndexOf("// ------------------------------------------------------------------------------------------------------- init", start, StringComparison.Ordinal)];
        }
    }

    [Fact]
    public void The_page_answers_only_a_shell_it_trusts_and_never_posts_to_every_origin()
    {
        var s = Section;
        Assert.DoesNotContain("'*'", s, StringComparison.Ordinal);
        Assert.Contains("if (origin === location.origin) { return true; }", s, StringComparison.Ordinal);
        Assert.Contains("(t.getAttribute('data-app-shell') || '').split(/\\s+/).indexOf(origin) >= 0", s, StringComparison.Ordinal);
        Assert.Contains("if (e.data.type === 'mat-shell-hello' && amTrusts(e.origin)) { am.origin = e.origin; amSend(); return; }", s, StringComparison.Ordinal);
        Assert.Contains("window.parent.postMessage({ type: 'mat-app-menu', version: 1, menus: amState(menus || []) }, am.origin);", s, StringComparison.Ordinal);
        Assert.Contains("if (e.source !== window.parent ", s, StringComparison.Ordinal);
        Assert.Contains("if (window.parent !== window) {", s, StringComparison.Ordinal);
    }

    [Fact]
    public void A_command_comes_only_from_the_trusted_origin_and_runs_only_when_its_item_is_offered()
    {
        var s = Section;
        Assert.Contains("e.data.type === 'mat-app-command' && am.origin && e.origin === am.origin", s, StringComparison.Ordinal);
        Assert.Contains("var AM_COMMAND = /^[A-Za-z0-9._:-]{1,64}$/;", s, StringComparison.Ordinal);
        Assert.Contains("if (!menus || !AM_COMMAND.test(command) || !amHas(amState(menus), command)) { return; }", s, StringComparison.Ordinal);
        Assert.Contains("return items.some(function (it) { return it && !it.hidden && !it.disabled && ", s, StringComparison.Ordinal);
        // the element of a command is looked up only with a command that passed the pattern (no quote can break out of the selector)
        Assert.Contains("function amTarget(command) { return AM_COMMAND.test(command) ? $('[data-app-command=\"' + command + '\"]') : null; }", s, StringComparison.Ordinal);
    }

    [Fact]
    public void A_page_that_loads_is_told_only_to_the_shell_that_said_hello()
    {
        var s = Section;
        Assert.Contains("if (e.data.type === 'mat-shell-hello') { am.shell = e.origin; }", s, StringComparison.Ordinal);
        Assert.Contains("if (am.shell && am.shell !== 'null') { window.parent.postMessage({ type: 'mat-app-loading', version: 1 }, am.shell); }", s, StringComparison.Ordinal);
        Assert.Contains("### A page that loads (`mat-app-loading`)", File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "docs", "PLATFORM.md")), StringComparison.Ordinal);
    }

    [Fact]
    public void The_contract_the_api_and_the_changelog_name_it()
    {
        var platform = File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "docs", "PLATFORM.md"));
        Assert.Contains("### The menus of the window in front (`mat-app-menu`", platform, StringComparison.Ordinal);
        foreach (var word in new[] { "mat-shell-hello", "mat-app-command", "data-app-shell", "data-app-command-when=\"changed\"", "MatUi.appMenu.set(menus)" })
        {
            Assert.Contains(word, platform, StringComparison.Ordinal);
        }

        Assert.Contains("    appMenu: appMenu,", Js, StringComparison.Ordinal);
        Assert.Contains("data-app-menu", File.ReadAllText(Path.Combine(TestPaths.RepoRoot, "CHANGELOG.md")), StringComparison.Ordinal);
    }
}
