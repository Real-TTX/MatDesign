using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;

namespace MatDesktop.Tests;

/// <summary>
/// Where a window starts (0.3.2, <see cref="MatWindowPlacement.Restore"/>): where it was while that lies wholly on the screens connected now, else the default size centred
/// on the primary screen; maximised or in full screen again on the screen where it was, with normal bounds that fit.
/// </summary>
public sealed class WindowPlacementTests
{
    private const double DefaultWidth = 1180;
    private const double DefaultHeight = 760;

    // a laptop of 1920 × 1080 at 150 % with the task bar below, primary
    private static readonly MatScreenArea Laptop = new(0, 0, 1920, 1032, 1.5, IsPrimary: true);

    // a monitor of 2560 × 1440 at 100 % to its right
    private static readonly MatScreenArea Monitor = new(1920, 0, 2560, 1400, 1, IsPrimary: false);

    // the same monitor to the left of the laptop, its top higher
    private static readonly MatScreenArea MonitorLeft = new(-2560, -200, 2560, 1400, 1, IsPrimary: false);

    private static MatWindowPlacement Restore(MatWindowPlacement saved, params MatScreenArea[] screens) =>
        MatWindowPlacement.Restore(saved, DefaultWidth, DefaultHeight, screens);

    [Fact]
    public void A_window_that_lies_wholly_on_a_screen_starts_where_it_was()
    {
        var onLaptop = new MatWindowPlacement(100, 80, 1000, 600);
        Assert.Equal(onLaptop, Restore(onLaptop, Laptop, Monitor));

        var onMonitor = new MatWindowPlacement(2200, 100, 1600, 1000);
        Assert.Equal(onMonitor, Restore(onMonitor, Laptop, Monitor));

        // on the monitor at the left: negative coordinates are a place like any other
        var left = new MatWindowPlacement(-2400, -150, 1600, 1000);
        Assert.Equal(left, Restore(left, Laptop, MonitorLeft));
    }

    [Fact]
    public void A_window_across_two_screens_that_both_show_it_stays()
    {
        // 400 px on the laptop, the rest on the monitor; the top of both is 0
        var across = new MatWindowPlacement(1520, 100, 1000, 600);
        Assert.Equal(across, Restore(across, Laptop, Monitor));
    }

    [Fact]
    public void A_window_snapped_to_the_edge_counts_as_visible()
    {
        // Windows puts the invisible frame of a snapped window 7 px past the work area (here 7 × 1.5 = 10.5 px)
        var snapped = new MatWindowPlacement(-10, 0, 640, 695);
        Assert.Equal(snapped, Restore(snapped, Laptop));
    }

    [Fact]
    public void A_window_on_a_screen_that_is_gone_gets_the_default_size_centred_on_the_primary_screen()
    {
        var onMonitor = new MatWindowPlacement(2200, 100, 1600, 1000);
        var start = Restore(onMonitor, Laptop);

        // 1180 × 760 does not fit 1920 × 1032 at 150 % (1280 × 688): it gets the work area's height
        Assert.Equal(new MatWindowPlacement(75, 0, 1180, 688), start);
        Assert.True(MatWindowPlacement.IsVisible(start.X!.Value, start.Y!.Value, start.Width, start.Height, [Laptop]));
    }

    [Fact]
    public void A_window_partly_outside_is_put_back_in_the_middle()
    {
        var hanging = new MatWindowPlacement(1500, 100, 1000, 600);
        var start = Restore(hanging, Laptop);
        Assert.Equal(new MatWindowPlacement(75, 0, 1180, 688), start);

        // above the top of the screen (the title bar out of reach)
        var above = new MatWindowPlacement(100, -300, 600, 400);
        Assert.Equal(new MatWindowPlacement(75, 0, 1180, 688), Restore(above, Laptop));

        // across two screens whose tops differ: the corner above the laptop's top shows nothing
        var corner = new MatWindowPlacement(-400, -150, 1000, 600);
        Assert.Equal(new MatWindowPlacement(75, 0, 1180, 688), Restore(corner, Laptop, MonitorLeft));
    }

