using System.Globalization;
using System.Text.RegularExpressions;
using MatUi.Razor;
using Microsoft.Extensions.DependencyInjection;

namespace MatDesign.Tests;

/// <summary>
/// The texts of MatUi's Razor helpers (<see cref="UiTexts"/>): every key in German and English with the same placeholders, the language of the UI culture,
/// German for a host without one, the app's own words and languages without a copy of the toolkit, a language fixed by the app; and the free options of a
/// picker are only ever names.
/// </summary>
[Collection(UiTextsCollection.Name)]
public sealed partial class RazorKitTextsTests : IDisposable
{
    public void Dispose() => UiTexts.Reset();

    [Fact]
    public void Every_key_has_German_and_English_with_the_same_placeholders()
    {
        Assert.NotEmpty(UiTexts.BuiltIn);
        foreach (var (key, texts) in UiTexts.BuiltIn)
        {
            Assert.True(texts.TryGetValue("de", out var de) && de.Length > 0, $"{key}: no German");
            Assert.True(texts.TryGetValue("en", out var en) && en.Length > 0, $"{key}: no English");
            Assert.Equal(Placeholders(de!), Placeholders(en!));
            Assert.Equal(de!.Count(c => c == '|'), en!.Count(c => c == '|')); // the lists (months, weekdays) have as many entries
        }
    }

    [Fact]
    public void The_helpers_name_only_keys_that_exist()
    {
        var root = Path.Combine(TestPaths.RepoRoot, "src", "MatUi");
        var sources = Directory.GetFiles(Path.Combine(root, "Razor"), "*.cs").Concat(Directory.GetFiles(Path.Combine(root, "Pages", "Shared"), "*.cshtml"));
        var used = sources.SelectMany(f => KeyUse().Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value)).ToHashSet();
        Assert.NotEmpty(used);
        Assert.Empty(used.Where(k => !UiTexts.BuiltIn.ContainsKey(k)).Order());

