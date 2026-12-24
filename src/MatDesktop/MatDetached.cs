// Plain C#, only System: a WinForms tray can take it too.
using System.Diagnostics;

namespace MatDesktop;

/// <summary>
/// Starts a script that has to outlive the program: the one that replaces the bundle after the end of the program (an update, <see cref="MatLegacyInstall"/>).
/// <para>On a Mac a plain child is not enough, macOS ends what a program leaves behind. A program started at sign-in is the job of a LaunchAgent, and when a job ends, launchd kills the rest of its
/// process group: the update was never installed, and the program stayed away until the next sign-in. A program in the Dock that was opened by hand is cleaned up after by the login window about a second
/// later, with SIGTERM. So the script gets a process group of its own and ignores SIGTERM. That also helps a LaunchAgent written long ago; its key <c>AbandonProcessGroup</c> would only count once launchd
/// has read the file again.</para>
/// </summary>
public static class MatDetached
{
    /// <summary>"set -m" puts the background job into its own process group. bash by name: dash and zsh cannot do it without a terminal, and /bin/sh may be one of them.</summary>
    private const string OnItsOwn = "trap '' TERM; set -m; \"$@\" </dev/null >/dev/null 2>&1 &";

    /// <summary>
    /// Starts <paramref name="shell"/> (a full path, <c>/bin/sh</c>) with <paramref name="arguments"/>; when this returns on a Mac, the script is on its own and the program may end at once. False when nothing
    /// was started; throws what <see cref="Process.Start(ProcessStartInfo)"/> throws.
    /// </summary>
    public static bool Start(string shell, params string[] arguments)
    {
        ArgumentException.ThrowIfNullOrEmpty(shell);
        ArgumentNullException.ThrowIfNull(arguments);
        if (!OperatingSystem.IsMacOS())
        {
            using var child = Process.Start(new ProcessStartInfo(shell, arguments) { UseShellExecute = false });
            return child is not null;
        }

        using var starter = Process.Start(new ProcessStartInfo("/bin/bash", ["-c", OnItsOwn, "bash", shell, .. arguments]) { UseShellExecute = false });
        starter?.WaitForExit(); // it only starts the script
        return starter is { ExitCode: 0 };
    }
}
