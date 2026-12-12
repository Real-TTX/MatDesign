// Plain C#, only System (and the registry of Windows): a WinForms setup can take it too.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace MatDesktop;

/// <summary>The old name of a program that was renamed (ThixPhoto → MatPhoto): what <see cref="MatLegacyInstall"/> looks for.</summary>
/// <param name="OldProduct">The old product name: its exe (<c>ThixPhoto.exe</c>), program and data folder, autostart value, uninstall entry, shortcuts and exit signal (<c>ThixPhoto.Exit</c>).</param>
/// <param name="NewProduct">The new product name (<c>MatPhoto</c>): the bundle <c>MatPhoto.app</c> the old one is renamed to.</param>
/// <param name="OldBundleId">macOS: the old bundle id (<c>info.schmoldt.thixphoto</c>), also the label of the old LaunchAgent.</param>
public sealed record MatLegacyNames(string OldProduct, string NewProduct, string OldBundleId)
{
    /// <summary>Files at the top of the data folder whose name starts with the key get the value instead (<c>thixphoto.db</c> → <c>matphoto.db</c>, with <c>-wal</c> and <c>-shm</c>).</summary>
    public IReadOnlyDictionary<string, string> FileRenames { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Windows: the old setup put its program folder on the user's PATH (a command line).</summary>
    public bool OldProgramFolderOnPath { get; init; }

    /// <summary>What is not taken from the old data folder: packages in passing and the old logs.</summary>
    public IReadOnlyCollection<string> SkippedFolders { get; init; } = ["updates", "logs", "downloads"];
}

/// <summary>What <see cref="MatLegacyInstall.AdoptData"/> found.</summary>
public enum MatLegacyAdoption
{
    /// <summary>There is no old data folder.</summary>
    NoOldData,

    /// <summary>Done at an earlier start (the marker is there).</summary>
    AlreadyDone,

    /// <summary>The old data was moved into the new data folder.</summary>
    Adopted,

    /// <summary>The new program had data of its own already (settings or a database): the old folder stays where it is.</summary>
    KeptOwnData,

    /// <summary>Moving failed (logged); the next start tries again.</summary>
    Failed,
}

/// <summary>
/// A program that was renamed takes over what its old installation leaves (MatPhoto from ThixPhoto, MatLauncher from ThixLauncher …). The old program still asks its old update
/// manifest; CI writes that one too, pointing at the new package, so the old updater installs the new program (Windows: it starts the new setup with "--update"; macOS: it puts
/// the new bundle into the old one's place – <c>ThixPhoto.app</c> then holds MatPhoto). Then the new program, at its start:
/// <list type="bullet">
///   <item><see cref="OldBundleToRename"/> (macOS): it runs from the old bundle – <see cref="StartRename"/> moves it to <c>MatPhoto.app</c> and opens it again; nothing else happens at that start.</item>
///   <item><see cref="StopOldProcesses"/>: a running old program (tray / menu bar) is asked to end (Windows: its exit signal), then ended.</item>
///   <item><see cref="AdoptData"/>: the old data folder is MOVED into the new one (instant on one disk, an index of gigabytes too; without updates, logs and downloads), the files of
///     <see cref="MatLegacyNames.FileRenames"/> renamed – only when the new program has no settings and no database of its own yet. Once: a marker file says so.</item>
///   <item><see cref="ChoicesOfOldInstallation"/> (Windows, the first install of the new program): the old autostart and desktop shortcut, as they are.</item>
///   <item><see cref="RemoveOldInstallation"/>: carries the old autostart and desktop shortcut over (callbacks of the program), removes the old autostart, shortcuts, uninstall entry,
///     PATH entry and program folder (macOS: old bundles that are still the old app, the old LaunchAgent) and – once adopted – what is left of the old data folder.</item>
/// </list>
/// Secrets (Windows DPAPI with the old entropy, the old Keychain service) stay with the program's own token store: it reads the old protection when the new one fails.
/// Never throws for a file or registry problem: it is logged and the next start tries again.
/// </summary>
public sealed class MatLegacyInstall
{
    /// <summary>Written into the new data folder once the old data was looked at (its text: the result and the time).</summary>
    public const string AdoptedMarker = "adopted-from-old-name.txt";

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string EnvironmentKeyPath = "Environment";

