using Microsoft.Win32;

namespace MatDesktop.Tests;

/// <summary>
/// MatLegacyInstall (0.5.2): a renamed program (ThixPhoto → MatPhoto) takes over the old data folder and removes the old installation. Every place is a folder of the test
/// (MatLegacyPlaces.ForTests), the registry a key of its own under HKCU\Software\MatDesktopTests (Windows only), no process is touched.
/// </summary>
public sealed class LegacyInstallTests : IDisposable
{
    private static readonly MatLegacyNames Names = new("ThixPhoto", "MatPhoto", "info.schmoldt.thixphoto")
    {
        FileRenames = new Dictionary<string, string> { ["thixphoto.db"] = "matphoto.db" },
        OldProgramFolderOnPath = true,
    };

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "matdesktop-legacy-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> _log = [];

    public void Dispose()
    {
        if (OperatingSystem.IsWindows())
        {
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\MatDesktopTests\" + Path.GetFileName(_folder), throwOnMissingSubKey: false);
        }

        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private string NewData => Path.Combine(_folder, "MatPhoto");

    private MatLegacyInstall Legacy(bool mac = false) => new(Names, NewData, MatLegacyPlaces.ForTests(Names, _folder, mac), _log.Add);

    private static void Write(string path, string text = "x")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private void OldData()
    {
        var old = Path.Combine(_folder, "old-data");
        Write(Path.Combine(old, "settings.json"), "{\"theme\":\"dark\"}");
        Write(Path.Combine(old, "thixphoto.db"), "db");
        Write(Path.Combine(old, "thixphoto.db-wal"), "wal");
        Write(Path.Combine(old, "libraries", "abc", "index.db"), "index");
        Write(Path.Combine(old, "updates", "MatPhotoSetup.exe"), "setup");
        Write(Path.Combine(old, "logs", "thixphoto-20261211.log"), "log");
        Write(Path.Combine(old, "settings.json.tmp"), "half");
    }

    [Fact]
    public void The_old_data_folder_is_moved_with_the_database_renamed_and_without_updates_logs_and_temporary_files()
    {
        OldData();
        var result = Legacy().AdoptData("settings.json", "matphoto.db");

        Assert.Equal(MatLegacyAdoption.Adopted, result);
        Assert.Equal("{\"theme\":\"dark\"}", File.ReadAllText(Path.Combine(NewData, "settings.json")));
        Assert.Equal("db", File.ReadAllText(Path.Combine(NewData, "matphoto.db")));
        Assert.Equal("wal", File.ReadAllText(Path.Combine(NewData, "matphoto.db-wal")));
        Assert.Equal("index", File.ReadAllText(Path.Combine(NewData, "libraries", "abc", "index.db")));
        Assert.False(Directory.Exists(Path.Combine(NewData, "updates")));
        Assert.False(Directory.Exists(Path.Combine(NewData, "logs")));
        Assert.False(File.Exists(Path.Combine(NewData, "settings.json.tmp")));
        Assert.False(File.Exists(Path.Combine(_folder, "old-data", "thixphoto.db")));
        Assert.True(Directory.Exists(Path.Combine(_folder, "old-data", "updates")));
        Assert.Equal(MatLegacyAdoption.Adopted, Legacy().EarlierAdoption);
    }

    [Fact]
    public void It_happens_once()
    {
        OldData();
        Assert.Equal(MatLegacyAdoption.Adopted, Legacy().AdoptData("settings.json"));
        Write(Path.Combine(_folder, "old-data", "settings.json"), "again");
        Assert.Equal(MatLegacyAdoption.AlreadyDone, Legacy().AdoptData("settings.json"));
        Assert.Equal("{\"theme\":\"dark\"}", File.ReadAllText(Path.Combine(NewData, "settings.json")));
    }

    [Fact]
    public void A_program_with_data_of_its_own_keeps_it_and_the_old_folder_stays()
    {
        OldData();
        Write(Path.Combine(NewData, "matphoto.db"), "own");

        Assert.Equal(MatLegacyAdoption.KeptOwnData, Legacy().AdoptData("settings.json", "matphoto.db"));
        Assert.Equal("own", File.ReadAllText(Path.Combine(NewData, "matphoto.db")));
        Assert.False(File.Exists(Path.Combine(NewData, "settings.json")));
        Assert.True(File.Exists(Path.Combine(_folder, "old-data", "thixphoto.db")));

        Legacy().RemoveOldInstallation(Path.Combine(_folder, "MatPhoto.exe"));
        Assert.True(Directory.Exists(Path.Combine(_folder, "old-data")));
    }

    [Fact]
    public void A_first_log_of_the_new_program_is_no_data_of_its_own_and_is_never_overwritten()
    {
        OldData();
        Write(Path.Combine(NewData, "logs", "matphoto-20261213.log"), "new log");
        Write(Path.Combine(NewData, "libraries", "keep.txt"), "new");

        Assert.Equal(MatLegacyAdoption.Adopted, Legacy().AdoptData("settings.json", "matphoto.db"));
        Assert.Equal("new log", File.ReadAllText(Path.Combine(NewData, "logs", "matphoto-20261213.log")));
        Assert.True(File.Exists(Path.Combine(NewData, "libraries", "keep.txt")));
        Assert.True(Directory.Exists(Path.Combine(_folder, "old-data", "libraries")));
        Assert.True(File.Exists(Path.Combine(NewData, "matphoto.db")));
    }

    [Fact]
    public void Without_an_old_folder_there_is_nothing_to_take_over_and_no_marker()
    {
        Assert.Equal(MatLegacyAdoption.NoOldData, Legacy().AdoptData("settings.json"));
        Assert.False(File.Exists(Path.Combine(NewData, MatLegacyInstall.AdoptedMarker)));
    }

    [Fact]
    public void Removing_after_the_adoption_takes_the_rest_of_the_old_data_folder()
    {
        OldData();
        Legacy().AdoptData("settings.json");
        var steps = Legacy().RemoveOldInstallation(Path.Combine(_folder, "MatPhoto.exe"));

        Assert.Contains("old data folder removed", steps);
        Assert.False(Directory.Exists(Path.Combine(_folder, "old-data")));
    }

    [Fact]
    public void Windows_the_old_autostart_shortcuts_uninstall_entry_path_and_program_folder_go_and_autostart_and_shortcut_are_carried_over()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var legacy = Legacy();
        var places = legacy.Places;
        Write(Path.Combine(places.ProgramFolder, "ThixPhoto.exe"));
        Write(places.StartMenuShortcut);
        Write(places.DesktopShortcut);
        using (var key = Registry.CurrentUser.CreateSubKey(places.UninstallKeyPath))
        {
            key.SetValue("DisplayName", "ThixPhoto");
        }

        using (var key = Registry.CurrentUser.CreateSubKey(places.RunKeyPath))
        {
            key.SetValue("ThixPhoto", "\"C:\\old\\ThixPhoto.exe\" --autostart");
            key.SetValue("Other", "stays");
        }

        using (var key = Registry.CurrentUser.CreateSubKey(places.EnvironmentKeyPath))
        {
            key.SetValue("Path", $@"C:\Tools;{places.ProgramFolder}\;%USERPROFILE%\bin", RegistryValueKind.ExpandString);
        }

        Assert.True(legacy.IsOldInstallationPresent);
        Assert.Equal((true, true), legacy.ChoicesOfOldInstallation());

        var autostart = 0;
        var shortcut = 0;
        var steps = legacy.RemoveOldInstallation(Path.Combine(_folder, "MatPhoto.exe"), () => autostart++, () => shortcut++);

        Assert.Equal(1, autostart);
        Assert.Equal(1, shortcut);
        Assert.False(File.Exists(places.DesktopShortcut));
        Assert.False(File.Exists(places.StartMenuShortcut));
        Assert.False(Directory.Exists(places.ProgramFolder));
        using (var run = Registry.CurrentUser.OpenSubKey(places.RunKeyPath)!)
        {
            Assert.Null(run.GetValue("ThixPhoto"));
            Assert.Equal("stays", run.GetValue("Other"));
        }

        Assert.Null(Registry.CurrentUser.OpenSubKey(places.UninstallKeyPath));
        using (var environment = Registry.CurrentUser.OpenSubKey(places.EnvironmentKeyPath)!)
        {
            Assert.Equal(@"C:\Tools;%USERPROFILE%\bin", environment.GetValue("Path", null, RegistryValueOptions.DoNotExpandEnvironmentNames));
            Assert.Equal(RegistryValueKind.ExpandString, environment.GetValueKind("Path"));
        }

        Assert.Contains("old program folder removed from PATH", steps);
        Assert.False(legacy.IsOldInstallationPresent);
        Assert.Empty(legacy.RemoveOldInstallation(Path.Combine(_folder, "MatPhoto.exe")));
    }

