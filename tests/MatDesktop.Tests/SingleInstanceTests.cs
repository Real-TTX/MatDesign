using System.Collections.Concurrent;
using System.IO.Pipes;

namespace MatDesktop.Tests;

/// <summary>DESK-05: the first start takes the instance, a second start hands its arguments to it and ends.</summary>
public sealed class SingleInstanceTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    [Fact]
    public void A_second_start_hands_its_arguments_to_the_first_and_is_told_to_end()
    {
        var product = "MatDesktopTest" + Guid.NewGuid().ToString("N")[..8];
        using var first = new MatSingleInstance(product);
        AssertSecondStartArrives(first, () => new MatSingleInstance(product));
    }

    // Of two second starts in the same moment on a Mac one was lost (2026-12-31, 25 of 50): the socket closed after each one with the others in its queue, and their Knock had said that they went out.
    [Fact]
    public async Task Second_starts_in_the_same_moment_all_arrive()
    {
        var files = Enumerable.Range(1, 8).Select(number => $"file {number}.txt").ToArray();
        var product = "MatDesktopTest" + Guid.NewGuid().ToString("N")[..8];
        using var first = new MatSingleInstance(product);
        using var second = new MatSingleInstance(product);
        using var knocked = new CountdownEvent(files.Length);
        var arrived = new ConcurrentQueue<string>();
        first.SecondStart += (_, args) =>
        {
            // the first one is held until all have knocked, so that the others are in the queue for certain; on Windows there is none, each waits for its turn
            if (!OperatingSystem.IsWindows())
            {
                knocked.Wait(Patience);
            }

            arrived.Enqueue(string.Join('|', args));
        };
        Assert.True(first.TryClaim([]));

        var wentOut = await Task.WhenAll(files.Select(file => Task.Factory.StartNew(
            () =>
            {
                var isOut = second.Knock([file], Patience);
                knocked.Signal();
                return isOut;
            },
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default)));

        Assert.All(wentOut, isOut => Assert.True(isOut));
        SpinWait.SpinUntil(() => arrived.Count >= files.Length, Patience);
        Assert.Equal(files, arrived.Order());
    }

    [Fact]
    public void A_second_start_that_breaks_off_takes_none_of_the_others_with_it()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var product = "MatDesktopTest" + Guid.NewGuid().ToString("N")[..8];
        using var first = new MatSingleInstance(product);
        using var second = new MatSingleInstance(product);
        using var knocked = new ManualResetEventSlim();
        var arrived = new ConcurrentQueue<string>();
        first.SecondStart += (_, args) =>
        {
            knocked.Wait(Patience);
            arrived.Enqueue(string.Join('|', args));
        };
        Assert.True(first.TryClaim([]));

        Assert.True(second.Knock(["before"], Patience));
        using (var broken = new NamedPipeClientStream(".", first.PipeName, PipeDirection.Out))
        {
            broken.Connect(Patience);
        }

        Assert.True(second.Knock(["after"], Patience));
        Assert.True(second.Knock(["last"], Patience));
        knocked.Set();

        SpinWait.SpinUntil(() => arrived.Count >= 3, Patience);
        Assert.Equal(["before", "after", "last"], arrived);
    }

    // a program that a second start asks to end (an update): nobody may knock at a pipe that no one listens to any more
    [Fact]
    public void An_instance_that_ends_while_it_hears_a_second_start_takes_its_pipe_with_it()
    {
        var product = "MatDesktopTest" + Guid.NewGuid().ToString("N")[..8];
        using var first = new MatSingleInstance(product);
        using var second = new MatSingleInstance(product);
        first.SecondStart += (_, _) => first.Dispose();
        Assert.True(first.TryClaim([]));

        Assert.True(second.Knock(["--exit"], Patience));
        Assert.True(SpinWait.SpinUntil(() => !second.Knock(["--show"], TimeSpan.FromMilliseconds(50)), Patience), "the pipe is still there");
    }

    [Fact]
    public void The_names_carry_the_product_and_the_user_and_a_scope_keeps_two_copies_apart()
    {
        using var plain = new MatSingleInstance("Example Agent");
        using var scoped = new MatSingleInstance("Example Agent", "C:/dev/data");
        Assert.StartsWith(OperatingSystem.IsWindows() ? "Example_Agent.ShowWindow." : "Example_Agent-", Path.GetFileName(plain.PipeName), StringComparison.Ordinal);
        Assert.NotEqual(plain.PipeName, scoped.PipeName);
        Assert.DoesNotContain(' ', plain.PipeName);
    }

    [Fact]
    public void Windows_keeps_its_named_pipe()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var scoped = new MatSingleInstance("MatPhoto", @"C:\Users\anna\a very long data folder of a development run\that goes on and on\data");
        Assert.StartsWith("MatPhoto.ShowWindow.", scoped.PipeName, StringComparison.Ordinal);
        Assert.DoesNotContain('/', scoped.PipeName);
        Assert.DoesNotContain('\\', scoped.PipeName);
    }

    // The crash of MatPhoto on macOS (2026-12-13): $TMPDIR of about 50 characters, the product, the hash of MATPHOTO_DATA_DIR and the user made the socket path longer than 104.
    [Fact]
    public void A_very_long_temporary_folder_and_data_folder_still_give_a_socket_that_works()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var longTemp = Path.Combine(Path.GetTempPath(), "matdesktop-" + Guid.NewGuid().ToString("N"), new string('t', 120), new string('m', 60));
        Directory.CreateDirectory(longTemp);
        var dataFolder = "/Users/anna/Library/Application Support/" + new string('d', 200) + "/MatPhoto";
        var product = "MatPhotoTest" + Guid.NewGuid().ToString("N")[..8];
        try
        {
            using var first = new MatSingleInstance(product, dataFolder, longTemp);
            Assert.StartsWith("/", first.PipeName, StringComparison.Ordinal);
            Assert.True(System.Text.Encoding.UTF8.GetByteCount(first.PipeName) <= MatSingleInstance.SocketPathLimit, first.PipeName);
            Assert.False(first.PipeName.StartsWith(longTemp, StringComparison.Ordinal), "a path in the long folder would be too long");
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(Path.GetDirectoryName(first.PipeName)!));

            AssertSecondStartArrives(first, () => new MatSingleInstance(product, dataFolder, longTemp));
            Assert.Null(first.ListenFailure);

            // another data folder is another instance
            using var other = new MatSingleInstance(product, dataFolder + "2", longTemp);
            Assert.NotEqual(first.PipeName, other.PipeName);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(Path.GetDirectoryName(longTemp))!, recursive: true);
        }
    }

    [Fact]
    public void A_short_temporary_folder_is_used_and_a_link_in_its_place_is_never_followed()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), "mdt-" + Guid.NewGuid().ToString("N")[..8]);
        var elsewhere = Path.Combine(Path.GetTempPath(), "mdt-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(elsewhere);
        try
        {
            var path = MatSingleInstance.SocketPath("Example", "Example.ShowWindow.anna", "anna", root);
            if (path.StartsWith(root, StringComparison.Ordinal))
            {
                var folder = Path.GetDirectoryName(path)!;
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(folder));

                // our own folder opened up is closed again
                File.SetUnixFileMode(folder, (UnixFileMode)0x1FF);
                Assert.Equal(path, MatSingleInstance.SocketPath("Example", "Example.ShowWindow.anna", "anna", root));
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(folder));

                // a link in its place: someone else's folder in a shared /tmp
                Directory.Delete(folder);
                Directory.CreateSymbolicLink(folder, elsewhere);
                Assert.False(MatSingleInstance.SocketPath("Example", "Example.ShowWindow.anna", "anna", root).StartsWith(root, StringComparison.Ordinal));
            }
            else
            {
                Assert.Fail("a short temporary folder was not taken: " + path);
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    // A desktop starts its autostart entries, its menu entries and what somebody types in a terminal in different sessions of the kernel (setsid), and .NET keeps a named mutex for each of them: a second program instead
    // of a second start. The two programs themselves are in tests/MatDesktop.TraySample.
    [Fact]
    public void On_linux_the_first_start_holds_a_file_that_every_session_of_the_kernel_sees()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        var product = "MatDesktopTest" + Guid.NewGuid().ToString("N")[..8];
        using var first = new MatSingleInstance(product);
        var file = first.PipeName + ".lock";
        try
        {
            Assert.True(first.TryClaim([]));
            Assert.Equal(1, Taken(file));

            using (var second = new MatSingleInstance(product))
            {
                Assert.False(second.TryClaim([], TimeSpan.FromSeconds(5)));
            }

            // the second one, put away, takes nothing from the first
            Assert.Equal(1, Taken(file));

            first.Dispose();
            Assert.Equal(0, Taken(file));
            using var next = new MatSingleInstance(product);
            Assert.True(next.TryClaim([]));
        }
        finally
        {
            File.Delete(file);
        }

        // 1: held by somebody, 0: free
        static int Taken(string file)
        {
            using var other = System.Diagnostics.Process.Start("setsid", ["--wait", "flock", "--nonblock", file, "true"]);
            other.WaitForExit();
            return other.ExitCode;
        }
    }

    [Fact]
    public void Somebody_signed_in_at_two_desktops_has_the_program_once_on_each()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        var product = "MatDesktopTest" + Guid.NewGuid().ToString("N")[..8];
        var folder = Path.GetTempPath();
        using var here = new MatSingleInstance(product, null, folder, ":0");
        using var there = new MatSingleInstance(product, null, folder, ":10");
        using var again = new MatSingleInstance(product, null, folder, ":10");
        try
        {
            Assert.True(here.TryClaim([]));
            Assert.True(there.TryClaim([]));
            Assert.False(again.TryClaim([], TimeSpan.FromSeconds(5)));
        }
        finally
        {
            File.Delete(here.PipeName + ".lock");
            File.Delete(there.PipeName + ".lock");
        }
    }

    [Theory]
    [InlineData(":0", ":0")]
    [InlineData(":0.0", ":0")]
    [InlineData("localhost:10.0", "localhost:10")]
    [InlineData("host.example.com:1", "host.example.com:1")]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void A_desktop_is_named_without_its_screen(string? display, string? expected) => Assert.Equal(expected, MatSingleInstance.Screen(display));

    // .NET lets the SocketException of a socket that refuses this user through (it is an IOException only on Windows): a program that just starts has made its socket and not opened it yet.
    [Fact]
    public void A_socket_that_refuses_is_an_answer_and_no_crash()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            return;
        }

        var product = "MatDesktopTest" + Guid.NewGuid().ToString("N")[..8];
        using var first = new MatSingleInstance(product);
        Assert.True(first.TryClaim([]));
        Assert.True(SpinWait.SpinUntil(() => File.Exists(first.PipeName), TimeSpan.FromSeconds(10)), "no socket");
        File.SetUnixFileMode(first.PipeName, UnixFileMode.None);

        using var second = new MatSingleInstance(product);
        Assert.False(second.Knock(["--show"], TimeSpan.FromSeconds(1)));
        Assert.False(second.TryClaim(["--show"], TimeSpan.FromSeconds(1)));
    }

    private static void AssertSecondStartArrives(MatSingleInstance first, Func<MatSingleInstance> secondStart)
    {
        using var arrived = new ManualResetEventSlim();
        string[]? received = null;
        first.SecondStart += (_, args) =>
        {
            received = args;
            arrived.Set();
        };
        Assert.True(first.TryClaim([]));
        Assert.True(first.IsFirst);

        using var second = secondStart();
        Assert.False(second.TryClaim(["--show", "a file.txt"], TimeSpan.FromSeconds(5)));
        Assert.False(second.IsFirst);
        Assert.True(arrived.Wait(TimeSpan.FromSeconds(10)), "the first instance heard nothing");
        Assert.NotNull(received);
        Assert.Equal(["--show", "a file.txt"], received);
    }
}
