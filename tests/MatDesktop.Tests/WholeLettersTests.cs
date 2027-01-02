using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace MatDesktop.Tests;

/// <summary>
/// The dots of a bold "Ö" on a Mac (<see cref="MatTheme.WholeLetters"/>): the line of its font is lower than the letter. A text moved up out of its field plays that here with the font of any system.
/// </summary>
public sealed class WholeLettersTests
{
    private const int Left = 40, Top = 60;

    private static TextBlock Low(string text) => new()
    {
        Text = text, FontSize = 30, FontWeight = FontWeight.Bold, Padding = new Thickness(0, -12, 0, 0), Foreground = Brushes.Black,
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(Left, Top, 0, 0),
    };

    private static Window Draw(Control content, bool isMac)
    {
        var window = new Window { Width = 400, Height = 200, Background = Brushes.White, Content = content };
        if (isMac)
        {
            window.Styles.Add(MatTheme.WholeLetters());
        }

        return Ui.Show(window);
    }

    /// <summary>How many pixels of a part of the window have ink.</summary>
    private static int Ink(Window window, Rect part)
    {
        using var frame = Ui.Frame(window);
        using var pixels = frame.Lock();
        var count = 0;
        for (var y = (int)part.Top; y < (int)part.Bottom; y++)
        {
            for (var x = (int)part.Left; x < (int)part.Right; x++)
            {
                count += Marshal.ReadByte(pixels.Address, y * pixels.RowBytes + x * 4 + 1) < 128 ? 1 : 0;
            }
        }

        return count;
    }

    [AvaloniaFact]
    public void The_dots_above_the_line_are_drawn()
    {
        var above = new Rect(0, 0, 400, Top);
        var window = Draw(Low("Öffnen"), isMac: true);
        Assert.True(Ink(window, above) > 0, "nothing above the line");
        window.Close();

        // the test sees the fault: the same text as Avalonia draws it
        var cut = Low("Öffnen");
        cut.ClipToBounds = true;
        window = Draw(cut, isMac: false);
        Assert.Equal(0, Ink(window, above));
        window.Close();
    }

    [AvaloniaFact]
    public void A_text_too_long_for_its_field_still_ends_there()
    {
        var text = Low("Öffnen und Schließen");
        text.Width = 100;
        var window = Draw(text, isMac: true);
        Assert.True(Ink(window, new Rect(Left, 0, 100, 200)) > 0);
        Assert.Equal(0, Ink(window, new Rect(Left + 100, 0, 400 - Left - 100, 200)));

        // the field follows the text when it grows
        text.Width = 200;
        Assert.True(Ink(window, new Rect(Left + 100, 0, 100, 200)) > 0);
        Assert.Equal(0, Ink(window, new Rect(Left + 200, 0, 400 - Left - 200, 200)));
        window.Close();
    }

    [AvaloniaFact]
    public void Lines_that_have_no_room_stay_away()
    {
        var text = Low("Eins Zwei Drei Vier Fünf");
        (text.Width, text.Height, text.TextWrapping) = (80, 40, TextWrapping.Wrap);
        var window = Draw(text, isMac: true);
        Assert.Equal(0, Ink(window, new Rect(0, Top + 50, 400, 200 - Top - 50)));
        window.Close();
    }

    [AvaloniaFact]
    public void A_button_has_it_and_a_text_that_wants_to_be_cut_off_is()
    {
        var wanted = Low("Öffnen");
        wanted.ClipToBounds = true;
        var window = Draw(new StackPanel { Children = { new Button { Content = "Öffnen" }, new Button { Content = new MatIconLabel("folder-open", "Öffnen") }, new AccessText { Text = "_Öffnen" }, wanted } }, isMac: true);
        var words = window.GetVisualDescendants().OfType<Button>().SelectMany(b => b.GetVisualDescendants().OfType<TextBlock>()).Concat(window.GetVisualDescendants().OfType<AccessText>()).ToList();
        Assert.Equal(3, words.Count);
        Assert.All(words, w => Assert.False(w.ClipToBounds));
        Assert.True(wanted.ClipToBounds);
        window.Close();
    }

    [AvaloniaFact]
    public void The_theme_brings_it_on_a_mac_only()
    {
        var text = Low("Öffnen");
        var window = Draw(text, isMac: false);
        Assert.Equal(!OperatingSystem.IsMacOS(), text.ClipToBounds);
        Assert.Equal(OperatingSystem.IsMacOS(), text.Clip is not null);
        window.Close();
    }
}
