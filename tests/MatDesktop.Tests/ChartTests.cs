using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

namespace MatDesktop.Tests;

/// <summary><see cref="MatChart"/>: bars, lines and a ring in the colours of the tokens, the same numbers as a table, and what happens with data that is none, one, negative, too many or too long.</summary>
public sealed class ChartTests
{
    [AvaloniaFact]
    public void Bars_show_every_value_from_the_line_of_zero_and_the_table_has_their_texts()
    {
        var (window, chart) = Show(ChartSample.Months);
        var bars = chart.Plot.Marks;
        Assert.Equal(12 + 11, bars.Count); // this year has eleven months yet
        Assert.Equal(["2026", "2025", "in progress"], chart.LegendTexts);
        var zero = bars[0].Place.Bottom;
        Assert.All(bars, bar => Assert.Equal(zero, bar.Place.Bottom, 3));
        Assert.True(Of(bars, 6, 0).Height > Of(bars, 0, 0).Height);
        Assert.True(Of(bars, 0, 1).X >= Of(bars, 0, 0).Right); // side by side, never over each other

        Assert.Equal(("Dec", 2), (chart.Rows[11].Label, chart.Rows[11].Texts.Count));
        Assert.Equal(["18,400.00 €", "15,900.00 €"], chart.Rows[0].Texts);
        Assert.Equal("", chart.Rows[11].Texts[0]);

        Press(window, chart.TableButton);
        Assert.Equal((12, true), (chart.Table!.ItemCount, chart.IsTable));
        var texts = chart.Table.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToList();
        Assert.Contains("18,400.00 €", texts);
        Assert.Contains("Month", texts);
        Assert.Equal("Show as chart", AutomationProperties.GetName(chart.TableButton));
        window.Close();
    }

    [AvaloniaFact]
    public void The_keys_go_through_the_categories_and_a_screen_reader_hears_the_values()
    {
        var (window, chart) = Show(ChartSample.Months);
        Assert.Equal("", chart.Readout);
        chart.Plot.Focus(NavigationMethod.Tab);
        window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
        Assert.Equal("Dec: 2025 21,100.00 €", chart.Readout);
        window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Assert.Equal("Nov (in progress): 2026 9,300.00 € · 2025 20,700.00 €", chart.Readout);
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.Equal("", chart.Readout);

        var peer = ControlAutomationPeer.CreatePeerForElement(chart.Plot);
        Assert.Equal("Revenue per month", peer.GetName());
        Assert.StartsWith("Jan: 2026 18,400.00 € · 2025 15,900.00 €. Feb:", AutomationProperties.GetHelpText(chart.Plot), StringComparison.Ordinal);
        window.Close();
    }

    [AvaloniaFact]
    public void New_values_leave_the_keyboard_and_the_chosen_category()
    {
        var (window, chart) = Show(ChartSample.Months);
        chart.Plot.Focus(NavigationMethod.Tab);
        window.KeyPressQwerty(PhysicalKey.Home, RawInputModifiers.None);
        chart.Data = ChartSample.Months with { Series = [ChartSample.Months.Series[1]] };
        Ui.Settle(window);
        Assert.Equal((true, 0, "Jan: 15,900.00 €"), (chart.Plot.IsFocused, chart.Selected, chart.Readout));
        chart.Data = ChartSample.Negative; // other categories: none of them is chosen
        Ui.Settle(window);
        Assert.Equal((true, null, ""), (chart.Plot.IsFocused, chart.Selected, chart.Readout));

        // from the table back to the drawing
        chart.IsTable = true;
        Ui.Settle(window);
        chart.Table!.FocusChosen(NavigationMethod.Tab);
        chart.IsTable = false;
        Ui.Settle(window);
        Assert.True(chart.Plot.IsFocused);
        window.Close();
    }

    [AvaloniaFact]
    public void One_series_is_named_only_beside_a_category_that_still_runs()
    {
        var one = ChartSample.Months with { Series = [ChartSample.Months.Series[0]] };
        var (window, chart) = Show(one);
        Assert.Equal(["2026", "in progress"], chart.LegendTexts);
        chart.Data = one with { Partial = null };
        Assert.Empty(chart.LegendTexts);
        window.Close();
    }

