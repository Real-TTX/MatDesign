// Plain C#, only System: a WinForms tray can take it too.
using System.Diagnostics;

namespace MatDesktop;

/// <summary>
/// Starts the program again (a change that takes effect at the next start, like the language: DESK-08). The new process gets <see cref="Argument"/> and the id of this one and waits at the very
/// start of <c>Main</c> (<see cref="WaitForPrevious"/>) until this one has ended, so that it is the first instance (DESK-05) and not a second start that is handed to the old one.
/// <code>
/// // Main, first line:  args = MatRestart.WaitForPrevious(args);
/// // the button:        if (MatRestart.Start()) ExitApplication();
/// </code>
/// </summary>
public static class MatRestart
{
    /// <summary>The argument that carries the id of the process to wait for.</summary>
    public const string Argument = "--mat-restart-after";

    /// <summary>
    /// Starts the program file of this process again with <paramref name="args"/> and the argument to wait for this process; the caller ends the program right after (its own way: the tray's Quit).
    /// False when there is no program file (a test host, <c>dotnet MatX.dll</c>) or the start failed: then nothing happens and the program keeps running.
    /// </summary>
    public static bool Start(IEnumerable<string>? args = null)
    {
        var path = Environment.ProcessPath;
        if (string.IsNullOrEmpty(path) || Path.GetFileNameWithoutExtension(path).Equals("dotnet", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
        {
            return false;
        }

        var start = new ProcessStartInfo(path) { UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory };
        foreach (var arg in args ?? [])
        {
            start.ArgumentList.Add(arg);
        }

        start.ArgumentList.Add(Argument);
        start.ArgumentList.Add(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        try
        {
            using var process = Process.Start(start);
            return process is not null;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }

    /// <summary>
    /// The first line of <c>Main</c>: when <paramref name="args"/> carry <see cref="Argument"/>, waits until that process has ended (at most <paramref name="timeout"/>, 20 s by default) and returns the
    /// arguments without the two; any other arguments come back as they are.
    /// </summary>
    public static string[] WaitForPrevious(string[] args, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(args);
        var index = Array.IndexOf(args, Argument);
        if (index < 0)
        {
            return args;
        }

        var hasId = index + 1 < args.Length;
        if (hasId && int.TryParse(args[index + 1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id) && id != Environment.ProcessId)
        {
            try
            {
                using var previous = Process.GetProcessById(id);
                previous.WaitForExit(timeout ?? TimeSpan.FromSeconds(20));
            }
            catch (ArgumentException)
            {
                // it has ended already
            }
            catch (InvalidOperationException)
            {
                // it has ended while we looked
            }
        }

        return [.. args.Take(index), .. args.Skip(index + (hasId ? 2 : 1))];
    }
}