    [Fact]
    public void Without_an_old_installation_there_are_no_old_choices()
    {
        Assert.Equal((null, null), Legacy().ChoicesOfOldInstallation());
    }

    [Fact]
    public void Mac_the_old_launch_agent_and_an_old_bundle_go_but_never_the_own_bundle_or_one_the_old_updater_filled()
    {
        var legacy = Legacy(mac: true);
        var places = legacy.Places;
        var oldBundle = places.BundleCandidates[0];
        Write(Path.Combine(oldBundle, "Contents", "Info.plist"), "<key>CFBundleIdentifier</key><string>info.schmoldt.thixphoto</string>");
        Write(places.LaunchAgentFile, "<plist/>");
        Assert.True(legacy.IsOldInstallationPresent);

        var autostart = 0;
        var steps = legacy.RemoveOldInstallation(Path.Combine(_folder, "Applications", "MatPhoto.app", "Contents", "MacOS", "MatPhoto"), () => autostart++);
        Assert.Equal(1, autostart);
        Assert.False(File.Exists(places.LaunchAgentFile));
        Assert.False(Directory.Exists(oldBundle));
        Assert.Contains(steps, step => step.StartsWith("old bundle", StringComparison.Ordinal));

        // the old updater put MatPhoto into ThixPhoto.app: that bundle is not the old app
        Write(Path.Combine(oldBundle, "Contents", "Info.plist"), "<string>info.schmoldt.matphoto.desktop</string>");
        Assert.False(legacy.IsOldInstallationPresent);
        legacy.RemoveOldInstallation(Path.Combine(_folder, "Applications", "MatPhoto.app", "Contents", "MacOS", "MatPhoto"));
        Assert.True(Directory.Exists(oldBundle));

        // and the own bundle is never removed, even when it still says the old id
        Write(Path.Combine(oldBundle, "Contents", "Info.plist"), "<string>info.schmoldt.thixphoto</string>");
        legacy.RemoveOldInstallation(Path.Combine(oldBundle, "Contents", "MacOS", "MatPhoto"));
        Assert.True(Directory.Exists(oldBundle));
    }