        // nothing German is written into the helpers any more: their words are the table's
        foreach (var file in sources.Where(f => !f.EndsWith("UiTexts.cs", StringComparison.Ordinal)))
        {
            var code = string.Join('\n', File.ReadAllLines(file).Where(l => !l.TrimStart().StartsWith("///", StringComparison.Ordinal) && !l.TrimStart().StartsWith("//", StringComparison.Ordinal)));
            Assert.DoesNotMatch("Zurück|Löschen|Bitte |Seite|Sortieren|Anwenden|Abbrechen|Schließen|Einträge|Heute|Gestern|Minuten|Stunden", code);
        }
    }

    [Fact]
    public void The_UI_culture_chooses_and_a_host_without_one_gets_German()
    {
        using (Culture("en-US"))
        {
            Assert.Equal(("en", "Back"), (UiTexts.Current, UiTexts.Get("Buttons.Back")));
        }

        using (Culture("de-AT"))
        {
            Assert.Equal("Zurück", UiTexts.Get("Buttons.Back"));
        }

        foreach (var none in new[] { string.Empty, "fr-FR", "ja-JP" })
        {
            using (Culture(none))
            {
                Assert.Equal(("de", "Zurück"), (UiTexts.Current, UiTexts.Get("Buttons.Back")));
            }
        }

        UiTexts.FallbackLanguage = "en";
        using (Culture("fr-FR"))
        {
            Assert.Equal("Back", UiTexts.Get("Buttons.Back"));
        }
    }

    [Fact]
    public void An_app_overrides_a_text_adds_a_language_and_fixes_one_without_a_copy()
    {
        new ServiceCollection().AddMatUiTexts(t => t.Set("en", "Toolbar.Filter", "Filters").Set("fr", "Buttons.Back", "Retour"));

        using (Culture("en-US"))
        {
            Assert.Equal(("Filters", "Sort"), (UiTexts.Get("Toolbar.Filter"), UiTexts.Get("Toolbar.Sort")));
        }

        using (Culture("fr-FR"))
        {
            // a language the app added is chosen; what it does not say comes from the fallback language
            Assert.Equal(("fr", "Retour", "Löschen"), (UiTexts.Current, UiTexts.Get("Buttons.Back"), UiTexts.Get("Buttons.Delete")));
        }

        using (Culture("de-DE"))
        {
            Assert.Equal("Filter", UiTexts.Get("Toolbar.Filter")); // German is untouched
            new ServiceCollection().AddMatUiTexts(t => t.Language = "en");
            Assert.Equal("Back", UiTexts.Get("Buttons.Back"));
        }

        UiTexts.Reset();
        using (Culture("en-US"))
        {
            Assert.Equal("Filter", UiTexts.Get("Toolbar.Filter"));
        }

        Assert.Equal("No.Such.Key", UiTexts.Get("No.Such.Key"));
    }

    [Fact]
    public async Task An_override_reaches_the_partials_and_the_models()
    {
        UiTexts.Add("en", "Toolbar.Filter", "Filters");
        UiTexts.Add("en", "Toolbar.Items", "notes");
        var html = await RazorKitGoldenTests.DrawAsync("toolbar-full", "en-US");
        Assert.Contains("<span>Filters</span>", html);
        using (Culture("en-US"))
        {
            Assert.Equal("1 of 3 notes", new ToolbarModel { Id = "x", Action = "/", Total = 3, Matching = 1 }.CountText);
        }
    }

    [Fact]
    public void Numbers_sizes_and_dates_follow_the_language()
    {
        using (Culture("en-US"))
        {
            Assert.Equal(("12,345", "1.5 KB", "2026-11-14, 13:47"), (UiHtml.Number(12345), UiHtml.Bytes(1500), Stamp()));
        }

        using (Culture(string.Empty))
        {
            Assert.Equal(("12.345", "1,5 KB", "14.11.2026, 13:47"), (UiHtml.Number(12345), UiHtml.Bytes(1500), Stamp()));
        }

        static string Stamp()
        {
            var zone = UiDates.Zone;
            UiDates.Zone = TimeZoneInfo.Utc;
            try
            {
                return UiDates.Stamp(new DateTime(2026, 11, 14, 13, 47, 0, DateTimeKind.Utc));
            }
            finally
            {
                UiDates.Zone = zone;
            }
        }
    }

    [Fact]
    public void The_text_of_a_page_keeps_its_letters_and_encodes_what_it_is_given()
    {
        using (Culture("de-DE"))
        {
            Assert.Equal("Filter &lt;b&gt;&#xE4; entfernen", UiHtml.Text("Toolbar.RemoveFilter", "<b>ä").ToString());
            Assert.Equal("Schließen", UiHtml.Text("Dialog.Close").ToString());
        }

        UiTexts.Add("de", "Dialog.Close", "\"<Zu>\" & weg");
        using (Culture("de-DE"))
        {
            Assert.Equal("&quot;&lt;Zu&gt;&quot; &amp; weg", UiHtml.Text("Dialog.Close").ToString());
        }
    }

    [Fact]
    public async Task The_free_options_of_a_picker_are_names_and_a_colour_is_a_colour()
    {
        var field = new FieldTagHelper
        {
            Name = "T",
            Kind = "tags",
            PickerOptions = "sep=; max-length=20 duplicates \"onclick=x Bad_Name data-x=\"y\"",
            Options = [new Choice("a", "A", Colour: "#abc"), new Choice("b", "B", Colour: "url(x)")],
            ViewContext = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext
            {
                HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext(),
                ViewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary(new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), new()),
            },
        };
        var context = new Microsoft.AspNetCore.Razor.TagHelpers.TagHelperContext("mat-field", [], new Dictionary<object, object>(), "id");
        var output = new Microsoft.AspNetCore.Razor.TagHelpers.TagHelperOutput("mat-field", [], (_, _) => Task.FromResult<Microsoft.AspNetCore.Razor.TagHelpers.TagHelperContent>(new Microsoft.AspNetCore.Razor.TagHelpers.DefaultTagHelperContent()));
        await field.ProcessAsync(context, output);
        var html = output.Content.GetContent();

        Assert.Contains("data-sep=\";\" data-max-length=\"20\" data-duplicates data-data-x=\"&quot;y&quot;\">", html);
        Assert.DoesNotContain("onclick", html);
        Assert.DoesNotContain("Bad_Name", html);
        Assert.Contains("data-value=\"a\" data-colour=\"#abc\"", html);
        Assert.DoesNotContain("url(x)", html);
    }

    private static string Placeholders(string text) => string.Join(',', PlaceholderRegex().Matches(text).Select(m => m.Value).Order());

    private static IDisposable Culture(string name) => new CultureScope(name.Length == 0 ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(name));

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex PlaceholderRegex();

    [GeneratedRegex(@"(?:UiTexts\.(?:Get|Format)|UiHtml\.Text)\(""([A-Za-z.]+)""")]
    private static partial Regex KeyUse();

    private sealed class CultureScope : IDisposable
    {
        private readonly (CultureInfo, CultureInfo) _before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);

        public CultureScope(CultureInfo culture)
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }

        public void Dispose() => (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = _before;
    }
}
