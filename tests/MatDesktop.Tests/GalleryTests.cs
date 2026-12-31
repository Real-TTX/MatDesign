using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media.Imaging;

namespace MatDesktop.Tests;

/// <summary>
/// The pictures of MatDesktop (docs/DESKTOP.md, section 6): every window drawn without a screen from fixed sample data (the sample program "Matmon Agent", the computer ANNA-PC, the
/// user Anna, version 1.4.2 on the release channel, a pinned clock), never from the machine the test runs on. Light and dark, at their natural size. Only with
/// <c>MATDESKTOP_SHOTS=&lt;folder&gt;</c>; the site shows a choice of them (src/MatDesign.Web/wwwroot/img/desktop, prefix <c>matdesktop-</c>).
/// </summary>
public sealed class GalleryTests
{
    private const string App = "Matmon Agent";
    private const string Computer = "ANNA-PC";
    private const string Version = "1.4.2";
    private const string Server = "monitor.example.com";

    private static readonly string? Folder = Environment.GetEnvironmentVariable("MATDESKTOP_SHOTS");

    private static readonly (string Name, Func<Bitmap, Window> Make)[] Windows =
    [
        ("info", Info),
        ("setup-welcome", logo => SetupAt(logo, MatSetupStepKind.Welcome)),
        ("setup-connect", logo => SetupAt(logo, MatSetupStepKind.Connect)),
        ("setup-options", logo => SetupAt(logo, MatSetupStepKind.Options)),
        ("setup-progress", logo => SetupAt(logo, MatSetupStepKind.Progress)),
        ("setup-finish", logo => SetupAt(logo, MatSetupStepKind.Finish)),
        ("setup-uninstall", Uninstall),
        ("main-open", logo => MainWindow(logo, folded: false)),
        ("main-folded", logo => MainWindow(logo, folded: true)),
        ("notification", _ => new MatNotification("Connection lost", $"{App} cannot reach {Server}. It tries again every minute.", isWarning: true, onClick: null)),
    ];

    [AvaloniaFact]
    public void The_windows_are_drawn_from_sample_data_in_light_and_dark()
    {
        if (Folder is null)
        {
            return; // pictures only when asked for (MATDESKTOP_SHOTS)
        }

        Directory.CreateDirectory(Folder);
        var logo = ThemeTests.Mark(128);
        foreach (var dark in new[] { false, true })
        {
            Ui.Theme(dark);
            foreach (var (name, make) in Windows)
            {
                var window = make(logo);
                window.Show();
                Ui.Settle(window);
                if (window is MatSetupWindow setup && name == "setup-progress")
                {
                    Progress(setup);
                }

                if (window is MatSetupWindow done && name == "setup-finish")
                {
                    Finish(done);
                }

                Save(Ui.Frame(window), $"matdesktop-{name}-{(dark ? "dark" : "light")}.png");
                if (window is MatSetupWindow working && working.IsWorking)
                {
                    continue; // a window that is working cannot be closed; the test ends with it
                }

                window.Close();
            }
        }

        Ui.Theme(false);
        var mark = ThemeTests.Mark(64);
        foreach (var state in MatState.Standard)
        {
            var key = state.Kind.ToString().ToLowerInvariant();
            File.WriteAllBytes(Path.Combine(Folder, $"matdesktop-tray-{key}.png"), MatTrayIcons.Png(mark, state, template: false));
            File.WriteAllBytes(Path.Combine(Folder, $"matdesktop-tray-macos-{key}.png"), MatTrayIcons.Png(Template(mark), state, template: true));
        }

        Assert.All(Directory.GetFiles(Folder, "matdesktop-*.png"), f => Assert.True(new FileInfo(f).Length < 200_000, f));
    }