    [Fact]
    public void Mac_a_program_in_the_old_bundle_is_moved_to_the_new_name()
    {
        var legacy = Legacy(mac: true);
        var old = Path.Combine(_folder, "Applications", "ThixPhoto.app");
        Assert.Equal(old, legacy.OldBundleToRename(Path.Combine(old, "Contents", "MacOS", "MatPhoto")));
        Assert.Null(legacy.OldBundleToRename(Path.Combine(_folder, "Applications", "MatPhoto.app", "Contents", "MacOS", "MatPhoto")));
        Assert.Null(legacy.OldBundleToRename(Path.Combine(_folder, "Programs", "MatPhoto", "MatPhoto.exe")));
        Assert.Equal(Path.Combine(_folder, "Applications", "MatPhoto.app"), legacy.RenamedBundle(old));

        var script = MatLegacyInstall.RenameScript(42, "/Applications/ThixPhoto.app", "/Applications/MatPhoto.app", "/tmp/anna's log", "--tray");
        Assert.Contains("while kill -0 42", script, StringComparison.Ordinal);
        Assert.Contains("OLD='/Applications/ThixPhoto.app'", script, StringComparison.Ordinal);
        Assert.Contains("NEW='/Applications/MatPhoto.app'", script, StringComparison.Ordinal);
        Assert.Contains(@"LOG='/tmp/anna'\''s log'", script, StringComparison.Ordinal);
        Assert.Contains("open \"$OPEN\" --args --tray", script, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(@"C:\a;C:\Old\Programs\ThixPhoto;C:\b", @"C:\a;C:\b")]
    [InlineData(@"c:\old\programs\thixphoto\;C:\b", @"C:\b")]
    [InlineData(@"C:\a;C:\b", @"C:\a;C:\b")]
    [InlineData(@"C:\Old\Programs\ThixPhoto2;C:\b", @"C:\Old\Programs\ThixPhoto2;C:\b")]
    public void A_path_entry_is_removed_by_its_folder(string path, string expected) =>
        Assert.Equal(expected, MatLegacyInstall.WithoutPathEntry(path, @"C:\Old\Programs\ThixPhoto"));

    [Fact]
    public void The_real_places_are_those_of_the_old_name()
    {
        var places = MatLegacyPlaces.Real(Names);
        Assert.EndsWith("ThixPhoto", places.DataDirectory, StringComparison.Ordinal);
        Assert.EndsWith(Path.Combine("Programs", "ThixPhoto"), places.ProgramFolder, StringComparison.Ordinal);
        Assert.EndsWith("ThixPhoto.lnk", places.DesktopShortcut, StringComparison.Ordinal);
        Assert.EndsWith("info.schmoldt.thixphoto.plist", places.LaunchAgentFile, StringComparison.Ordinal);
        Assert.Equal(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ThixPhoto", places.UninstallKeyPath);
        Assert.False(places.IsTest);
    }
}