    [Fact]
    public void A_window_larger_than_the_screen_now_is_made_to_fit()
    {
        // saved on a 4K screen at 100 %, now a 1366 × 728 laptop at 100 %
        var small = new MatScreenArea(0, 0, 1366, 728, 1, IsPrimary: true);
        var big = new MatWindowPlacement(10, 10, 2400, 1500);
        var start = Restore(big, small);
        Assert.Equal(new MatWindowPlacement(93, 0, 1180, 728), start);
    }

    [Fact]
    public void A_window_never_placed_is_centred_on_the_primary_screen_in_its_size_when_that_fits()
    {
        var fits = new MatWindowPlacement(null, null, 1000, 600);
        Assert.Equal(new MatWindowPlacement(210, 66, 1000, 600), Restore(fits, Laptop, Monitor));

        var tooBig = new MatWindowPlacement(null, null, 3000, 2000);
        Assert.Equal(new MatWindowPlacement(75, 0, 1180, 688), Restore(tooBig, Laptop, Monitor));

        // the primary screen is the one marked so, not the first of the list
        Assert.Equal(new MatWindowPlacement(2700, 400, 1000, 600), Restore(fits, Laptop with { IsPrimary = false }, Monitor with { IsPrimary = true }));
    }

    [Fact]
    public void A_maximised_window_starts_maximised_on_the_screen_where_it_was()
    {
        var onMonitor = new MatWindowPlacement(2200, 100, 1600, 1000, MatWindowMode.Maximized);
        Assert.Equal(onMonitor, Restore(onMonitor, Laptop, Monitor));

        var full = onMonitor with { Mode = MatWindowMode.FullScreen };
        Assert.Equal(full, Restore(full, Laptop, Monitor));
    }

    [Fact]
    public void A_maximised_window_whose_screen_is_gone_starts_maximised_on_the_primary_screen_with_normal_bounds_that_fit()
    {
        var onMonitor = new MatWindowPlacement(2200, 100, 1600, 1000, MatWindowMode.Maximized);
        var start = Restore(onMonitor, Laptop);
        Assert.Equal(new MatWindowPlacement(75, 0, 1180, 688, MatWindowMode.Maximized), start);

        var full = Restore(onMonitor with { Mode = MatWindowMode.FullScreen }, Laptop);
        Assert.Equal(MatWindowMode.FullScreen, full.Mode);
        Assert.Equal((75, 0), (full.X, full.Y));
    }

    [Fact]
    public void A_maximised_window_partly_on_a_screen_is_maximised_there_with_its_normal_bounds_made_to_fit()
    {
        // the monitor became smaller (1920 × 1040): the normal bounds reach past its bottom, most of the window is on it
        var smaller = Monitor with { Width = 1920, Height = 1040 };
        var saved = new MatWindowPlacement(2000, 200, 1800, 1100, MatWindowMode.Maximized);
        var start = Restore(saved, Laptop, smaller);
        Assert.Equal(new MatWindowPlacement(2290, 140, 1180, 760, MatWindowMode.Maximized), start);

        // never placed: maximised on the primary screen
        Assert.Equal(new MatWindowPlacement(210, 66, 1000, 600, MatWindowMode.Maximized), Restore(new MatWindowPlacement(null, null, 1000, 600, MatWindowMode.Maximized), Laptop, Monitor));
    }

    [Fact]
    public void Without_a_screen_the_system_places_the_window_in_its_size()
    {
        var saved = new MatWindowPlacement(2200, 100, 1600, 1000, MatWindowMode.Maximized);
        Assert.Equal(saved with { X = null, Y = null }, Restore(saved));
        Assert.Equal(saved with { X = null, Y = null }, Restore(saved, Laptop with { Width = 0 }));
    }

