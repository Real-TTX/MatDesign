using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using MatDesktop;

// Says on its output what happens to it; tray-linux.js reads that.
using var instance = new MatSingleInstance("MatDesktop Tray Sample");
instance.SecondStart += (_, started) => Console.WriteLine($"second start: {string.Join('|', started)}");
if (!instance.TryClaim(args))
{
    Console.WriteLine("runs already");
    return 0;
}

Console.WriteLine("first");
return AppBuilder.Configure<SampleApp>().UsePlatformDetect().UseMatFonts().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);

internal sealed class SampleApp : Application
{
    private MatTray? _tray;

    public override void Initialize() => MatTheme.Install(this, new MatThemeOptions("#295cff"));

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        var desktop = (IClassicDesktopStyleApplicationLifetime)ApplicationLifetime!;
        var menu = new MatTrayMenu("Tray Sample", "1.0", quit: () => desktop.Shutdown())
        {
            Open = () => Console.WriteLine("open"),
            // what a program does whose person switches the icon off and on again (TrayIcon.GetIcons, as the programs do it)
            HideIcon = () => ShowIcon(false),
        };
        menu.AddOwn("Dispose", () => { _tray?.Dispose(); Console.WriteLine("disposed"); });
        _tray = new MatTray(this, menu, Mark());
        Console.WriteLine("tray");
    }

    private void ShowIcon(bool visible)
    {
        foreach (var icon in TrayIcon.GetIcons(this) ?? [])
        {
            icon.IsVisible = visible;
        }

        Console.WriteLine(visible ? "shown" : "hidden");
    }

    private static RenderTargetBitmap Mark()
    {
        var icon = new MatIcon { Icon = "bell", Size = 64, Foreground = Avalonia.Media.Brushes.Black };
        icon.Measure(new Size(64, 64));
        icon.Arrange(new Rect(0, 0, 64, 64));
        var bitmap = new RenderTargetBitmap(new PixelSize(64, 64));
        bitmap.Render(icon);
        return bitmap;
    }
}
