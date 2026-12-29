using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace MatDesktop.Tests;

/// <summary>The fonts of the toolkit; on Linux they are the system's (<see cref="MatFonts"/>).</summary>
public sealed class FontsTests
{
    [AvaloniaFact]
    public void The_interface_has_a_font_of_the_interface_and_code_one_of_a_fixed_width()
    {
        Assert.Equal(WidthOf("iiii", MatTheme.MonoFont()), WidthOf("WWWW", MatTheme.MonoFont()), 0.01);
        Assert.True(WidthOf("iiii", MatTheme.UiFont()) < WidthOf("WWWW", MatTheme.UiFont()));
        if (OperatingSystem.IsLinux())
        {
            Assert.Equal(MatFonts.Sans, new Typeface(MatTheme.UiFont()).GlyphTypeface.FamilyName);
            Assert.Equal(MatFonts.Mono, new Typeface(MatTheme.MonoFont()).GlyphTypeface.FamilyName);
            Assert.Equal(FontWeight.Bold, new Typeface(MatTheme.UiFont(), weight: FontWeight.Bold).GlyphTypeface.Weight);
        }
    }

    [Fact]
    public void The_general_names_at_the_end_of_a_list_of_fonts_lead_to_the_fonts_of_the_system()
    {
        var options = MatFonts.Options();
        Assert.Equal(MatFonts.Sans, options.DefaultFamilyName);
        Assert.Equal((MatFonts.Sans, MatFonts.Serif, MatFonts.Mono),
            (options.FontFamilyMappings!["sans-serif"].Name, options.FontFamilyMappings["serif"].Name, options.FontFamilyMappings["Monospace"].Name));
        Assert.DoesNotContain(new[] { MatFonts.Sans, MatFonts.Serif, MatFonts.Mono }, name => name.Length == 0 || options.FontFamilyMappings.ContainsKey(name));
    }

    /// <summary>What a program writes for code of its own: Consolas on Windows, Menlo on macOS, the general name on Linux, which Avalonia does not know by itself.</summary>
    [AvaloniaFact]
    public void A_list_of_fonts_that_ends_with_monospace_has_a_fixed_width_on_every_system()
    {
        var family = new FontFamily("Consolas, Menlo, monospace");
        Assert.Equal(WidthOf("iiii", family), WidthOf("WWWW", family), 0.01);
    }

    private static double WidthOf(string text, FontFamily family)
    {
        using var layout = new TextLayout(text, new Typeface(family), 14, Brushes.Black);
        return layout.WidthIncludingTrailingWhitespace;
    }
}
