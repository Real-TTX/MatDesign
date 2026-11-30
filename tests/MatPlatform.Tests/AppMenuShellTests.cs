using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Configuration;

namespace MatPlatform.Tests;

/// <summary>
/// The shells a page's menus are given to (docs/PLATFORM.md "The menus of the window in front"): <see cref="MatAppMenuTagHelper"/> writes the origins of
/// MAT_FRAME_ANCESTORS as <c>data-app-shell</c> on <c>&lt;template data-app-menu&gt;</c>, and nothing else.
/// </summary>
public sealed class AppMenuShellTests
{
    private static string Render(string? frameAncestors, params (string Name, string Value)[] attributes)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [MatFrameAncestors.Variable] = frameAncestors }).Build();
        var list = new TagHelperAttributeList { new TagHelperAttribute(MatAppMenuTagHelper.MenuAttribute) };
        foreach (var (name, value) in attributes)
        {
            list.Add(name, value);
        }

        var output = new TagHelperOutput("template", list, (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        output.Content.SetHtmlContent("{\"menus\":[]}");
        new MatAppMenuTagHelper(configuration).Process(new TagHelperContext([], new Dictionary<object, object>(), "id"), output);
        using var writer = new StringWriter();
        output.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }

    [Fact]
    public void The_origins_that_may_frame_the_app_are_the_shells_of_its_menus()
    {
        var html = Render("https://MatOS.example.com/ http://192.168.1.5:8030, *, https://evil.example.com/path");
        Assert.Equal("<template data-app-menu data-app-shell=\"https://matos.example.com http://192.168.1.5:8030\">{\"menus\":[]}</template>", html);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("* 'self'")]
    public void Without_an_origin_the_page_answers_only_its_own(string? value)
        => Assert.Equal("<template data-app-menu>{\"menus\":[]}</template>", Render(value));

    [Fact]
    public void What_the_page_wrote_itself_stays()
        => Assert.Equal(
            "<template data-app-menu data-app-shell=\"https://shell.example.com\">{\"menus\":[]}</template>",
            Render("http://localhost:8030", ("data-app-shell", "https://shell.example.com")));

    [Fact]
    public void It_is_bound_only_to_a_template_with_the_menus()
    {
        var target = Assert.Single(typeof(MatAppMenuTagHelper).GetCustomAttributes(typeof(HtmlTargetElementAttribute), false).Cast<HtmlTargetElementAttribute>());
        Assert.Equal("template", target.Tag);
        Assert.Equal("data-app-menu", target.Attributes);
    }
}