    private readonly Action<string> _log;

    /// <param name="names">The old names.</param>
    /// <param name="dataDirectory">The new program's data folder (<c>%LocalAppData%\MatPhoto</c>).</param>
    /// <param name="places">The old places; null = the real ones of <paramref name="names"/> (tests give folders and registry keys of their own).</param>
    /// <param name="log">Where the steps go (the program's log).</param>
    public MatLegacyInstall(MatLegacyNames names, string dataDirectory, MatLegacyPlaces? places = null, Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        Names = names;
        DataDirectory = dataDirectory;
        Places = places ?? MatLegacyPlaces.Real(names);
        _log = log ?? (_ => { });
    }

    public MatLegacyNames Names { get; }

    /// <summary>The new data folder.</summary>
    public string DataDirectory { get; }

    public MatLegacyPlaces Places { get; }

    private string MarkerFile => Path.Combine(DataDirectory, AdoptedMarker);

    /// <summary>The result written in the marker at an earlier start, or null.</summary>
    public MatLegacyAdoption? EarlierAdoption
    {
        get
        {
            try
            {
                var text = File.Exists(MarkerFile) ? File.ReadAllText(MarkerFile) : null;
                var word = text?.Split((char[])[' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                return Enum.TryParse<MatLegacyAdoption>(word, out var result) ? result : null;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Moves the old data folder into the new one, once (see the class). <paramref name="ownDataFiles"/> are the files that say the new program has data of its own
    /// (<c>settings.json</c>, <c>matphoto.db</c>; names in the new data folder): is one of them there, nothing is moved.
    /// </summary>
    public MatLegacyAdoption AdoptData(params string[] ownDataFiles)
    {
        try
        {
            if (File.Exists(MarkerFile))
            {
                return MatLegacyAdoption.AlreadyDone;
            }

            var old = Places.DataDirectory;
            if (!Directory.Exists(old) || SamePath(old, DataDirectory))
            {
                return MatLegacyAdoption.NoOldData;
            }

            if (ownDataFiles.Any(name => File.Exists(Path.Combine(DataDirectory, name))))
            {
                _log($"{Names.OldProduct}: {Names.NewProduct} has data of its own, {old} stays as it is");
                WriteMarker(MatLegacyAdoption.KeptOwnData);
                return MatLegacyAdoption.KeptOwnData;
            }

            Directory.CreateDirectory(DataDirectory);
            var moved = 0;
            foreach (var entry in Directory.EnumerateFileSystemEntries(old).ToList())
            {
                var name = Path.GetFileName(entry);
                if (Directory.Exists(entry) ? Names.SkippedFolders.Contains(name, StringComparer.OrdinalIgnoreCase) : name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var target = Path.Combine(DataDirectory, Directory.Exists(entry) ? name : NewFileName(name));
                if (Path.Exists(target))
                {
                    continue; // written by the new program already (its first log, a lock): never overwritten
                }

                MoveWithRetry(entry, target);
                moved++;
            }

            WriteMarker(MatLegacyAdoption.Adopted);
            _log($"{Names.OldProduct}: data taken over from {old} ({moved} entries)");
            return MatLegacyAdoption.Adopted;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _log($"{Names.OldProduct}: data could not be taken over (next start again): {exception.Message}");
            return MatLegacyAdoption.Failed;
        }
    }

    /// <summary>The new name of a file at the top of the old data folder (<see cref="MatLegacyNames.FileRenames"/>).</summary>
    public string NewFileName(string name)
    {
        foreach (var (oldPrefix, newPrefix) in Names.FileRenames)
        {
            if (name.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return newPrefix + name[oldPrefix.Length..];
            }
        }

        return name;
    }

    /// <summary>Windows: is the old program installed (its exe or its uninstall entry)? macOS: is there a bundle that is still the old app?</summary>
    public bool IsOldInstallationPresent =>
        OperatingSystem.IsMacOS() || Places.ForceMac
            ? Places.BundleCandidates.Any(IsOldBundle)
            : File.Exists(Path.Combine(Places.ProgramFolder, Names.OldProduct + ".exe")) || HasUninstallEntry();

    /// <summary>The old autostart: Windows its value under Run, macOS its LaunchAgent.</summary>
    public bool HasOldAutostart
    {
        get
        {
            if (OperatingSystem.IsMacOS() || Places.ForceMac)
            {
                return File.Exists(Places.LaunchAgentFile);
            }

            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            using var key = Registry.CurrentUser.OpenSubKey(Places.RunKeyPath);
            return key?.GetValue(Names.OldProduct) is string command && command.Length > 0;
        }
    }

    public bool HasOldDesktopShortcut => File.Exists(Places.DesktopShortcut);

    /// <summary>The old installation's autostart and desktop shortcut (null, null when there is none): the first install of the new program keeps them as they were.</summary>
    public (bool? DesktopShortcut, bool? Autostart) ChoicesOfOldInstallation() =>
        IsOldInstallationPresent ? (OperatingSystem.IsMacOS() ? null : HasOldDesktopShortcut, HasOldAutostart) : (null, null);

    /// <summary>Asks a running old program to end (Windows: its exit signal <c>&lt;OldProduct&gt;.Exit</c>) and ends it after 10 s. True when one ran.</summary>
    public bool StopOldProcesses()
    {
        if (Places.IsTest)
        {
            return false; // tests never touch processes
        }

        var running = Process.GetProcessesByName(Names.OldProduct).Where(process => process.Id != Environment.ProcessId).ToList();
        if (running.Count == 0)
        {
            return false;
        }

        if (OperatingSystem.IsWindows() && EventWaitHandle.TryOpenExisting(Names.OldProduct + ".Exit", out var exitSignal))
        {
            exitSignal.Set();
            exitSignal.Dispose();
        }

        foreach (var process in running)
        {
            try
            {
                if (!process.WaitForExit(TimeSpan.FromSeconds(10)))
                {
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit(TimeSpan.FromSeconds(10));
                }
            }
            catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // already gone
            }
            finally
            {
                process.Dispose();
            }
        }

        _log($"{Names.OldProduct}: the running program was ended");
        return true;
    }

    /// <summary>
    /// Removes what is left of the old installation (see the class). <paramref name="enableAutostart"/> runs when the old program started with the system and the new one should
    /// too (the program checks its own entry), <paramref name="enableDesktopShortcut"/> when the old one had a desktop shortcut (Windows). <paramref name="ownExecutable"/> is the
    /// running program (its bundle is never removed). Returns the steps taken (for the log and the tests).
    /// </summary>
    public IReadOnlyList<string> RemoveOldInstallation(string ownExecutable, Action? enableAutostart = null, Action? enableDesktopShortcut = null)
    {
        var steps = new List<string>();
        try
        {
            if (HasOldAutostart)
            {
                enableAutostart?.Invoke();
                RemoveOldAutostart();
                steps.Add("old autostart removed");
            }

            if (OperatingSystem.IsMacOS() || Places.ForceMac)
            {
                RemoveMacBundles(ownExecutable, steps);
            }
            else if (OperatingSystem.IsWindows())
            {
                RemoveWindowsInstallation(enableDesktopShortcut, steps);
            }

            // the old data only once it was moved: what is left are its updates and logs. Kept (the new program had its own) or failed: it stays.
            if (EarlierAdoption == MatLegacyAdoption.Adopted && Directory.Exists(Places.DataDirectory) && DeleteFolder(Places.DataDirectory))
            {
                steps.Add("old data folder removed");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            _log($"{Names.OldProduct} could not be removed completely (next start again): {exception.Message}");
        }

        if (steps.Count > 0)
        {
            _log($"Old {Names.OldProduct}: {string.Join(", ", steps)}");
        }

        return steps;
    }

    /// <summary>macOS: the bundle of <paramref name="executablePath"/> when it is the old one's place (<c>ThixPhoto.app</c>, filled by the old updater), else null.</summary>
    public string? OldBundleToRename(string executablePath)
    {
        var bundle = BundleOf(executablePath);
        return bundle is not null && string.Equals(Path.GetFileName(bundle), Names.OldProduct + ".app", StringComparison.OrdinalIgnoreCase) ? bundle : null;
    }

    /// <summary>The new bundle beside <paramref name="oldBundle"/>: <c>…/MatPhoto.app</c>.</summary>
    public string RenamedBundle(string oldBundle) => Path.Combine(Path.GetDirectoryName(oldBundle)!, Names.NewProduct + ".app");

    /// <summary>
    /// macOS: a short shell script waits until this process has ended, moves <paramref name="oldBundle"/> to <see cref="RenamedBundle"/> (a bundle already there goes; on a failure
    /// the old place stays and is opened) and opens it again with <paramref name="arguments"/>. The caller ends right afterwards.
    /// </summary>
    [SupportedOSPlatform("macos")]
    public void StartRename(string oldBundle, string scriptFolder, string logFile, string arguments = "--tray")
    {
        Directory.CreateDirectory(scriptFolder);
        var script = Path.Combine(scriptFolder, "rename-app.sh");
        File.WriteAllText(script, RenameScript(Environment.ProcessId, oldBundle, RenamedBundle(oldBundle), logFile, arguments));
        _log($"Moving {oldBundle} to {RenamedBundle(oldBundle)} after the exit of process {Environment.ProcessId}");
        Process.Start(new ProcessStartInfo("/bin/sh") { ArgumentList = { script }, UseShellExecute = false })?.Dispose();
    }

    /// <summary>The script of <see cref="StartRename"/>. Paths are single-quoted shell words.</summary>
    public static string RenameScript(int processId, string oldBundle, string newBundle, string logFile, string arguments) => $"""
        #!/bin/sh
        # Written by MatDesktop (MatLegacyInstall): gives the app bundle its new name once the program has ended.
        OLD={Quote(oldBundle)}
        NEW={Quote(newBundle)}
        LOG={Quote(logFile)}
        while kill -0 {processId} 2>/dev/null; do sleep 0.5; done
        rm -rf "$NEW.old"
        [ -d "$NEW" ] && mv "$NEW" "$NEW.old"
        if mv "$OLD" "$NEW"; then
          rm -rf "$NEW.old"
          echo "$(date) renamed to $NEW" >> "$LOG"
          OPEN="$NEW"
        else
          [ -d "$NEW.old" ] && [ ! -d "$NEW" ] && mv "$NEW.old" "$NEW"
          echo "$(date) rename failed, $OLD kept" >> "$LOG"
          OPEN="$OLD"
        fi
        xattr -dr com.apple.quarantine "$OPEN" 2>/dev/null
        open "$OPEN" --args {arguments}

        """;

    /// <summary>A bundle that is still the old app (its Info.plist names the old bundle id), not one the old updater filled with the new program.</summary>
    public bool IsOldBundle(string bundle)
    {
        var plist = Path.Combine(bundle, "Contents", "Info.plist");
        try
        {
            return File.Exists(plist) && File.ReadAllText(plist).Contains($"<string>{Names.OldBundleId}</string>", StringComparison.Ordinal);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The <c>.app</c> folder of an executable inside it (<c>…/X.app/Contents/MacOS/X</c>), or null.</summary>
    public static string? BundleOf(string? executablePath)
    {
        var macOsFolder = Path.GetDirectoryName(executablePath ?? "");
        var contents = Path.GetDirectoryName(macOsFolder ?? "");
        var bundle = Path.GetDirectoryName(contents ?? "");
        return bundle is not null && bundle.EndsWith(".app", StringComparison.OrdinalIgnoreCase) &&
               string.Equals(Path.GetFileName(macOsFolder), "MacOS", StringComparison.Ordinal) &&
               string.Equals(Path.GetFileName(contents), "Contents", StringComparison.Ordinal)
            ? bundle
            : null;
    }

    /// <summary>A PATH value without <paramref name="folder"/> (any case, with or without a trailing backslash); the other entries as they were.</summary>
    public static string WithoutPathEntry(string path, string folder)
    {
        var wanted = folder.TrimEnd('\\', '/');
        return string.Join(';', path.Split(';').Where(entry => !string.Equals(entry.Trim().TrimEnd('\\', '/'), wanted, StringComparison.OrdinalIgnoreCase)));
    }

    internal static string Quote(string value) => "'" + value.Replace("'", "'\\''", StringComparison.Ordinal) + "'";

    private void RemoveOldAutostart()
    {
        if (OperatingSystem.IsMacOS() || Places.ForceMac)
        {
            File.Delete(Places.LaunchAgentFile);
        }
        else if (OperatingSystem.IsWindows())
        {
            using var key = Registry.CurrentUser.OpenSubKey(Places.RunKeyPath, writable: true);
            key?.DeleteValue(Names.OldProduct, throwOnMissingValue: false);
        }
    }

    [SupportedOSPlatform("windows")]
    private void RemoveWindowsInstallation(Action? enableDesktopShortcut, List<string> steps)
    {
        if (File.Exists(Places.DesktopShortcut))
        {
            enableDesktopShortcut?.Invoke();
            DeleteFile(Places.DesktopShortcut);
            steps.Add("old desktop shortcut removed");
        }

        if (File.Exists(Places.StartMenuShortcut))
        {
            DeleteFile(Places.StartMenuShortcut);
            steps.Add("old Start menu entry removed");
        }

        if (HasUninstallEntry())
        {
            Registry.CurrentUser.DeleteSubKeyTree(Places.UninstallKeyPath, throwOnMissingSubKey: false);
            steps.Add("old uninstall entry removed");
        }

        if (Names.OldProgramFolderOnPath && RemoveFromUserPath(Places.ProgramFolder))
        {
            steps.Add("old program folder removed from PATH");
        }

        if (Directory.Exists(Places.ProgramFolder) && DeleteFolder(Places.ProgramFolder))
        {
            steps.Add("old program folder removed");
        }
    }

    [SupportedOSPlatform("windows")]
    private bool RemoveFromUserPath(string folder)
    {
        using var key = Registry.CurrentUser.OpenSubKey(Places.EnvironmentKeyPath, writable: true);
        if (key?.GetValue("Path", null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not string path)
        {
            return false;
        }

        var cleaned = WithoutPathEntry(path, folder);
        if (cleaned == path)
        {
            return false;
        }

        key.SetValue("Path", cleaned, key.GetValueKind("Path") == RegistryValueKind.String ? RegistryValueKind.String : RegistryValueKind.ExpandString);
        return true;
    }

    private void RemoveMacBundles(string ownExecutable, List<string> steps)
    {
        var own = BundleOf(ownExecutable);
        foreach (var bundle in Places.BundleCandidates)
        {
            if (!SamePath(bundle, own ?? "") && IsOldBundle(bundle) && DeleteFolder(bundle))
            {
                steps.Add($"old bundle {bundle} removed");
            }
        }
    }

    private bool HasUninstallEntry()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        using var key = Registry.CurrentUser.OpenSubKey(Places.UninstallKeyPath);
        return key is not null;
    }

    private void WriteMarker(MatLegacyAdoption result)
    {
        Directory.CreateDirectory(DataDirectory);
        File.WriteAllText(MarkerFile, $"{result} {Names.OldProduct} {Places.DataDirectory} {DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)}\n");
    }

    /// <summary>The setup that just ended may still hold its file a moment: a few tries.</summary>
    private static void MoveWithRetry(string source, string target)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (Directory.Exists(source))
                {
                    Directory.Move(source, target);
                }
                else
                {
                    File.Move(source, target);
                }

                return;
            }
            catch (IOException) when (attempt < 10)
            {
                Thread.Sleep(500);
            }
        }
    }

    private void DeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _log($"Could not delete {path}: {exception.Message}");
        }
    }

    /// <summary>True when the folder is gone; a file still in use (the setup that just ended) leaves it for the next start.</summary>
    private bool DeleteFolder(string path)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Delete(path, recursive: true);
                return true;
            }
            catch (DirectoryNotFoundException)
            {
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (attempt >= (Places.IsTest ? 1 : 5))
                {
                    _log($"Could not delete {path} (next start again): {exception.Message}");
                    return false;
                }

                Thread.Sleep(1000);
            }
        }
    }