    /// <summary>
    /// The window of a document program (the sample word processor of <see cref="RibbonSample"/>): the ribbon on Start, the same in a narrow window (the groups shrunk), the key tips after Alt,
    /// a folded ribbon, the backstage, in light and dark.
    /// </summary>
    [AvaloniaFact]
    public void The_ribbon_the_backstage_and_the_status_bar_are_drawn_in_light_and_dark()
    {
        if (Folder is null)
        {
            return;
        }

        Directory.CreateDirectory(Folder);
        MatText.Language = "de"; // the sample is a German word processor
        try
        {
            DrawRibbons();
        }
        finally
        {
            MatText.Language = "en";
            Ui.Theme(false);
        }

        Assert.All(Directory.GetFiles(Folder, "matdesktop-*.png"), f => Assert.True(new FileInfo(f).Length < 200_000, f));
    }

    /// <summary>
    /// The pages and the long menu (the made-up program "Example" of <see cref="PageSample"/>): a list, the list with its details, a form with an error at its field, a start page, the list in a narrow window (the narrow
    /// menu), the form at 390 px, the menu with groups and its rail, in light and dark.
    /// </summary>
    [AvaloniaFact]
    public void The_pages_and_the_menu_with_groups_are_drawn_in_light_and_dark()
    {
        if (Folder is null)
        {
            return;
        }

        Directory.CreateDirectory(Folder);
        var logo = ThemeTests.Mark(128);
        foreach (var dark in new[] { false, true })
        {
            Ui.Theme(dark);
            void Draw(string name, MatWindow window, MatFormFields? withError = null)
            {
                window.Show();
                if (withError is not null)
                {
                    Ui.Settle(window); // the error comes to a form that is on the screen
                    withError.ShowError("Email", "This is no e-mail address.");
                }

                Save(Ui.Frame(window), $"matdesktop-{name}-{(dark ? "dark" : "light")}.png");
                window.Close();
            }

            Draw("pages-list", PageSample.Window(logo, PageSample.ListPage().Page, "invoices").Window);
            Draw("pages-narrow", PageSample.Window(logo, PageSample.ListPage().Page, "invoices", width: 880).Window);
            Draw("master-detail", PageSample.Window(logo, PageSample.MasterDetailPage().Split, "invoices", width: 1360).Window);
            Draw("master-detail-narrow", PageSample.Window(logo, PageSample.MasterDetailPage().Split, "invoices").Window);
            Draw("pages-today", PageSample.Window(logo, PageSample.TodayPage(), "today").Window);
            var (wide, narrow) = (PageSample.FormPage(), PageSample.FormPage());
            Draw("pages-form", PageSample.Window(logo, wide.Page, "customers").Window, wide.Fields);
            Draw("pages-form-narrow", new MatWindow { Width = 390, Height = 760, Title = PageSample.App, Content = narrow.Page }, narrow.Fields);
            Draw("nav-groups", new MatWindow { Width = MatNav.NarrowWidth, Height = 640, Title = PageSample.App, Content = Menu() });
            Draw("nav-rail", PageSample.Window(logo, PageSample.ListPage().Page, "invoices", isFolded: true).Window);
        }

        Ui.Theme(false);
        Assert.All(Directory.GetFiles(Folder, "matdesktop-*.png"), f => Assert.True(new FileInfo(f).Length < 200_000, f));

        static MatNav Menu() => new() { AppName = PageSample.App, Version = Version, Channel = MatVersion.Release, Model = PageSample.Menu(), CurrentKey = "invoices", HorizontalAlignment = HorizontalAlignment.Left };
    }

