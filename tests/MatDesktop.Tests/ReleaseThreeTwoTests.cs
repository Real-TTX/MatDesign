using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

namespace MatDesktop.Tests;

/// <summary>
/// What 0.3.2 fixed: the word mark beside the logo of the title bar stays where it is. 0.3.1 and older took it out of the bar and put it back on every change of the window state;
/// on Windows, after a minimised or maximised window, it could come back unmeasured, and only the logo showed until the menu was folded and opened again (ThixPhoto on 2026-12-02,
/// ThixSense on 2026-12-03, both seen in the dark theme). Headless the word mark is measured again, so these tests hold the cause: the same control, in the same place, never taken out.
/// </summary>
public sealed class ReleaseThreeTwoTests
{
    /// <summary>A main window with a title bar and a word mark, as a program builds it; counts how often the word mark leaves the tree and comes back.</summary>
    private sealed class Sample
    {
        public Sample(bool dark)
        {
            Ui.Theme(dark);
            Mark = new TextBlock { Text = "ThixExample" }.Themed("MatText.SectionTitle");
            Bar = new MatTitleBar { AppName = "ThixExample", WordMark = Mark, CloseKey = "Esc", ShowCaptionButtons = true };
            Window = Ui.Show(new MatWindow { Width = 900, Height = 400, Title = "ThixExample", Content = new DockPanel { Children = { Bar } } });
            Brand = Mark.GetVisualParent();
            Mark.DetachedFromVisualTree += (_, _) => Detached++;
            Mark.AttachedToVisualTree += (_, _) => Attached++;
        }

        public TextBlock Mark { get; }

        public MatTitleBar Bar { get; }

        public MatWindow Window { get; }

        /// <summary>The panel of the logo and the name, where the word mark stands.</summary>
        public Visual? Brand { get; }

        public int Detached { get; private set; }

        public int Attached { get; private set; }

        public void State(WindowState state)
        {
            Window.WindowState = state;
            Ui.Settle(Window);
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_word_mark_stays_the_same_control_in_the_bar_through_every_change_of_the_window_state(bool dark)
    {
        var sample = new Sample(dark);
        var mark = sample.Mark;
        Assert.NotNull(sample.Brand);
        Assert.True(mark.IsEffectivelyVisible);
        var width = mark.Bounds.Width;
        Assert.True(width > 0);

        // what the ThixPhoto session did with a real window (ShowWindow 3, 6, 9), and back and forth once more
        foreach (var state in new[] { WindowState.Maximized, WindowState.Minimized, WindowState.Normal, WindowState.Maximized, WindowState.Normal, WindowState.Minimized, WindowState.Maximized })
        {
            sample.State(state);
            Assert.Same(sample.Brand, mark.GetVisualParent());
            Assert.Same(mark, sample.Bar.WordMark);
            Assert.True(mark.IsAttachedToVisualTree(), $"{state}: the word mark is out of the tree");
        }

        sample.State(WindowState.Normal);
        Assert.Equal(0, sample.Detached);
        Assert.Equal(0, sample.Attached);
        Assert.True(mark.IsEffectivelyVisible);
        Assert.Equal(width, mark.Bounds.Width, 1);
        Assert.Equal(1, sample.Bar.GetVisualDescendants().Count(v => ReferenceEquals(v, mark)));

        // the caption buttons still follow the state
        sample.State(WindowState.Maximized);
        Assert.Equal("Restore", Avalonia.Automation.AutomationProperties.GetName(sample.Bar.CaptionButtons[1]));
        sample.State(WindowState.Normal);
        Assert.Equal("Maximise", Avalonia.Automation.AutomationProperties.GetName(sample.Bar.CaptionButtons[1]));
        Assert.Equal(0, sample.Detached);
        sample.Window.Close();
    }

    [AvaloniaFact]
    public void The_word_mark_stays_when_the_theme_the_name_the_logo_or_the_close_key_change()
    {
        var sample = new Sample(dark: false);
        Ui.Theme(true);
        Ui.Settle(sample.Window);
        sample.Bar.AppName = "ThixExample 2";
        sample.Bar.CloseKey = "Ctrl+W";
        sample.Bar.Logo = null;
        Ui.Settle(sample.Window);
        Ui.Theme(false);
        Ui.Settle(sample.Window);

        Assert.Equal(0, sample.Detached);
        Assert.Same(sample.Brand, sample.Mark.GetVisualParent());
        Assert.True(sample.Mark.IsEffectivelyVisible);
        Assert.Equal("Close (Ctrl+W)", ToolTip.GetTip(sample.Bar.CaptionButtons[2]));
        sample.Window.Close();
    }

    [AvaloniaFact]
    public void A_new_word_mark_takes_the_place_of_the_old_one_and_none_gives_the_name_back()
    {
        var sample = new Sample(dark: true);
        var other = new TextBlock { Text = "Other" };
        sample.Bar.WordMark = other;
        Ui.Settle(sample.Window);

        Assert.Equal(1, sample.Detached);
        Assert.Null(sample.Mark.GetVisualParent());
        Assert.Same(sample.Brand, other.GetVisualParent());
        Assert.True(other.IsEffectivelyVisible);
        var name = sample.Bar.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "ThixExample");
        Assert.False(name.IsVisible);

        sample.Bar.WordMark = null;
        Ui.Settle(sample.Window);
        Assert.Null(other.GetVisualParent());
        Assert.True(name.IsEffectivelyVisible);
        Assert.Equal(2, ((Panel)sample.Brand!).Children.Count);

        // the same word mark set again is not taken out
        sample.Bar.WordMark = other;
        Ui.Settle(sample.Window);
        var detached = 0;
        other.DetachedFromVisualTree += (_, _) => detached++;
        sample.Bar.WordMark = other;
        sample.State(WindowState.Maximized);
        sample.State(WindowState.Normal);
        Assert.Equal(0, detached);
        Assert.Same(sample.Brand, other.GetVisualParent());
        sample.Window.Close();
    }

    [AvaloniaFact]
    public void A_folded_menu_keeps_the_name_hidden_through_a_change_of_the_window_state()
    {
        // with a word mark
        var sample = new Sample(dark: true);
        sample.Bar.IsNameVisible = false;
        sample.State(WindowState.Maximized);
        sample.State(WindowState.Normal);
        Assert.False(sample.Mark.IsVisible);
        Assert.False(sample.Bar.IsNameVisible);
        sample.Bar.IsNameVisible = true;
        Ui.Settle(sample.Window);
        Assert.True(sample.Mark.IsEffectivelyVisible);
        Assert.Equal(0, sample.Detached);

        // without one: the name stays hidden too, also when it changes
        sample.Bar.WordMark = null;
        sample.Bar.IsNameVisible = false;
        sample.State(WindowState.Maximized);
        sample.Bar.AppName = "Renamed";
        sample.State(WindowState.Normal);
        Assert.False(sample.Bar.IsNameVisible);

        // a word mark set while the menu is folded comes hidden and shows when it opens
        var other = new TextBlock { Text = "Other" };
        sample.Bar.WordMark = other;
        Ui.Settle(sample.Window);
        Assert.False(other.IsVisible);
        sample.Bar.IsNameVisible = true;
        Ui.Settle(sample.Window);
        Assert.True(other.IsEffectivelyVisible);
        sample.Window.Close();
    }
}