    private static bool SamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(b.Length == 0 ? "." : b).TrimEnd(Path.DirectorySeparatorChar),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}

/// <summary>Where the old installation lies. <see cref="Real"/> for the program; tests give their own folders and registry keys (<see cref="ForTests"/>).</summary>
public sealed record MatLegacyPlaces(
    string DataDirectory,
    string ProgramFolder,
    string StartMenuShortcut,
    string DesktopShortcut,
    string LaunchAgentFile,
    IReadOnlyList<string> BundleCandidates,
    string UninstallKeyPath,
    string RunKeyPath,
    string EnvironmentKeyPath)
{
    /// <summary>Tests: no processes are touched, a folder that cannot go is not tried again.</summary>
    public bool IsTest { get; init; }

    /// <summary>Tests: the macOS steps (LaunchAgent, bundles) on any system.</summary>
    public bool ForceMac { get; init; }

    /// <summary>
    /// The real places of <paramref name="names"/>: Windows <c>%LocalAppData%\ThixPhoto</c>, <c>%LocalAppData%\Programs\ThixPhoto</c>, <c>ThixPhoto.lnk</c> in the Start menu and on the
    /// desktop, <c>HKCU\…\Uninstall\ThixPhoto</c>, the value <c>ThixPhoto</c> under Run; macOS <c>~/Library/Application Support/ThixPhoto</c>, the LaunchAgent of the old bundle id and
    /// <c>ThixPhoto.app</c> in /Applications and ~/Applications.
    /// </summary>
    public static MatLegacyPlaces Real(MatLegacyNames names)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var userFolder = OperatingSystem.IsMacOS() ? Path.Combine(home, "Library", "Application Support") : local;
        return new MatLegacyPlaces(
            Path.Combine(userFolder, names.OldProduct),
            Path.Combine(local, "Programs", names.OldProduct),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), names.OldProduct + ".lnk"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), names.OldProduct + ".lnk"),
            Path.Combine(home, "Library", "LaunchAgents", names.OldBundleId + ".plist"),
            [Path.Combine("/Applications", names.OldProduct + ".app"), Path.Combine(home, "Applications", names.OldProduct + ".app")],
            $@"Software\Microsoft\Windows\CurrentVersion\Uninstall\{names.OldProduct}",
            @"Software\Microsoft\Windows\CurrentVersion\Run",
            "Environment");
    }

    /// <summary>Every place inside <paramref name="folder"/>; the registry under <c>HKCU\Software\MatDesktopTests\&lt;folder name&gt;</c>.</summary>
    public static MatLegacyPlaces ForTests(MatLegacyNames names, string folder, bool mac = false)
    {
        var registry = @"Software\MatDesktopTests\" + Path.GetFileName(folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return new MatLegacyPlaces(
            Path.Combine(folder, "old-data"),
            Path.Combine(folder, "Programs", names.OldProduct),
            Path.Combine(folder, "StartMenu", names.OldProduct + ".lnk"),
            Path.Combine(folder, "Desktop", names.OldProduct + ".lnk"),
            Path.Combine(folder, "LaunchAgents", names.OldBundleId + ".plist"),
            [Path.Combine(folder, "Applications", names.OldProduct + ".app")],
            registry + @"\Uninstall",
            registry + @"\Run",
            registry + @"\Environment")
        {
            IsTest = true,
            ForceMac = mac,
        };
    }
}