    /// <summary>The charts from made-up numbers (<see cref="ChartSample"/>): bars with the year before, lines, a ring, values below zero, long names and the table, in light and dark.</summary>
    [AvaloniaFact]
    public void The_charts_are_drawn_in_light_and_dark()
    {
        if (Folder is null)
        {
            return;
        }

        Directory.CreateDirectory(Folder);
        foreach (var dark in new[] { false, true })
        {
            Ui.Theme(dark);
            var chosen = new MatChart("Revenue per month") { Data = ChartSample.Months };
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto"), Margin = new Thickness(16) };
            Control[] cards =
            [
                Card("Revenue per month", chosen), Card("The same as lines", new MatChart("Lines") { Data = ChartSample.Months with { Kind = MatChartKind.Line } }),
                Card("Revenue by kind", new MatChart("Ring") { Data = ChartSample.Ring }), Card("Result per quarter", new MatChart("Result") { Data = ChartSample.Negative }),
                Card("Long names", new MatChart("Customers") { Data = ChartSample.LongNames }), Card("The table", new MatChart("Table") { Data = ChartSample.Months, IsTable = true }),
            ];
            for (var at = 0; at < cards.Length; at++)
            {
                Grid.SetRow(cards[at], at / 2);
                Grid.SetColumn(cards[at], at % 2);
                grid.Children.Add(cards[at]);
            }

            var window = Ui.Show(new MatWindow { Width = 1100, Height = 1040, Content = grid });
            chosen.Selected = 6;
            Save(Ui.Frame(window), $"matdesktop-charts-{(dark ? "dark" : "light")}.png");
            window.Close();
        }

        Ui.Theme(false);

        static Border Card(string title, MatChart chart) => new Border
        {
            Margin = new Thickness(8), Padding = new Thickness(20, 16),
            Child = new StackPanel { Spacing = 12, Children = { new TextBlock { Text = title }.Themed("MatText.SectionTitle"), chart } },
        }.Themed("MatCard");
    }

    private static void DrawRibbons()
    {
        foreach (var dark in new[] { false, true })
        {
            Ui.Theme(dark);
            var mode = dark ? "dark" : "light";

            var (window, ribbon, backstage, _) = RibbonSample.Window();
            window.Show();
            Save(Ui.Frame(window), $"matdesktop-ribbon-{mode}.png");

            ribbon.ShowKeyTips();
            ribbon.TypeKeyTip("S");
            Save(Ui.Frame(window), $"matdesktop-ribbon-keytips-{mode}.png");
            ribbon.HideKeyTips();
            window.FocusManager?.ClearFocus();

            ribbon.Definition.ShowContext("table");
            ribbon.SelectTab("insert");
            Save(Ui.Frame(window), $"matdesktop-ribbon-insert-{mode}.png");
            ribbon.Definition.HideContext("table");
            ribbon.SelectTab("start");

            ribbon.IsCollapsed = true;
            Save(Ui.Frame(window), $"matdesktop-ribbon-collapsed-{mode}.png");
            ribbon.IsCollapsed = false;

            backstage.Open();
            backstage.Select(backstage.Items[1]);
            window.FocusManager?.ClearFocus();
            Save(Ui.Frame(window), $"matdesktop-backstage-{mode}.png");
            window.Close();

            var (narrow, _, _, _) = RibbonSample.Window(width: 780);
            narrow.Show();
            Save(Ui.Frame(narrow), $"matdesktop-ribbon-narrow-{mode}.png");
            narrow.Close();
        }
    }

    private static void Save(Bitmap frame, string name)
    {
        frame.Save(Path.Combine(Folder!, name));
    }

    private static MatInfoWindow Info(Bitmap logo) => new(new MatInfo(App, Version, MatVersion.Release, MatState.Running,
        $"Connected to {Server}. The last report went out at 14:31.",
        [
            new MatFact("Computer", Computer),
            new MatFact("Server", $"https://{Server}"),
            new MatFact("Mode", "Service, started by the system"),
            new MatFact("Started", "12 November 2026, 09:12"),
            new MatFact("Version", MatVersion.Value(Version, MatVersion.Release), IsMono: true),
            new MatFact("Data folder", @"C:\ProgramData\Matmon Agent", IsMono: true),
        ])
    {
        Logo = logo,
        Open = () => { },
        OpenLogFolder = () => { },
    });

