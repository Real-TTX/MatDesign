using System.Diagnostics;

namespace MatDesktop.Tests;

/// <summary>What has to outlive the program on a Mac: launchd kills the process group of a job that ends, the login window sends SIGTERM to what a program of the Dock leaves.</summary>
public sealed class DetachedTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("anna's detached ").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task On_a_Mac_a_script_has_its_own_process_group_and_ignores_the_end_signal()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }

        var script = Path.Combine(_folder, "script.sh");
        var answer = Path.Combine(_folder, "answer");
        await File.WriteAllTextAsync(script, "kill -TERM $$\necho $$ $(ps -o pgid= -p $$) > \"$1.new\"; mv \"$1.new\" \"$1\"\n");
        Assert.True(MatDetached.Start("/bin/sh", script, answer));
        for (var waited = Stopwatch.StartNew(); !File.Exists(answer) && waited.Elapsed < TimeSpan.FromSeconds(20);)
        {
            await Task.Delay(50);
        }

        var ids = (await File.ReadAllTextAsync(answer)).Split(' ', StringSplitOptions.TrimEntries);
        Assert.Equal(ids[0], ids[1]); // it leads its group: nothing of this process is in it
    }

    [Fact]
    public void A_restart_opens_the_bundle_that_is_named_after_the_program()
    {
        var bundle = Path.Combine(_folder, "MatExample.app");
        Assert.Equal(bundle, MatRestart.BundleToOpen(Path.Combine(bundle, "Contents", "MacOS", "MatExample")));
        Assert.Null(MatRestart.BundleToOpen(Path.Combine(bundle, "Contents", "MacOS", "helper")));
        Assert.Null(MatRestart.BundleToOpen(Path.Combine(_folder, "MatExample")));
    }
}