    [AvaloniaFact]
    public void A_page_with_a_table_of_its_own_has_no_button_for_one()
    {
        var (window, chart) = Show(ChartSample.Months);
        Assert.True(chart.TableButton.IsVisible);
        chart.OffersTable = false;
        chart.Data = ChartSample.Months with { Kind = MatChartKind.Line }; // it stays away with new values
        Assert.False(chart.TableButton.IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void A_ring_counts_only_the_values_with_a_name()
    {
        var (window, chart) = Show(new MatChartData(MatChartKind.Ring, ["A"], [new MatChartSeries("Parts", [0, 5], ["0", "5"])]));
        Assert.False(chart.CanDraw);
        window.Close();
    }

    [AvaloniaFact]
    public void The_sum_never_lies_across_a_small_ring()
    {
        var data = new MatChartData(MatChartKind.Ring, ["A", "B", "C", "D", "E", "F"], [new MatChartSeries("Parts", [.. Enumerable.Repeat(1m, 6)], [.. Enumerable.Repeat("1", 6)])]) { Total = "1,234,567.00 €", TotalLabel = "Revenue" };
        var (window, chart) = Show(data, 300);
        var inner = ((Math.Min(chart.Plot.Bounds.Width, chart.Plot.Bounds.Height) / 2) - 5) * 0.68;
        Assert.All(chart.Plot.Words, word => Assert.InRange(word.Place.Width, 0, inner * 2));
        chart.PlotHeight = 420;
        Ui.Settle(window);
        Ui.Frame(window);
        Assert.Contains(chart.Plot.Words, word => word.Text == data.Total);
        window.Close();
    }

    [AvaloniaFact]
    public void The_pointer_chooses_the_category_below_it()
    {
        var (window, chart) = Show(ChartSample.Months);
        var bar = Of(chart.Plot.Marks, 3, 0);
        window.MouseMove(chart.Plot.TranslatePoint(new Point(bar.Center.X, 20), window)!.Value);
        Assert.Equal(3, chart.Selected);
        window.MouseMove(new Point(2, 2));
        Assert.Null(chart.Selected);
        window.Close();
    }

    [AvaloniaFact]
    public void Lines_have_a_point_for_every_value()
    {
        var (window, chart) = Show(ChartSample.Months with { Kind = MatChartKind.Line });
        Assert.Equal(23, chart.Plot.Marks.Count);
        Assert.True(Of(chart.Plot.Marks, 0, 0).X < Of(chart.Plot.Marks, 1, 0).X);
        window.Close();
    }

    [AvaloniaFact]
    public void A_ring_shows_its_parts_with_their_texts_and_the_given_sum()
    {
        var (window, chart) = Show(ChartSample.Ring);
        Assert.Equal(4, chart.Plot.Marks.Count);
        Assert.Equal(["Consulting 41,200.00 €", "Hosting 28,900.00 €", "Hardware 12,400.00 €", "Training 3,100.00 €"], chart.LegendTexts);
        Assert.Contains(chart.Plot.Words, word => word.Text == "85,600.00 €");
        chart.Plot.Focus(NavigationMethod.Tab);
        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Assert.Equal("Consulting: 41,200.00 €", chart.Readout);
        window.Close();
    }

    [AvaloniaFact]
    public void One_part_that_is_everything_is_a_whole_ring()
    {
        var (window, chart) = Show(new MatChartData(MatChartKind.Ring, ["Consulting"], [new MatChartSeries("Revenue", [10], ["10.00 €"])]));
        Assert.True(chart.CanDraw);
        var mark = Assert.Single(chart.Plot.Marks).Place;
        Assert.Equal(mark.Width, mark.Height, 1);
        window.Close();
    }

    [AvaloniaFact]
    public void Without_values_it_says_so_and_before_the_first_data_nothing()
    {
        var (window, chart) = Show(null);
        Assert.DoesNotContain("No values", TextsOf(window));
        chart.Data = new MatChartData(MatChartKind.Bar, [], []);
        Ui.Settle(window);
        Assert.Contains("No values", TextsOf(window));
        Assert.False(chart.TableButton.IsEffectivelyVisible);
        chart.Data = new MatChartData(MatChartKind.Line, ["Jan"], [new MatChartSeries("2026", [], [])]);
        Ui.Settle(window);
        Assert.Contains("No values", TextsOf(window));
        window.Close();
    }

    [AvaloniaFact]
    public void One_value_and_only_zeros_are_drawn_on_an_axis()
    {
        foreach (var kind in new[] { MatChartKind.Bar, MatChartKind.Line })
        {
            var (window, chart) = Show(new MatChartData(kind, ["Jan"], [new MatChartSeries("2026", [120], ["120.00 €"])]));
            Assert.Single(chart.Plot.Marks);
            chart.Data = new MatChartData(kind, ["Jan", "Feb"], [new MatChartSeries("2026", [0, 0], ["0.00 €", "0.00 €"])]);
            Ui.Settle(window);
            Ui.Frame(window);
            Assert.Contains(chart.Plot.Words, word => word.Text == "0");
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Negative_values_go_down_from_the_line_of_zero()
    {
        var (window, chart) = Show(ChartSample.Negative);
        var (up, down) = (Of(chart.Plot.Marks, 0, 0), Of(chart.Plot.Marks, 1, 0));
        Assert.Equal(up.Bottom, down.Top, 3);
        Assert.Contains(chart.Plot.Words, word => word.Text.StartsWith('-') || word.Text.StartsWith('\u2212'));
        window.Close();

        // the parts of a whole cannot be negative
        (window, chart) = Show(ChartSample.Negative with { Kind = MatChartKind.Ring });
        Assert.False(chart.CanDraw);
        Assert.NotNull(chart.Table);
        Assert.False(chart.TableButton.IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void Thousands_of_values_keep_their_highest_and_their_lowest_and_no_word_lies_on_another()
    {
        var values = Enumerable.Range(0, 5000).Select(at => at == 3210 ? 900m : at == 1234 ? -700m : at % 50).ToList();
        foreach (var kind in new[] { MatChartKind.Bar, MatChartKind.Line })
        {
            var (window, chart) = Show(new MatChartData(kind, [.. values.Select((_, at) => $"Day {at}")], [new MatChartSeries("2026", values, [.. values.Select(value => $"{value} €")])]));
            Assert.InRange(chart.Plot.Marks.Count, 100, 2000);
            Assert.Contains(chart.Plot.Marks, mark => mark.Category == 3210);
            Assert.Contains(chart.Plot.Marks, mark => mark.Category == 1234);
            AssertClear(chart);
            Assert.Equal(5000, chart.Rows.Count);
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Long_names_stay_in_the_chart_and_no_word_lies_on_another()
    {
        foreach (var width in new[] { 300, 720 })
        {
            var (window, chart) = Show(ChartSample.LongNames, width);
            AssertClear(chart);
            Assert.All(chart.Plot.Words, word => Assert.InRange(word.Place.Right, 0, chart.Plot.Bounds.Width + 0.5));
            chart.Data = ChartSample.LongNames with { Kind = MatChartKind.Ring, Series = [ChartSample.LongNames.Series[0]], Total = "1,234,567,890.00 €", TotalLabel = "Everything that was sold in this year" };
            Ui.Settle(window);
            Ui.Frame(window);
            var inner = (Math.Min(chart.Plot.Bounds.Width, chart.Plot.Bounds.Height) - 10) * 0.68;
            Assert.All(chart.Plot.Words, word => Assert.InRange(word.Place.Width, 1, inner));
            Assert.Equal(width == 720, chart.Plot.Words.Exists(word => word.Text.StartsWith("1,234", StringComparison.Ordinal))); // in the small ring there is no room for it
            window.Close();
        }
    }

    [AvaloniaFact]
    public void More_series_or_parts_than_it_can_tell_apart_are_the_table()
    {
        var five = Enumerable.Range(1, 5).Select(at => new MatChartSeries($"Series {at}", [at], [$"{at}"])).ToList();
        var (window, chart) = Show(new MatChartData(MatChartKind.Bar, ["Jan"], five));
        Assert.Equal((false, 5), (chart.CanDraw, chart.Rows[0].Texts.Count));
        Assert.NotNull(chart.Table);
        chart.Data = new MatChartData(MatChartKind.Bar, ["Jan"], five[..4]);
        Assert.True(chart.CanDraw);
        chart.Data = new MatChartData(MatChartKind.Ring, [.. Enumerable.Range(0, 7).Select(at => $"Part {at}")], [new MatChartSeries("Parts", [.. Enumerable.Repeat(1m, 7)], [.. Enumerable.Repeat("1", 7)])]);
        Assert.False(chart.CanDraw);
        window.Close();
    }

    [AvaloniaFact]
    public void The_colours_are_the_tokens_in_light_and_dark()
    {
        try
        {
            foreach (var dark in new[] { false, true })
            {
                Ui.Theme(dark);
                var (window, chart) = Show(ChartSample.Months);
                var frame = Ui.Frame(window);
                Assert.Equal(ColourOf(window, "Mat.Accent"), PixelAt(frame, chart, Of(chart.Plot.Marks, 6, 0).Center));
                AssertNear(Over(ColourOf(window, "Mat.BorderStrong"), ColourOf(window, "Mat.Surface")), PixelAt(frame, chart, Of(chart.Plot.Marks, 6, 1).Center));
                AssertNear(PixelAt(frame, chart, Of(chart.Plot.Marks, 6, 1).Center), PixelAt(frame, chart, Of(chart.Plot.Marks, 10, 1).Center)); // the November of last year does not
                Assert.NotEqual(ColourOf(window, "Mat.Accent"), PixelAt(frame, chart, Of(chart.Plot.Marks, 10, 0).Center)); // November still runs
                window.Close();
            }
        }
        finally
        {
            Ui.Theme(false);
        }
    }

    [AvaloniaTheory]
    [InlineData("#295cff")] // blue, like the ink of a notice
    [InlineData("#C34F00")] // orange, like the one of a warning
    [InlineData("#f59e0b")]
    public void No_two_parts_of_a_ring_look_the_same(string accent)
    {
        try
        {
            foreach (var dark in new[] { false, true })
            {
                Ui.Theme(dark);
                var (window, chart) = Show(new MatChartData(MatChartKind.Ring, ["A", "B", "C", "D", "E", "F"], [new MatChartSeries("Parts", [.. Enumerable.Repeat(1m, 6)], [.. Enumerable.Repeat("1", 6)])]));
                window.Resources.MergedDictionaries.Add(MatTheme.Colors(MatPalette.For(accent, dark: false), MatPalette.For(accent, dark: true)));
                var frame = Ui.Frame(window);
                var plot = chart.Plot.Bounds;
                var radius = ((Math.Min(plot.Width, plot.Height) / 2) - 5) * 0.84;
                var colours = Enumerable.Range(0, 6).Select(at => (at + 0.5) / 6 * 2 * Math.PI).Select(turn => PixelAt(frame, chart, new Point((plot.Width / 2) + (radius * Math.Sin(turn)), (plot.Height / 2) - (radius * Math.Cos(turn))))).ToList();
                AssertNear(ColourOf(window, "Mat.Accent"), colours[0]);
                for (var at = 0; at < 6; at++)
                {
                    for (var other = at + 1; other < 6; other++)
                    {
                        Assert.True(Math.Abs(colours[at].R - colours[other].R) + Math.Abs(colours[at].G - colours[other].G) + Math.Abs(colours[at].B - colours[other].B) > 60, $"{(dark ? "dark" : "light")}: {at} and {other} are {colours[at]} and {colours[other]}");
                    }
                }

                window.Close();
            }
        }
        finally
        {
            Ui.Theme(false);
        }
    }

    [Theory]
    [InlineData(0, 0, 0, 5, 1)]
    [InlineData(0, 100, 0, 100, 20)]
    [InlineData(0, 21_100, 0, 25_000, 5_000)]
    [InlineData(-30, 70, -50, 100, 50)]
    [InlineData(-0.4, 0, -0.4, 0, 0.1)]
    [InlineData(500, 510, 0, 600, 200)]
    public void The_axis_goes_through_zero_in_round_steps(double min, double max, double low, double high, double step)
    {
        var scale = MatChartScale.Of(min, max);
        Assert.Equal((low, high, step), (Math.Round(scale.Low, 9), Math.Round(scale.High, 9), Math.Round(scale.Step, 9)));
        Assert.InRange(scale.Lines().Count(), 3, 6);
    }

    [Fact]
    public void The_marks_of_the_axis_are_short()
    {
        Assert.Equal(["0", "4 k", "10 k"], MatChartScale.Of(0, 10_000).Lines().Where(line => line is 0 or 4000 or 10_000).Select(MatChartScale.Of(0, 10_000).TextOf));
        Assert.Equal("1.5 m", MatChartScale.Of(0, 2_400_000).TextOf(1_500_000));
        Assert.Equal("0.2", MatChartScale.Of(0, 1).TextOf(0.2));
        Assert.Equal("−5 k", MatChartScale.Of(-5_000, 10_000).TextOf(-5000));
    }

    private static (MatWindow Window, MatChart Chart) Show(MatChartData? data, double width = 720)
    {
        var chart = new MatChart("Revenue per month") { Data = data };
        var window = Ui.Show(new MatWindow { Width = width, Height = 340, Content = new Border { Padding = new Thickness(20), Child = chart }.Themed("MatCard") });
        Ui.Frame(window);
        return (window, chart);
    }

    private static Rect Of(List<(int Category, int Series, Rect Place)> marks, int category, int series) => marks.Single(mark => mark.Category == category && mark.Series == series).Place;

    private static void AssertClear(MatChart chart)
    {
        var words = chart.Plot.Words;
        Assert.NotEmpty(words);
        for (var first = 0; first < words.Count; first++)
        {
            for (var second = first + 1; second < words.Count; second++)
            {
                Assert.False(words[first].Place.Intersects(words[second].Place), $"{words[first].Text} lies on {words[second].Text}");
            }
        }
    }

    private static List<string?> TextsOf(Window window) => [.. window.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text)];

    private static void Press(Window window, Button button)
    {
        button.Focus();
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Ui.Settle(window);
    }

    private static Color Over(Color colour, Color surface)
    {
        byte Mix(byte one, byte other) => (byte)Math.Round((one * colour.A / 255d) + (other * (1 - (colour.A / 255d))));
        return new Color(255, Mix(colour.R, surface.R), Mix(colour.G, surface.G), Mix(colour.B, surface.B));
    }

    private static void AssertNear(Color expected, Color actual) =>
        Assert.True(Math.Abs(expected.R - actual.R) <= 2 && Math.Abs(expected.G - actual.G) <= 2 && Math.Abs(expected.B - actual.B) <= 2, $"{actual} instead of {expected}");

    private static Color ColourOf(Window window, string token) => window.TryFindResource(token, window.ActualThemeVariant, out var value) && value is ISolidColorBrush brush ? brush.Color : throw new KeyNotFoundException(token);

    private static Color PixelAt(WriteableBitmap frame, MatChart chart, Point point)
    {
        var at = chart.Plot.TranslatePoint(point, TopLevel.GetTopLevel(chart)!)!.Value;
        using var locked = frame.Lock();
        var pixel = new byte[4];
        System.Runtime.InteropServices.Marshal.Copy(locked.Address + ((int)at.Y * locked.RowBytes) + ((int)at.X * 4), pixel, 0, 4);
        return locked.Format == Avalonia.Platform.PixelFormat.Bgra8888 ? new Color(255, pixel[2], pixel[1], pixel[0]) : new Color(255, pixel[0], pixel[1], pixel[2]);
    }
}

/// <summary>Made-up numbers for the tests and the pictures of the charts.</summary>
internal static class ChartSample
{
    private static readonly decimal[] This = [18_400, 16_900, 21_300, 19_800, 22_500, 24_100, 26_700, 20_200, 23_900, 25_400, 9_300];
    private static readonly decimal[] Before = [15_900, 17_200, 18_800, 18_100, 19_600, 21_000, 22_300, 17_500, 20_100, 22_800, 20_700, 21_100];

    public static MatChartData Months { get; } = new(MatChartKind.Bar, ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
        [new MatChartSeries("2026", This, Euros(This)), new MatChartSeries("2025", Before, Euros(Before), IsComparison: true)]) { Partial = 10, Category = "Month" };

    public static MatChartData Ring { get; } = new(MatChartKind.Ring, ["Consulting", "Hosting", "Hardware", "Training"], [new MatChartSeries("Revenue", [41_200, 28_900, 12_400, 3_100], Euros(41_200, 28_900, 12_400, 3_100))])
    {
        Total = "85,600.00 €", TotalLabel = "Revenue",
    };

    public static MatChartData Negative { get; } = new(MatChartKind.Bar, ["Q1", "Q2", "Q3", "Q4"], [new MatChartSeries("Result", [8_200, -3_100, 4_400, -900], Euros(8_200, -3_100, 4_400, -900))]);

    public static MatChartData LongNames { get; } = new(MatChartKind.Bar,
        ["Hafenblick Hotel and Restaurant Company Ltd", "Northern Light Theatre and Event Technology", "The Association of Friends of the Old Lighthouse", "Municipal Works of a Town by the Sea"],
        [new MatChartSeries("Revenue of the current financial year", [9_100, 7_400, 5_200, 800], Euros(9_100, 7_400, 5_200, 800)), new MatChartSeries("Revenue of the year before that one", [8_000, 7_900, 2_100, 0], Euros(8_000, 7_900, 2_100, 0), IsComparison: true)]);

    private static string[] Euros(params decimal[] values) => [.. values.Select(value => value.ToString("N2", System.Globalization.CultureInfo.InvariantCulture) + " €")];
}
