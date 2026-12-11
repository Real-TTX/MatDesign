using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Threading;

namespace MatDesktop;

/// <summary>
/// The menu of the program in the menu bar of macOS (DESK-03), the one under its name: "Über ThixWrite", "Einstellungen …", "ThixWrite ausblenden", "Andere ausblenden",
/// "Alle einblenden", "ThixWrite beenden". Without a menu of its own Avalonia shows "About Avalonia" (its own dialog) and "Hide Avalonia Application" there.
/// <list type="bullet">
/// <item><see cref="MatTheme.Install"/> already gives every program a menu without Avalonia's: the name of the program, no About and no settings, and the standard items of
/// Avalonia (in English).</item>
/// <item><see cref="Install"/> (in <c>Application.Initialize</c>, after <see cref="MatTheme.Install"/>) adds About and the settings of the program.</item>
/// <item><see cref="UseMatAppMenu"/> on the <see cref="AppBuilder"/> (in <c>Program.BuildAvaloniaApp</c>) leaves out Avalonia's standard items, so that the menu has its own in the
/// language of <see cref="MatText"/>: hide, hide others, show all, quit (⌘H, ⌥⌘H, ⌘Q).</item>
/// </list>
/// On Windows and Linux the menu is not shown (a program there has its menu in its window).
/// </summary>
public static class MatAppMenu
{
    private static bool _switchedOff;

    /// <summary>
    /// True when Avalonia's standard items are switched off, so that the menu has its own: by <see cref="UseMatAppMenu"/>, or by the program's own <c>MacOSPlatformOptions</c> with
    /// <c>DisableDefaultApplicationMenuItems = true</c> (a program that gives other options for the Mac – <c>ShowInDock = false</c> – sets it there: Avalonia keeps only the last options of a type).
    /// </summary>
    public static bool HasOwnStandardItems => _switchedOff || OptionSwitchedOff();

    /// <summary>
    /// Leaves out the standard items Avalonia adds to the menu of the program on macOS (Services, Hide, Hide Others, Show All, Quit – in English): <see cref="Install"/> then adds its own in the
    /// language of the program. Call it in <c>BuildAvaloniaApp</c>: <c>AppBuilder.Configure&lt;App&gt;().UsePlatformDetect().UseMatAppMenu()</c>. Elsewhere than on macOS it changes nothing.
    /// It gives Avalonia a <c>MacOSPlatformOptions</c> of its own: a program that has one already (<c>ShowInDock</c> …) does not call it but sets <c>DisableDefaultApplicationMenuItems = true</c> in
    /// its own (the last <c>With</c> of a type wins, so the two would undo each other).
    /// </summary>
    public static AppBuilder UseMatAppMenu(this AppBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // MacOSPlatformOptions is in Avalonia.Native, which every program has (Avalonia.Desktop) but this toolkit does not reference: found by its name
        var options = Type.GetType("Avalonia.MacOSPlatformOptions, Avalonia.Native");
        var disable = options?.GetProperty("DisableDefaultApplicationMenuItems");
        var with = typeof(AppBuilder).GetMethods().FirstOrDefault(m => m.Name == nameof(AppBuilder.With) && m.IsGenericMethodDefinition && m.GetParameters() is [{ ParameterType.IsGenericParameter: true }]);
        if (!OperatingSystem.IsMacOS() || options is null || disable is null || with is null)
        {
            return builder;
        }

        var value = Activator.CreateInstance(options);
        disable.SetValue(value, true);
        with.MakeGenericMethod(options).Invoke(builder, [value]);
        _switchedOff = true;
        return builder;
    }

    /// <summary>Whether the <c>MacOSPlatformOptions</c> Avalonia was given switch the standard items off.</summary>
    private static bool OptionSwitchedOff()
    {
        if (!OperatingSystem.IsMacOS() || Type.GetType("Avalonia.MacOSPlatformOptions, Avalonia.Native") is not { } type)
        {
            return false;
        }

        // the options Avalonia keeps in its locator (not public in Avalonia 11): read by reflection, and none when that ever fails
        try
        {
            var locator = typeof(AvaloniaLocator).GetProperty("Current", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
            var options = locator?.GetType().GetMethod("GetService", [typeof(Type)])?.Invoke(locator, [type]);
            return options is not null && type.GetProperty("DisableDefaultApplicationMenuItems")?.GetValue(options) is true;
        }
        catch (Exception exception) when (exception is TargetInvocationException or MemberAccessException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>
    /// Sets the menu of the program: <paramref name="appName"/> is its name (also <see cref="Application.Name"/>), <paramref name="about"/> opens its About (Info, the backstage's About …),
    /// <paramref name="settings"/> its settings (⌘,). Either may be null, and is then left out. <paramref name="quit"/> is what "beenden" (⌘Q) does: the program's own way to end (a program with a
    /// tray that only hides its window on closing passes it); null asks the windows to close and ends the program, as Avalonia's Quit does. Returns the menu, which a program may extend.
    /// </summary>
    public static NativeMenu Install(Application app, string appName, Action? about = null, Action? settings = null, Action? quit = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        app.Name = appName;
        var menu = Build(appName, about, settings, HasOwnStandardItems, quit);
        NativeMenu.SetMenu(app, menu);
        return menu;
    }

    /// <summary>The name Avalonia gives a program that names none: the menu would say "Hide Avalonia Application".</summary>
    public const string AvaloniaDefaultName = "Avalonia Application";

    /// <summary>The items of the menu: About, the settings, and with <paramref name="standardItems"/> hide, hide others, show all and quit.</summary>
    public static NativeMenu Build(string appName, Action? about, Action? settings, bool standardItems, Action? quit = null)
    {
        var menu = new NativeMenu();
        if (about is not null)
        {
            menu.Add(Item(MatText.Format("menu.about", appName), null, about));
        }

        if (settings is not null)
        {
            Separate(menu);
            menu.Add(Item(MatText.Get("menu.settings"), new KeyGesture(Key.OemComma, KeyModifiers.Meta), settings));
        }

        if (standardItems)
        {
            Separate(menu);
            menu.Add(Item(MatText.Format("menu.hide", appName), new KeyGesture(Key.H, KeyModifiers.Meta), () => MacApp.Send("hide:")));
            menu.Add(Item(MatText.Get("menu.hideOthers"), new KeyGesture(Key.H, KeyModifiers.Meta | KeyModifiers.Alt), () => MacApp.Send("hideOtherApplications:")));
            menu.Add(Item(MatText.Get("menu.showAll"), null, () => MacApp.Send("unhideAllApplications:")));
            menu.Add(new NativeMenuItemSeparator());
            menu.Add(Item(MatText.Format("menu.quit", appName), new KeyGesture(Key.Q, KeyModifiers.Meta), quit ?? Quit));
        }

        return menu;
    }

    private static NativeMenuItem Item(string header, KeyGesture? gesture, Action action)
    {
        var item = new NativeMenuItem(header) { Gesture = gesture };
        item.Click += (_, _) => Dispatcher.UIThread.Post(action);
        return item;
    }

    private static void Separate(NativeMenu menu)
    {
        if (menu.Items.Count > 0 && menu.Items[^1] is not NativeMenuItemSeparator)
        {
            menu.Add(new NativeMenuItemSeparator());
        }
    }

    /// <summary>Quit as Avalonia's own item does: the windows are asked to close (a program may still say no), then the program ends.</summary>
    private static void Quit()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.TryShutdown();
        }
    }
}