    private static MatSetup Definition(Bitmap logo, MatSetupMode mode, Func<MatSetupRun, Task> run) => new(App, Version, MatVersion.Release, mode,
        mode == MatSetupMode.Uninstall
            ? [MatSetupStep.Uninstall($"The service {App}, its tray, the entry in the start menu and the entry in Installed apps are removed. The server keeps the history of this computer.")]
            :
            [
                MatSetupStep.Welcome($"The {App} watches this computer and reports to your Matmon server. It runs as a service of Windows and needs administrator rights once, when the installation starts.",
                    new TextBlock { Text = @"It is installed to C:\Program Files\Matmon Agent.", TextWrapping = Avalonia.Media.TextWrapping.Wrap }.Themed("MatText.Muted")),
                MatSetupStep.Connect("The address of your Matmon server and the enrolment code from its page Computers > Add. The code is checked before anything is installed.", ConnectFields(), () => Task.FromResult<string?>(null)),
                MatSetupStep.WithOptions(null,
                    MatSetupOption.Autostart("The tray icon in the notification area; the service runs anyway"),
                    MatSetupOption.AutomaticUpdates("New versions are installed at night"),
                    MatSetupOption.DesktopShortcut("A start menu entry is always made")),
            ],
        run)
    {
        Logo = logo,
        Finish = MatSetupStep.Finish($"The {App} runs as a service and reports to {Server}. Its icon is in the notification area of the task bar."),
    };

    private static Control ConnectFields() => new StackPanel
    {
        Children =
        {
            new MatFormField { Label = "Server", Hint = "Where Matmon runs", Content = new TextBox { Text = $"https://{Server}" } },
            new MatFormField { Label = "Enrolment code", Hint = "Single use, valid for 24 hours", Content = new TextBox { Text = "K7QM-4TXC-9RHA-B2NW-P6FE" }.Use(TextBox.FontFamilyProperty, "Mat.Mono") },
        },
    };

    private static readonly TaskCompletionSource Never = new();

    private static MatSetupWindow SetupAt(Bitmap logo, MatSetupStepKind kind)
    {
        var window = new MatSetupWindow(Definition(logo, MatSetupMode.Setup, kind == MatSetupStepKind.Progress ? _ => Never.Task : _ => Task.CompletedTask));
        if (kind is MatSetupStepKind.Connect or MatSetupStepKind.Options)
        {
            window.GoTo(kind);
        }

        return window;
    }

    private static void Progress(MatSetupWindow window)
    {
        _ = window.RunAsync();
        window.Report(new MatSetupReport($"Enrol with {Server}", MatSetupStepState.Done));
        window.Report(new MatSetupReport("Copy the program", MatSetupStepState.Done));
        window.Report(new MatSetupReport($"Install the service {App}", MatSetupStepState.Running, 65));
        window.Report(new MatSetupReport("Start the tray at sign-in", MatSetupStepState.Waiting));
        Ui.Settle(window);
    }

    private static void Finish(MatSetupWindow window)
    {
        window.RunAsync().GetAwaiter().GetResult();
        Ui.Settle(window);
    }

    private static MatSetupWindow Uninstall(Bitmap logo) => new(Definition(logo, MatSetupMode.Uninstall, _ => Task.CompletedTask));