    [Fact]
    public void A_size_that_is_no_size_is_the_default_size()
    {
        var broken = new MatWindowPlacement(100, 100, double.NaN, 0);
        Assert.Equal(new MatWindowPlacement(100, 100, DefaultWidth, DefaultHeight), Restore(broken, Monitor with { X = 0, IsPrimary = true }));
    }

    [Theory]
    [InlineData("Maximized", MatWindowMode.Maximized)]
    [InlineData("fullscreen", MatWindowMode.FullScreen)]
    [InlineData("Normal", MatWindowMode.Normal)]
    [InlineData("Minimized", MatWindowMode.Normal)]
    [InlineData("7", MatWindowMode.Normal)]
    [InlineData("", MatWindowMode.Normal)]
    [InlineData(null, MatWindowMode.Normal)]
    public void A_remembered_mode_is_read_back_and_anything_else_is_normal(string? text, MatWindowMode mode) =>
        Assert.Equal(mode, MatWindowPlacement.ParseMode(text));

    [AvaloniaFact]
    public void The_window_starts_where_the_rule_says_and_tells_when_it_moved()
    {
        var window = new MatWindow();
        var screens = window.ScreenAreas();
        Assert.NotEmpty(screens);
        var screen = screens.Single(s => s.IsPrimary);

        // a place on the screen is kept
        window.RestorePlacement(new MatWindowPlacement(screen.X + 40, screen.Y + 30, 500, 400), new Size(DefaultWidth, DefaultHeight));
        Assert.Equal(WindowStartupLocation.Manual, window.WindowStartupLocation);
        Assert.Equal(new PixelPoint(screen.X + 40, screen.Y + 30), window.Position);
        Assert.Equal((500d, 400d), (window.Width, window.Height));
        Assert.Equal(WindowState.Normal, window.WindowState);

        MatWindowPlacement? told = null;
        window.PlacementChanged += (_, placement) => told = placement;
        Ui.Show(window);
        window.CapturePlacement();
        Assert.Null(told); // nothing moved

        window.Position = new PixelPoint(screen.X + 60, screen.Y + 50);
        window.Width = 640;
        Ui.Settle(window);
        window.CapturePlacement();
        Assert.Equal(new MatWindowPlacement(screen.X + 60, screen.Y + 50, 640, 400), told);

        // maximised it keeps the normal bounds it goes back to
        window.WindowState = WindowState.Maximized;
        Ui.Settle(window);
        window.CapturePlacement();
        Assert.Equal(new MatWindowPlacement(screen.X + 60, screen.Y + 50, 640, 400, MatWindowMode.Maximized), told);
        Assert.Equal(told, window.Placement);

        // minimised it says nothing
        told = null;
        window.WindowState = WindowState.Minimized;
        Ui.Settle(window);
        window.CapturePlacement();
        Assert.Null(told);
        window.Close();
    }

    [AvaloniaFact]
    public void A_window_off_every_screen_starts_centred_and_a_maximised_one_maximised()
    {
        var window = new MatWindow();
        var screen = window.ScreenAreas().Single(s => s.IsPrimary);
        window.RestorePlacement(new MatWindowPlacement(screen.Right + 5000, screen.Y, 500, 400, MatWindowMode.Maximized), new Size(400, 300));

        Assert.Equal(WindowState.Maximized, window.WindowState);
        Assert.Equal((400d, 300d), (window.Width, window.Height));
        var pixels = new PixelSize((int)Math.Round(400 * screen.Scaling), (int)Math.Round(300 * screen.Scaling));
        Assert.Equal(new PixelPoint(screen.X + ((screen.Width - pixels.Width) / 2), screen.Y + ((screen.Height - pixels.Height) / 2)), window.Position);
        Assert.Equal(MatWindowMode.Maximized, window.Placement!.Mode);
        window.Close();
    }
}