    private static MatWindow MainWindow(Bitmap logo, bool folded)
    {
        var bar = new MatTitleBar { AppName = "Matmon", Logo = logo, CloseKey = "Esc", ShowCaptionButtons = true, Center = new TextBox { Watermark = "Search checks", Width = 420, HorizontalAlignment = HorizontalAlignment.Left }.Themed("MatSearchBox") };
        var nav = new MatNav { AppName = "Matmon", Version = Version, Channel = MatVersion.Release, TitleBar = bar, IsFolded = folded, UpdateVersion = "1.5.0", FoldShortcut = "Ctrl+B" };
        if (!folded)
        {
            // the program's own at the foot of the menu: the state of the connection above the update and the version
            nav.Foot = new Border { Padding = new Thickness(8, 0, 8, 10), Child = new MatStateDot { State = MatState.Running } };
        }
        nav.Items.Add(new MatNavItem("dashboard", "Overview", "Ctrl+1") { IsCurrent = true });
        nav.Items.Add(new MatNavItem("activity", "Checks", "Ctrl+2"));
        nav.Items.Add(new MatNavItem("bell", "Alerts", "Ctrl+3"));
        nav.Items.Add(new MatNavItem("server", "Computers", "Ctrl+4"));
        nav.Settings = new MatNavItem("settings", "Settings", "Ctrl+,");

        var state = new Border
        {
            Padding = new Thickness(16, 4),
            Child = new StackPanel
            {
                Children =
                {
                    new Border { Padding = new Thickness(0, 12, 0, 4), Child = new MatStateDot { State = MatState.Running } },
                    new TextBlock { Text = $"Connected to {Server}. The last report went out at 14:31.", Margin = new Thickness(0, 0, 0, 8) }.Themed("MatText.Muted"),
                    new MatFacts { Facts = [new MatFact("Computer", Computer), new MatFact("Checks", "24, all passing"), new MatFact("Version", MatVersion.Value(Version, MatVersion.Release), IsMono: true)] },
                },
            },
        }.Themed("MatCard");
        var settings = new Border
        {
            Padding = new Thickness(16, 0),
            Child = new StackPanel
            {
                Children =
                {
                    new MatSettingRow { Title = "Start the tray at sign-in", Description = "The service runs anyway", Content = new ToggleSwitch { IsChecked = true, OnContent = string.Empty, OffContent = string.Empty } },
                    new MatSettingRow { Title = "Appearance", Description = "Follows Windows unless you choose", Content = new ComboBox { ItemsSource = new[] { "System", "Light", "Dark" }, SelectedIndex = 0, MinWidth = 140 }, BorderThickness = new Thickness(0) },
                },
            },
        }.Themed("MatCard");
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                new Button { Content = "Report now" }.Themed("MatButton.Primary"),
                new Button { Content = "Open log folder" },
            },
        };
        var page = new StackPanel
        {
            Spacing = 16,
            Margin = new Thickness(MatTokens.Size.ContentPad, 24),
            MaxWidth = 760,
            HorizontalAlignment = HorizontalAlignment.Left,
            Children = { new TextBlock { Text = "Overview" }.Themed("MatText.PageTitle"), state, settings, actions },
        };

        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        Grid.SetColumnSpan(bar, 2);
        Grid.SetRow(nav, 1);
        var scroll = new ScrollViewer { Content = page };
        Grid.SetRow(scroll, 1);
        Grid.SetColumn(scroll, 1);
        grid.Children.Add(bar);
        grid.Children.Add(nav);
        grid.Children.Add(scroll);
        var window = new MatWindow { Width = 1000, Height = 640, Title = "Matmon", Content = grid };
        return window;
    }

    /// <summary>The mark as a macOS template image: its shape in black (the alpha is what counts).</summary>
    private static Bitmap Template(Bitmap mark)
    {
        var size = mark.PixelSize;
        var shape = new Border
        {
            Width = size.Width,
            Height = size.Height,
            CornerRadius = new CornerRadius(size.Width * 0.22),
            BorderThickness = new Thickness(size.Width * 0.08),
            BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#000000")),
            Child = new MatIcon { Icon = "activity", Size = size.Width * 0.6, Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#000000")) },
        };
        shape.Measure(new Size(size.Width, size.Height));
        shape.Arrange(new Rect(0, 0, size.Width, size.Height));
        var host = new Window { Content = shape };
        host.Show();
        shape.Measure(new Size(size.Width, size.Height));
        shape.Arrange(new Rect(0, 0, size.Width, size.Height));
        var bitmap = new RenderTargetBitmap(size);
        bitmap.Render(shape);
        host.Close();
        return bitmap;
    }
}
